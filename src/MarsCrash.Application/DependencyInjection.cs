using MarsCrash.Application.Admin;
using MarsCrash.Application.Attachments;
using MarsCrash.Application.Common;
using MarsCrash.Application.CrashReports;
using MarsCrash.Application.Lookups;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace MarsCrash.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IReportAccess, ReportAccess>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<ICrashReportService, CrashReportService>();
        services.AddScoped<ICrashSectionService, CrashSectionService>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IOfficeAdminService, OfficeAdminService>();
        services.AddScoped<IReviewService, ReviewService>();

        // FluentValidation: every AbstractValidator in this assembly; endpoints opt in with .Validate<TRequest>()
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Singleton);

        return services;
    }
}