using System.Text.Json;
using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Auditing;

namespace MarsCrash.Application.Common;

public interface IAuditTrail
{
    Task RecordAsync(Guid reportId, Guid? userId, string action, object? details = null, string? ipAddress = null, 
        CancellationToken ct = default);
}

public sealed class AuditTrail(IRepository<AuditLog, Guid> audit) : IAuditTrail
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task RecordAsync(Guid reportId, Guid? userId, string action, object? details = null, string? ipAddress = null, 
        CancellationToken ct = default) =>
        audit.AddAsync(
            new AuditLog(Guid.NewGuid(), reportId, userId, action, details is null ? null : JsonSerializer.Serialize(details, Json), 
                ipAddress),
            ct);
}
