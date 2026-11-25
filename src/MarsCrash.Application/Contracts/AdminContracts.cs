using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Contracts;

// ───────────── Requests (names and JSON shape unchanged) ─────────────
public sealed record ReviewAttachmentRequest(bool Approve, string? RejectionReason);
public sealed record ExtendDraftRequest(int ExtraHours);
public sealed record Rule29FatalUpdateRequest(string Reason);
public sealed record AssignUserOfficeRequest(string Role, UserScopeLevel ScopeLevel, int? ProvinceId, Guid? DistrictId, Guid? AuthorityOfficeId);

/// <summary>Query for GET /api/admin/users. Search matches ID number, email or surname.
/// Filter: all | needs-office | officers | admins | locked.</summary>
public sealed record AdminUserQuery(string? Search = null, string? Filter = null, int Page = 1, int PageSize = 50);

// ───────────── Responses ─────────────
public sealed record PendingAttachmentResponse(
    Guid Id, Guid CrashReportId, string MarsId, string ReportStatus, string Category,
    string OriginalFileName, string ContentType, long FileSizeBytes, DateTimeOffset CreatedAtUtc);

public sealed record AttachmentReviewedResponse(Guid Id, string ReviewStatus, string? RejectionReason);

public sealed record DraftExtendedResponse(Guid Id, string MarsId, string Status, DateTimeOffset? ExpiresAtUtc);

public sealed record FatalUpdateResponse(Guid Id, string? Surname, string? InjurySeverityCode);

public sealed record TransferAcceptedResponse(Guid Id, string Status);

public sealed record AnalyticsSummaryResponse(
    int TotalReports, IReadOnlyDictionary<string, int> ByStatus, int ChocorEscalations, int TotalFatalities);

public sealed record AdminUserResponse(
    Guid Id, string? IdNumber, string? Email, string? FirstName, string? LastName, bool IsActivated, bool IsLockedOut,
    string? Role, string? ScopeLevel, int? ProvinceId, Guid? DistrictId, Guid? AuthorityOfficeId);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record OfficeAssignedResponse(Guid UserId, string Role, string ScopeLevel);

// ───────────── Authority offices (SAPS stations, metro police / traffic) ─────────────

public sealed record AdminOfficeQuery(string? Search = null, int? ProvinceId = null, string? Type = null, bool IncludeInactive = false, int Page = 1, int PageSize = 25);

public sealed record AdminOfficeResponse(
    Guid Id, string StationCode, string Name, string OfficeType, bool IsActive,
    Guid DistrictId, string DistrictName, int ProvinceId, double? Latitude, double? Longitude);

/// <param name="OfficeType">"Saps" or "Mmt" (metro police / traffic).</param>
public sealed record SaveOfficeRequest(string Name, string OfficeType, Guid DistrictId, double? Latitude, double? Longitude, string? StationCode = null);

public sealed record SetOfficeActiveRequest(bool IsActive);
