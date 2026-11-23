using MarsCrash.Application.Abstractions;
using MarsCrash.Infrastructure.Auth;
using MarsCrash.Infrastructure.Storage;
using MarsCrash.Infrastructure.Workers;
using Microsoft.Extensions.DependencyInjection;

namespace MarsCrash.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IOtpSender, ConsoleOtpSender>();
        services.AddHostedService<DraftExpiryBackgroundService>();
        services.AddHostedService<DraftExpiryBackgroundService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        return services;
    }
}