using System.Text;
using System.Text.Json.Serialization;
using MarsCrash.Api.Common;
using MarsCrash.Api.Endpoints;
using MarsCrash.Api.Realtime;
using MarsCrash.Api.Services;
using MarsCrash.Application;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Admin;
using MarsCrash.Application.Auth;
using MarsCrash.Infrastructure;
using MarsCrash.PdfEngine;
using MarsCrash.Persistence;
using MarsCrash.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Logs, traces and metrics to Grafana Cloud (off until Grafana:OtlpEndpoint / InstanceId / Token are set).
builder.AddGrafanaTelemetry();
builder.Services.AddHttpClient("grafana-probe", c => c.Timeout = TimeSpan.FromSeconds(10));

builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Live report updates (SignalR): /hubs/reports
builder.Services.AddSignalR();
builder.Services.AddScoped<IReportEventPublisher, SignalRReportEventPublisher>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddExceptionHandler<OtpDeliveryExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddPersistence(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS origins come from configuration section "Cors:Origins" (string array), e.g. appsettings
// "Cors": { "Origins": [ "https://<web-host>" ] } or Azure app settings Cors__Origins__0=https://<web-host>.
// A single comma-separated value (Cors__Origins=https://a,https://b) is accepted too.
// Missing or empty: falls back to ng serve (http://localhost:4200).
var corsOrigins = (builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                   ?? builder.Configuration["Cors:Origins"]?.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   ?? [])
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => o.Length > 0)
    .ToArray();
if (corsOrigins.Length == 0) corsOrigins = ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var jwtKey = builder.Configuration["Jwt:SigningKey"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        // Browsers cannot set headers on WebSockets: SignalR sends the token as ?access_token= for the hub only.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments(ReportsHub.Path))
                    ctx.Token = token;
                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddPdfEngine();

var app = builder.Build();

var grafanaSettings = app.Services.GetRequiredService<GrafanaOptions>();
app.Logger.LogInformation(grafanaSettings.IsConfigured
    ? "Grafana telemetry on: sending logs, traces and metrics to {Host} as {Service}"
    : "Grafana telemetry off: set Grafana:OtlpEndpoint, Grafana:InstanceId and Grafana:Token to enable it",
    grafanaSettings.IsConfigured ? new Uri(grafanaSettings.OtlpEndpoint!.Trim()).Host : "-", grafanaSettings.ServiceName);
if (!string.IsNullOrWhiteSpace(grafanaSettings.OtlpEndpoint) && !grafanaSettings.HasValidEndpoint)
    app.Logger.LogWarning("Grafana:OtlpEndpoint is not a valid http(s) URL ({Value}); telemetry stays off.", grafanaSettings.OtlpEndpoint);

// Once the app is up: ask Grafana whether it accepts the credentials (a wrong token would otherwise fail silently).
if (grafanaSettings.IsConfigured)
{
    app.Lifetime.ApplicationStarted.Register(() => _ = Task.Run(async () =>
    {
        var http = app.Services.GetRequiredService<IHttpClientFactory>().CreateClient("grafana-probe");
        var (ok, status, detail) = await Telemetry.ProbeAsync(grafanaSettings, $"startup-{Environment.MachineName}", http, CancellationToken.None);
        if (ok) app.Logger.LogInformation("Grafana connection check: accepted (HTTP {Status})", status);
        else app.Logger.LogError("Grafana connection check: rejected (HTTP {Status}) {Detail}. Check Grafana:OtlpEndpoint, InstanceId and Token.", status, detail);
    }));
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

// Schema + reference data (roles, provinces, CR1 codes, stations) on start, in every environment.
// Both steps are idempotent and create no user accounts. Turn off with Database__MigrateOnStartup=false
// once migrations are run from the pipeline instead.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<MarsCrashDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    await db.Database.MigrateAsync();
    await MarsCrashSeeder.SeedAsync(db, roleManager);
}

// First national admin on a new database (one-time; see BootstrapAdmin).
using (var scope = app.Services.CreateScope())
    await BootstrapAdmin.RunAsync(scope.ServiceProvider, app.Configuration, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AngularDev");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "MarsCrash API Healthy" }));
app.MapAuthEndpoints();
app.MapLookupEndpoints();
app.MapCrashReportEndpoints();
app.MapCrashSectionEndpoints();
app.MapAttachmentEndpoints();
app.MapAdminGovernanceEndpoints();
app.MapTelemetryEndpoints();
app.MapHub<ReportsHub>(ReportsHub.Path);

app.Run();