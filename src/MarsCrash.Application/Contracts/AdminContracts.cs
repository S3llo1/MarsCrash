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
