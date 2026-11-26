using MarsCrash.Application.Abstractions;
using MarsCrash.Infrastructure.Auth;
using MarsCrash.Infrastructure.Geo;
using MarsCrash.Infrastructure.Storage;
using MarsCrash.Infrastructure.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MarsCrash.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        // PIN delivery: SMTP when configured; otherwise the log in Development, and a refusing sender elsewhere
        // (a PIN must never land in production logs).
        var smtp = configuration.GetSection(SmtpOptions.Section);
        services.Configure<SmtpOptions>(smtp);
        if (smtp.Get<SmtpOptions>()?.IsConfigured == true) services.AddScoped<IOtpSender, SmtpOtpSender>();
        else if (environment.IsDevelopment()) services.AddScoped<IOtpSender, ConsoleOtpSender>();
        else services.AddScoped<IOtpSender, UnavailableOtpSender>();

        services.AddHostedService<DraftExpiryBackgroundService>();
        services.AddSingleton<IPrecinctLocator, GeoJsonPrecinctLocator>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        return services;
    }
}