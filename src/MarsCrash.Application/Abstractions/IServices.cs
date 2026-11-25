using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Abstractions;

public interface ICurrentUserContext
{
    Guid? UserId { get; }
    string? IdNumber { get; }
    bool IsAuthenticated { get; }
    UserScopeLevel? ScopeLevel { get; }
    int? ProvinceId { get; }
    Guid? DistrictId { get; }
    Guid? AuthorityOfficeId { get; }
    bool IsInRole(string role);
}

public interface IMarsIdGenerator
{
    Task<string> NextMarsIdAsync(string provinceCode, CancellationToken ct = default);
}

/// <summary>Delivers one-time PINs. Implementations never log the PIN outside Development.</summary>
public interface IOtpSender
{
    /// <summary>Whether this sender can deliver on the channel (e.g. email only: SMS is not offered).</summary>
    bool Supports(OtpChannel channel);

    /// <exception cref="OtpDeliveryException">The PIN could not be delivered.</exception>
    Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default);
}

/// <summary>A PIN could not be sent (mail server down, not configured). The API answers 503, code otp_delivery_failed.</summary>
public sealed class OtpDeliveryException(string message, Exception? inner = null) : Exception(message, inner);

public interface IJwtTokenService
{
    (string AccessToken, DateTimeOffset ExpiresAtUtc) CreateAccessToken(
        Guid userId,
        string email,
        string idNumber,
        IReadOnlyList<string> roles,
        UserScopeLevel? scopeLevel,
        int? provinceId,
        Guid? districtId,
        Guid? officeId);

    string GenerateRefreshToken();
}

public interface IFileStorageService
{
    Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default);
}

public interface ICr1PdfRenderer
{
    Task<byte[]> RenderCr1PdfAsync(
        Domain.CrashReports.CrashReport report,
        string provinceCode,
        string? stationName,
        byte[]? sketchImageBytes = null,
        bool isCertifiedCopy = false,
        byte[]? inspectedSignature = null,
        byte[]? completedSignature = null,
        CancellationToken ct = default);
}

/// <summary>SAPS precinct boundaries (CR1 Rule 6: the station whose area the crash is in). Optional reference data.</summary>
public interface IPrecinctLocator
{
    /// <summary>True when boundary data is loaded.</summary>
    bool IsAvailable { get; }

    /// <summary>The precinct key (station code or name) for a point, or null when outside every precinct or no data.</summary>
    string? PrecinctAt(double lat, double lng);
}

/// <summary>
/// Real-time notice that a report changed, sent to the users whose jurisdiction covers it (SignalR in the API).
/// Best effort: a failed notice never fails the save; clients refresh on reconnect anyway.
/// </summary>
public interface IReportEventPublisher
{
    /// <param name="change">Created, SectionSaved, Submitted, Cancelled, DraftExtended, FatalUpdated, AttachmentUploaded, Verified or Returned.</param>
    Task PublishAsync(Domain.CrashReports.CrashReport report, string change, CancellationToken ct = default);
}

/// <summary>Display names for user ids ("Thabo Nkosi"), for screens that show who did something.</summary>
public interface IUserDirectory
{
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default);
}
