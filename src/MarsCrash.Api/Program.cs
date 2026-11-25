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

// CORS origins come from configuration (Cors:Origins). In Azure: app setting Cors__Origins=https://<web-host>
// (comma-separated for several). Development falls back to ng serve; production with none set allows no origin.
var corsOrigins = (builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                   ?? builder.Configuration["Cors:Origins"]?.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   ?? [])
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => o.Length > 0)
    .ToArray();
if (corsOrigins.Length == 0 && builder.Environment.IsDevelopment()) corsOrigins = ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Web", policy =>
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
if (corsOrigins.Length == 0)
    app.Logger.LogWarning("No CORS origins configured (Cors:Origins): browsers on other hosts cannot call this API.");
app.UseCors("Web");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "MarsCrash API Healthy" }));
app.MapAuthEndpoints();
app.MapLookupEndpoints();
app.MapCrashReportEndpoints();
app.MapCrashSectionEndpoints();
app.MapAttachmentEndpoints();
app.MapAdminGovernanceEndpoints();
app.MapHub<ReportsHub>(ReportsHub.Path);

app.Run();