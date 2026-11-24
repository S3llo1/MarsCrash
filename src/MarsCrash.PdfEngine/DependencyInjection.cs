using MarsCrash.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MarsCrash.PdfEngine;

public static class DependencyInjection
{
    public static IServiceCollection AddPdfEngine(this IServiceCollection services)
    {
        services.AddScoped<ICr1PdfRenderer, Cr1OfficialPdfRenderer>();
        return services;
    }
}