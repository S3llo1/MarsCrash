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

public interface IOtpSender
{
    Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default);
}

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
        CancellationToken ct = default);
}