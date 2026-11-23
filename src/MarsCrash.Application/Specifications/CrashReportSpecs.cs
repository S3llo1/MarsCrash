using MarsCrash.Application.Abstractions;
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

public sealed class CrashReportsByJurisdictionSpec : BaseSpecification<CrashReport>
{
    public CrashReportsByJurisdictionSpec(ICurrentUserContext user, CrashReportStatus? statusFilter = null)
    {
        var userId = user.UserId;
        var scope = user.ScopeLevel;
        var provinceId = user.ProvinceId;
        var districtId = user.DistrictId;
        var officeId = user.AuthorityOfficeId;

        Where(r =>
            (statusFilter == null || r.Status == statusFilter) &&
            (
                scope == UserScopeLevel.National ||
                (scope == UserScopeLevel.Provincial && r.ProvinceId == provinceId) ||
                (scope == UserScopeLevel.District && r.DistrictId == districtId) ||
                (scope == UserScopeLevel.Station && (r.OccurredAtStationId == officeId || r.ReportedAtOfficeId == officeId || r.CreatedByUserId == userId)) ||
                r.CreatedByUserId == userId
            ));

        AddInclude(r => r.SectionProgress);
        ApplyOrderByDescending(r => r.CreatedAtUtc);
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