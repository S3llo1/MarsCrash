using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Contracts;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Application.Specifications;

public sealed class ActiveLookupsSpec : BaseSpecification<LookupCode>
{
    public ActiveLookupsSpec()
    {
        Where(l => l.IsActive);
        ApplyOrderBy(l => l.SortOrder);
    }
}

public sealed class AllProvincesSpec : BaseSpecification<Province>
{
    public AllProvincesSpec() => ApplyOrderBy(p => p.Id);
}

public sealed class DistrictsByProvinceSpec : BaseSpecification<District>
{
    public DistrictsByProvinceSpec(int provinceId)
    {
        Where(d => d.ProvinceId == provinceId);
        ApplyOrderBy(d => d.Name);
    }
}

public sealed class OfficesByDistrictSpec : BaseSpecification<AuthorityOffice>
{
    public OfficesByDistrictSpec(Guid districtId)
    {
        Where(o => o.DistrictId == districtId && o.IsActive);
        ApplyOrderBy(o => o.Name);
    }
}

public sealed class AllActiveOfficesSpec : BaseSpecification<AuthorityOffice>
{
    public AllActiveOfficesSpec()
    {
        Where(o => o.IsActive);
        AddInclude(o => o.District!);
    }
}

/// <summary>
/// Reports the user may see (by jurisdiction), newest first. Optional status filter, search on MARS ID /
/// paper book barcode / reporter ID, database paging, and a "draft expiring before" filter for the KPI count.
/// </summary>
public sealed class CrashReportsByJurisdictionSpec : BaseSpecification<CrashReport>
{
    public CrashReportsByJurisdictionSpec(
        ICurrentUserContext user,
        CrashReportStatus? statusFilter = null,
        string? search = null,
        int? page = null,
        int? pageSize = null,
        DateTimeOffset? draftExpiringBefore = null,
        bool mineOnly = false,
        string? sort = null,
        bool descending = true)
    {
        var userId = user.UserId;
        var scope = user.ScopeLevel;
        var provinceId = user.ProvinceId;
        var districtId = user.DistrictId;
        var officeId = user.AuthorityOfficeId;
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToUpperInvariant();

        Where(r =>
            (statusFilter == null || r.Status == statusFilter) &&
            (!mineOnly || r.CreatedByUserId == userId) &&
            (term == null || r.MarsId.Contains(term) || (r.PaperBookBarcode != null && r.PaperBookBarcode.Contains(term)) || r.ReporterIdNumber.Contains(term)) &&
            (draftExpiringBefore == null ||
                ((r.Status == CrashReportStatus.New || r.Status == CrashReportStatus.Incomplete || r.Status == CrashReportStatus.Returned) && r.ExpiresAtUtc != null && r.ExpiresAtUtc < draftExpiringBefore)) &&
            (
                scope == UserScopeLevel.National ||
                (scope == UserScopeLevel.Provincial && r.ProvinceId == provinceId) ||
                (scope == UserScopeLevel.District && r.DistrictId == districtId) ||
                (scope == UserScopeLevel.Station && (r.OccurredAtStationId == officeId || r.ReportedAtOfficeId == officeId || r.CreatedByUserId == userId)) ||
                r.CreatedByUserId == userId
            ));

        AddInclude(r => r.SectionProgress);
        System.Linq.Expressions.Expression<Func<CrashReport, object>> key = (sort ?? "created").ToLowerInvariant() switch
        {
            "updated" => r => r.UpdatedAtUtc ?? r.CreatedAtUtc,
            "marsid" => r => r.MarsId,
            "status" => r => r.Status,
            _ => r => r.CreatedAtUtc,
        };
        if (descending) ApplyOrderByDescending(key); else ApplyOrderBy(key);
        if (page is int p && pageSize is int size) ApplyPaging(p, size);
    }
}

public sealed class CrashReportDetailSpec : BaseSpecification<CrashReport>
{
    public CrashReportDetailSpec(Guid id, bool trackChanges = false)
    {
        Where(r => r.Id == id);
        AddInclude(r => r.SectionProgress);
        AddInclude(r => r.Location!);
        AddInclude(r => r.Environment!);
        AddInclude(r => r.OfficialReview!);
        AddInclude(r => r.Vehicles);
        AddInclude(r => r.Persons);
        AddInclude(r => r.ContributoryFactors);
        AddInclude(r => r.Witnesses);
        AddInclude(r => r.Attachments);
        AddInclude(r => r.ReviewNotes);
        AddInclude("Vehicles.DamageZones");
        AddInclude("Vehicles.DangerousGoods");
        AddInclude("Persons.DriverLicence");
        AddInclude("Persons.PedestrianDetails");
        AddInclude("Environment.WeatherConditions");
        if (trackChanges) EnableTracking();
    }
}

