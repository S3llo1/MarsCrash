using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.CrashReports;

public interface IReportAccess
{
    bool IsOfficial { get; }
    bool CanAccess(CrashReport report);

    /// <summary>Loads a report the user may access; with <paramref name="requireEditable"/> also refuses locked ones.</summary>
    Task<ServiceResult<CrashReport>> LoadAsync(Guid id, bool track, bool requireEditable, CancellationToken ct);
}

public sealed class ReportAccess(ICurrentUserContext user, IRepository<CrashReport, Guid> reports) : IReportAccess
{
    public bool IsOfficial => Roles.Officials.Any(user.IsInRole);

    public bool CanAccess(CrashReport r) => CanAccess(r, user);

    public static bool CanAccess(CrashReport r, ICurrentUserContext user) =>
        user.ScopeLevel == UserScopeLevel.National ||
        (user.ScopeLevel == UserScopeLevel.Provincial && r.ProvinceId == user.ProvinceId) ||
        (user.ScopeLevel == UserScopeLevel.District && r.DistrictId == user.DistrictId) ||
        (user.ScopeLevel == UserScopeLevel.Station &&
            (r.OccurredAtStationId == user.AuthorityOfficeId || r.ReportedAtOfficeId == user.AuthorityOfficeId)) ||
        r.CreatedByUserId == user.UserId;

    public async Task<ServiceResult<CrashReport>> LoadAsync(Guid id, bool track, bool requireEditable, CancellationToken ct)
    {
        if (user.UserId is null) return ServiceResult<CrashReport>.Unauthorized();

        var report = await reports.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: track), ct);
        if (report is null) return ServiceResult<CrashReport>.NotFound();
        if (!CanAccess(report)) return ServiceResult<CrashReport>.Forbidden();
        if (requireEditable && IsLocked(report.Status))
            return ServiceResult<CrashReport>.Conflict($"Report is locked in status {report.Status}.");

        return ServiceResult<CrashReport>.Ok(report);
    }

    public static bool IsLocked(CrashReportStatus status) =>
        status is CrashReportStatus.Submitted or CrashReportStatus.Verified or CrashReportStatus.Expired or CrashReportStatus.Cancelled;
}
