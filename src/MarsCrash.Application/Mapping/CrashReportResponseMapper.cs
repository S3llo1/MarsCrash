using MarsCrash.Application.Contracts;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.CrashReports;
using Riok.Mapperly.Abstractions;

namespace MarsCrash.Application.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class CrashReportResponseMapper
{
    public static CrashReportDetailResponse ToDetail(CrashReport report)
    {
        var detail = ToDetailCore(report);
        detail.SectionProgress = report.SectionProgress
            .OrderBy(s => s.SectionCode)
            .Select(s => new SectionStateResponse(s.SectionCode.ToString(), s.IsSaved, s.LastSavedAtUtc))
            .ToList();
        detail.Attachments = report.Attachments.OrderBy(a => a.CreatedAtUtc).Select(ToDto).ToList();
        detail.SubmitBlockers = CrashReports.SubmitRules.Blockers(report);
        return detail;
    }

    public static CrashReportListItemResponse ToListItem(CrashReport r, int rowNumber) => new(
        rowNumber,
        r.Id,
        r.ReporterIdNumber,
        r.CreatedAtUtc,
        r.MarsId,
        r.PaperBookBarcode,
        r.Status.ToString(),
        r.UpdatedAtUtc ?? r.CreatedAtUtc,
        r.ExpiresAtUtc,
        r.SectionProgress.Count(s => s.IsSaved),
        r.SectionProgress.Count);

    public static CrashReportCreatedResponse ToCreated(CrashReport r) => new(
        r.Id,
        r.MarsId,
        r.Status.ToString(),
        r.ExpiresAtUtc,
        r.SectionProgress.Select(s => new SectionStateResponse(s.SectionCode.ToString(), s.IsSaved, s.LastSavedAtUtc)).ToList());

    public static SectionSavedResponse ToSectionSaved(CrashReport r, string section) =>
        new(section, r.Status.ToString(), r.UpdatedAtUtc);

    [MapperIgnoreTarget(nameof(CrashReportDetailResponse.SectionProgress))]
    [MapperIgnoreTarget(nameof(CrashReportDetailResponse.Attachments))]
    [MapperIgnoreTarget(nameof(CrashReportDetailResponse.SubmitBlockers))]
    private static partial CrashReportDetailResponse ToDetailCore(CrashReport report);

    [MapperIgnoreSource(nameof(CrashVehicle.Occupants))]
    private static partial VehicleDto ToDto(CrashVehicle vehicle);

    [MapperIgnoreSource(nameof(CrashEnvironment.AccidentSketchBlobKey))]
    private static partial EnvironmentDto ToDto(CrashEnvironment environment);

    [MapperIgnoreSource(nameof(CrashOfficialReview.InspectedSignatureBlobKey))]
    [MapperIgnoreSource(nameof(CrashOfficialReview.CompletedBySignatureBlobKey))]
    private static partial OfficialReviewDto ToDto(CrashOfficialReview review);

    public static partial AttachmentDto ToDto(CrashReportAttachment attachment);
}
