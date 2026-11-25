using MarsCrash.Application.Admin;
using MarsCrash.Application.Attachments;
using MarsCrash.Application.Common;
using MarsCrash.Application.CrashReports;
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

        return services;
    }
}