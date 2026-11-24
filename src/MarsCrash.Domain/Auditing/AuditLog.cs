using MarsCrash.Domain.Common;

namespace MarsCrash.Domain.Auditing;

public sealed class AuditLog : EntityBase<Guid>
{
    private AuditLog() { }
    public AuditLog(Guid id, Guid? crashReportId, Guid? actorUserId, string action, string? metadataJson = null, string? ipAddress = null)
    {
        Id = id; CrashReportId = crashReportId; ActorUserId = actorUserId;
        Action = action; MetadataJson = metadataJson; IpAddress = ipAddress;
    }

    public Guid? CrashReportId { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; } = DateTimeOffset.UtcNow;
}