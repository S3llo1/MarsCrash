using MarsCrash.Domain.Common;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Domain.Attachments;

public sealed class CrashReportAttachment : AuditableEntity<Guid>
{
    private CrashReportAttachment() { }
    public CrashReportAttachment(
        Guid id, Guid crashReportId, AttachmentCategory category,
        string originalFileName, string contentType, long fileSizeBytes,
        string storageBlobKey, string sha256Hash, Guid uploadedByUserId,
        Guid? vehicleId = null, Guid? personId = null)
    {
        Id = id; CrashReportId = crashReportId; Category = category;
        OriginalFileName = originalFileName; ContentType = contentType;
        FileSizeBytes = fileSizeBytes; StorageBlobKey = storageBlobKey;
        Sha256Hash = sha256Hash; CreatedByUserId = uploadedByUserId;
        CrashVehicleId = vehicleId; CrashPersonId = personId;
    }

    public Guid CrashReportId { get; private set; }
    public Guid? CrashVehicleId { get; private set; }
    public Guid? CrashPersonId { get; private set; }
    public AttachmentCategory Category { get; private set; }
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string StorageBlobKey { get; private set; } = string.Empty;
    public string Sha256Hash { get; private set; } = string.Empty;

    public AttachmentReviewStatus ReviewStatus { get; private set; } = AttachmentReviewStatus.PendingReview;
    public string? RejectionReason { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    public void Verify(Guid officerId)
    {
        ReviewStatus = AttachmentReviewStatus.Verified;
        ReviewedByUserId = officerId;
        ReviewedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid officerId, string reason)
    {
        ReviewStatus = AttachmentReviewStatus.Rejected;
        RejectionReason = reason;
        ReviewedByUserId = officerId;
        ReviewedAtUtc = DateTimeOffset.UtcNow;
    }
}