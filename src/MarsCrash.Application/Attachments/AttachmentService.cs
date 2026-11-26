using System.Security.Cryptography;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.CrashReports;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Application.Attachments;

public interface IAttachmentService
{
    Task<ServiceResult<AttachmentUploadedResponse>> UploadAsync(
        Guid reportId, AttachmentUpload upload, AttachmentCategory category, Guid? vehicleId, Guid? personId, CancellationToken ct);

    Task<ServiceResult<AttachmentFile>> OpenAsync(Guid reportId, Guid attachmentId, CancellationToken ct);
}

public sealed class AttachmentService(
    ICurrentUserContext user,
    IReportAccess access,
    IReadRepository<Province, int> provinces,
    IReadRepository<SystemSetting, string> settings,
    IRepository<CrashReportAttachment, Guid> attachments,
    IFileStorageService storage,
    IAuditTrail audit,
    IReportEventPublisher events,
    IUnitOfWork uow) : IAttachmentService
{
    public async Task<ServiceResult<AttachmentUploadedResponse>> UploadAsync(
        Guid reportId, AttachmentUpload upload, AttachmentCategory category, Guid? vehicleId, Guid? personId, CancellationToken ct)
    {
        // Page 4 signatures belong to the law-enforcement officials who inspect and complete the form.
        if (category is AttachmentCategory.InspectedBySignature or AttachmentCategory.CompletedBySignature && !access.IsOfficial)
            return ServiceResult<AttachmentUploadedResponse>.Forbidden("Only SAPS / MMT officials can sign the official-use block.");

        // Citizens can't add files to finished reports; officials still can.
        var loaded = await access.LoadAsync(reportId, track: false, requireEditable: !access.IsOfficial, ct);
        if (!loaded.IsSuccess) return loaded.As<AttachmentUploadedResponse>();
        var report = loaded.Value!;

        var maxMb = int.TryParse((await settings.GetByIdAsync("MaxUploadMb", ct))?.Value, out var mb) ? mb : 15;
        var maxBytes = (long)maxMb * 1024 * 1024;
        if (upload.Length == 0 || upload.Length > maxBytes)
            return ServiceResult<AttachmentUploadedResponse>.Invalid($"File must be between 1 byte and {maxMb} MB.");

        await using var ms = new MemoryStream();
        await upload.Content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        var detected = DetectAllowedType(bytes);
        if (detected is null)
            return ServiceResult<AttachmentUploadedResponse>.Invalid("Unsupported or invalid file signature. Only PDF, JPG, and PNG are allowed.");
        var (mime, ext) = detected.Value;

        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        // Idempotent: the same file again (offline sync retry) returns the stored one.
        if (report.Attachments.FirstOrDefault(a => a.Sha256Hash == sha256) is { } duplicate)
            return ServiceResult<AttachmentUploadedResponse>.Ok(ToResponse(duplicate));

        var provCode = (await provinces.GetByIdAsync(report.ProvinceId, ct))?.Code ?? "ZA";
        var attachId = Guid.NewGuid();
        var blobKey = $"{provCode}/{report.CreatedAtUtc:yyyy}/{report.CreatedAtUtc:MM}/{report.MarsId}/{attachId}{ext}";

        ms.Position = 0;
        await storage.SaveAsync(blobKey, ms, ct);

        var userId = user.UserId!.Value;
        var attachment = new CrashReportAttachment(
            attachId, report.Id, category, Path.GetFileName(upload.FileName),
            mime, upload.Length, blobKey, sha256, userId, vehicleId, personId);

        await attachments.AddAsync(attachment, ct);
        await audit.RecordAsync(report.Id, userId, "AttachmentUploaded", new { category = category.ToString(), sha256 }, ct: ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "AttachmentUploaded", ct);

        return ServiceResult<AttachmentUploadedResponse>.Created(ToResponse(attachment));
    }

    public async Task<ServiceResult<AttachmentFile>> OpenAsync(Guid reportId, Guid attachmentId, CancellationToken ct)
    {
        var loaded = await access.LoadAsync(reportId, track: false, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<AttachmentFile>();

        var att = loaded.Value!.Attachments.FirstOrDefault(a => a.Id == attachmentId);
        if (att is null) return ServiceResult<AttachmentFile>.NotFound();

        var stream = await storage.OpenReadAsync(att.StorageBlobKey, ct);
        return stream is null
            ? ServiceResult<AttachmentFile>.NotFound()
            : ServiceResult<AttachmentFile>.Ok(new AttachmentFile(stream, att.ContentType, att.OriginalFileName));
    }

    private static AttachmentUploadedResponse ToResponse(CrashReportAttachment a) =>
        new(a.Id, a.Category.ToString(), a.OriginalFileName, a.FileSizeBytes, a.Sha256Hash, a.ReviewStatus.ToString());

    /// <summary>Trust the bytes, not the file name: PDF, JPEG or PNG only.</summary>
    private static (string Mime, string Ext)? DetectAllowedType(byte[] b)
    {
        if (b.Length >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46) return ("application/pdf", ".pdf");
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ("image/jpeg", ".jpg");
        if (b.Length >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ("image/png", ".png");
        return null;
    }
}