public sealed class ExpiringDraftsSpec : BaseSpecification<CrashReport>
{
    public ExpiringDraftsSpec(DateTimeOffset utcNow)
    {
        Where(r =>
            (r.Status == CrashReportStatus.New || r.Status == CrashReportStatus.Incomplete) &&
            r.ExpiresAtUtc != null &&
            r.ExpiresAtUtc <= utcNow);
        EnableTracking();
    }
}

public sealed class PendingAttachmentsSpec : BaseSpecification<CrashReportAttachment>
{
    public PendingAttachmentsSpec()
    {
        Where(a => a.ReviewStatus == AttachmentReviewStatus.PendingReview);
        ApplyOrderBy(a => a.CreatedAtUtc);
        EnableTracking();
    }
}

public sealed class AttachmentByIdSpec : BaseSpecification<CrashReportAttachment>
{
    public AttachmentByIdSpec(Guid id)
    {
        Where(a => a.Id == id);
        EnableTracking();
    }
}

public sealed class PendingTransfersSpec : BaseSpecification<StationTransfer>
{
    public PendingTransfersSpec(Guid? stationId = null)
    {
        Where(t => t.Status == TransferStatus.Pending && (stationId == null || t.ToStationId == stationId));
        ApplyOrderByDescending(t => t.CreatedAtUtc);
        EnableTracking();
    }
}

public sealed class AuditLogsByReportSpec : BaseSpecification<AuditLog>
{
    public AuditLogsByReportSpec(Guid crashReportId)
    {
        Where(a => a.CrashReportId == crashReportId);
        ApplyOrderByDescending(a => a.OccurredAtUtc);
    }
}

public sealed class CrashReportsAnalyticsSpec : BaseSpecification<CrashReport>
{
    public CrashReportsAnalyticsSpec(ICurrentUserContext user)
    {
        var scope = user.ScopeLevel;
        Where(r =>
            scope == UserScopeLevel.National ||
            (scope == UserScopeLevel.Provincial && r.ProvinceId == user.ProvinceId) ||
            (scope == UserScopeLevel.District && r.DistrictId == user.DistrictId) ||
            (scope == UserScopeLevel.Station && (r.OccurredAtStationId == user.AuthorityOfficeId || r.ReportedAtOfficeId == user.AuthorityOfficeId)));
        AddInclude(r => r.Persons);
    }
}
/// <summary>
/// Review queue: submitted / returned / verified reports in the reviewer's area (admins: district, province or
/// national), filtered by who submitted them. Paged when page and size are given.
/// </summary>
public sealed class ReviewQueueSpec : BaseSpecification<CrashReport>
{
    public ReviewQueueSpec(
        ICurrentUserContext user, CrashReportStatus status, SubmitterKind submittedBy = SubmitterKind.All,
        Guid? officerId = null, string? search = null, int? page = null, int? pageSize = null,
        bool withSummary = false, bool overdueOnly = false)
    {
        var scope = user.ScopeLevel;
        var provinceId = user.ProvinceId;
        var districtId = user.DistrictId;
        var officeId = user.AuthorityOfficeId;
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToUpperInvariant();
        var citizen = submittedBy == SubmitterKind.Citizen;
        var now = DateTimeOffset.UtcNow;

        Where(r =>
            r.Status == status &&
            (submittedBy == SubmitterKind.All || r.SubmittedByCitizen == citizen) &&
            (officerId == null || r.SubmittedByUserId == officerId) &&
            (!overdueOnly || r.ExpiresAtUtc < now) &&
            (term == null || r.MarsId.Contains(term) || (r.PaperBookBarcode != null && r.PaperBookBarcode.Contains(term))) &&
            (
                scope == UserScopeLevel.National ||
                (scope == UserScopeLevel.Provincial && r.ProvinceId == provinceId) ||
                (scope == UserScopeLevel.District && r.DistrictId == districtId) ||
                (scope == UserScopeLevel.Station && (r.OccurredAtStationId == officeId || r.ReportedAtOfficeId == officeId))
            ));

        if (withSummary)
        {
            AddInclude(r => r.SectionProgress);
            AddInclude(r => r.Location!);
            AddInclude(r => r.Vehicles);
            AddInclude(r => r.Persons);
            AddInclude(r => r.ContributoryFactors);
            AddInclude(r => r.Witnesses);
            AddInclude(r => r.Attachments);
        }
        // Oldest submission first: the queue is worked in order.
        ApplyOrderBy(r => r.SubmittedAtUtc!);
        if (page is int p && pageSize is int size) ApplyPaging(p, size);
    }
}
