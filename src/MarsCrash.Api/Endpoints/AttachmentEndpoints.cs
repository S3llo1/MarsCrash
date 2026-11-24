using System.Security.Cryptography;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Api.Endpoints;

public static class AttachmentEndpoints
{
    public static void MapAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports/{id:guid}/attachments")
            .WithTags("Report & Evidence Uploads")
            .RequireAuthorization();

        // Upload scanned CR1 PDF, damage photo, sketch, or appendix
        group.MapPost("/", async (
            Guid id,
            IFormFile file,
            AttachmentCategory category,
            Guid? vehicleId,
            Guid? personId,
            ICurrentUserContext currentUser,
            IReadRepository<CrashReport, Guid> reportRepo,
            IReadRepository<Province, int> provinceRepo,
            IReadRepository<SystemSetting, string> settingRepo,
            IRepository<CrashReportAttachment, Guid> attachRepo,
            IRepository<AuditLog, Guid> auditRepo,
            IFileStorageService storage,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            if (currentUser.UserId is not Guid userId) return Results.Unauthorized();

            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();

            var maxMbSetting = await settingRepo.GetByIdAsync("MaxUploadMb", ct);
            var maxBytes = (long)(int.TryParse(maxMbSetting?.Value, out var mb) ? mb : 15) * 1024 * 1024;
            if (file.Length == 0 || file.Length > maxBytes)
                return Results.BadRequest(new { error = $"File must be between 1 byte and {maxBytes / (1024 * 1024)} MB." });

            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            var bytes = ms.ToArray();

            var detected = DetectAllowedMimeAndExt(bytes);
            if (detected is null)
                return Results.BadRequest(new { error = "Unsupported or invalid file signature. Only PDF, JPG, and PNG are allowed." });

            var (mimeType, ext) = detected.Value;
            var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));
            var province = await provinceRepo.GetByIdAsync(report.ProvinceId, ct);
            var provCode = province?.Code ?? "ZA";

            var attachId = Guid.NewGuid();
            var blobKey = $"{provCode}/{report.CreatedAtUtc:yyyy}/{report.CreatedAtUtc:MM}/{report.MarsId}/{attachId}{ext}";

            ms.Position = 0;
            await storage.SaveAsync(blobKey, ms, ct);

            var attachment = new CrashReportAttachment(
                attachId, report.Id, category, Path.GetFileName(file.FileName),
                mimeType, file.Length, blobKey, sha256, userId, vehicleId, personId);

            await attachRepo.AddAsync(attachment, ct);
            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, userId, "AttachmentUploaded",
                $"{{\"category\":\"{category}\",\"sha256\":\"{sha256}\"}}"), ct);

            await uow.SaveChangesAsync(ct);

            return Results.Created($"/api/crash-reports/{report.Id}/attachments/{attachId}", new
            {
                attachment.Id,
                category = attachment.Category.ToString(),
                attachment.OriginalFileName,
                attachment.FileSizeBytes,
                attachment.Sha256Hash,
                reviewStatus = attachment.ReviewStatus.ToString()
            });
        }).DisableAntiforgery();

        // Authenticated Secure File Download
        group.MapGet("/{attachmentId:guid}", async (
            Guid id,
            Guid attachmentId,
            ICurrentUserContext currentUser,
            IReadRepository<CrashReport, Guid> reportRepo,
            IFileStorageService storage,
            CancellationToken ct) =>
        {
            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();

            var att = report.Attachments.FirstOrDefault(a => a.Id == attachmentId);
            if (att is null) return Results.NotFound();

            var stream = await storage.OpenReadAsync(att.StorageBlobKey, ct);
            return stream is null
                ? Results.NotFound()
                : Results.File(stream, att.ContentType, att.OriginalFileName);
        });
    }

    private static (string Mime, string Ext)? DetectAllowedMimeAndExt(byte[] bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46)
            return ("application/pdf", ".pdf");
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return ("image/jpeg", ".jpg");
        if (bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            return ("image/png", ".png");
        return null;
    }
}