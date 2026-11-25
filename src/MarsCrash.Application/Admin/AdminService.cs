using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.CrashReports;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Admin;

/// <summary>Officer and admin governance actions on reports: moderation, Rule 28/29, draft overrides, audit, analytics.</summary>
public interface IAdminService
{
    Task<IReadOnlyList<PendingAttachmentResponse>> PendingAttachmentsAsync(CancellationToken ct);
    Task<ServiceResult<AttachmentReviewedResponse>> ReviewAttachmentAsync(Guid attachmentId, ReviewAttachmentRequest req, CancellationToken ct);
    Task<ServiceResult<DraftExtendedResponse>> ExtendDraftAsync(Guid reportId, ExtendDraftRequest req, CancellationToken ct);
    Task<ServiceResult<FatalUpdateResponse>> MarkFatalAsync(Guid reportId, Guid personId, Rule29FatalUpdateRequest req, CancellationToken ct);
    Task<IReadOnlyList<StationTransfer>> PendingTransfersAsync(CancellationToken ct);
    Task<ServiceResult<TransferAcceptedResponse>> AcceptTransferAsync(Guid transferId, CancellationToken ct);
    Task<ServiceResult<IReadOnlyList<AuditLog>>> AuditLogsAsync(Guid reportId, CancellationToken ct);
    Task<AnalyticsSummaryResponse> AnalyticsAsync(CancellationToken ct);
}

public sealed class AdminService(
    ICurrentUserContext user,
    IReportAccess access,
    IReadRepository<CrashReport, Guid> reports,
    IRepository<CrashReportAttachment, Guid> attachments,
    IRepository<StationTransfer, Guid> transfers,
    IReadRepository<AuditLog, Guid> auditLogs,
    IAuditTrail audit,
    IReportEventPublisher events,
    IUnitOfWork uow) : IAdminService
{
    private const string FatalCode = "1";
    private const int DefaultExtensionHours = 48;
    private const int MaxExtensionHours = 24 * 14;
    private const int Rule29Days = 30;

    // ───────────── Moderation ─────────────

    /// <summary>
    /// FIX: used to return every pending upload in the country. Now only reports in the officer's jurisdiction,
    /// oldest first, with the report's MARS ID and status so the queue can show them without another call.
    /// </summary>
    public async Task<IReadOnlyList<PendingAttachmentResponse>> PendingAttachmentsAsync(CancellationToken ct)
    {
        var pending = await attachments.ListAsync(new PendingAttachmentsSpec(), ct);
        var reportCache = new Dictionary<Guid, CrashReport?>();
        var result = new List<PendingAttachmentResponse>();

        foreach (var a in pending.OrderBy(a => a.CreatedAtUtc))
        {
            if (!reportCache.TryGetValue(a.CrashReportId, out var report))
            {
                report = await reports.GetByIdAsync(a.CrashReportId, ct);
                reportCache[a.CrashReportId] = report;
            }
            if (report is null || !access.CanAccess(report)) continue;

            result.Add(new PendingAttachmentResponse(
                a.Id, a.CrashReportId, report.MarsId, report.Status.ToString(), a.Category.ToString(),
                a.OriginalFileName, a.ContentType, a.FileSizeBytes, a.CreatedAtUtc));
        }
        return result;
    }

    /// <summary>FIX: any official could verify or reject uploads on any report.</summary>
    public async Task<ServiceResult<AttachmentReviewedResponse>> ReviewAttachmentAsync(Guid attachmentId, ReviewAttachmentRequest req, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return ServiceResult<AttachmentReviewedResponse>.Unauthorized();
        if (!req.Approve && string.IsNullOrWhiteSpace(req.RejectionReason))
            return ServiceResult<AttachmentReviewedResponse>.Invalid("A reason is required when rejecting an upload.");

        var att = await attachments.FirstOrDefaultAsync(new AttachmentByIdSpec(attachmentId), ct);
        if (att is null) return ServiceResult<AttachmentReviewedResponse>.NotFound("Attachment not found.");

        var report = await reports.GetByIdAsync(att.CrashReportId, ct);
        if (report is null || !access.CanAccess(report)) return ServiceResult<AttachmentReviewedResponse>.Forbidden();

        if (req.Approve) att.Verify(userId);
        else att.Reject(userId, req.RejectionReason!.Trim());

        attachments.Update(att);
        await audit.RecordAsync(att.CrashReportId, userId,
            req.Approve ? "AttachmentVerified" : "AttachmentRejected",
            req.Approve ? null : new { attachmentId, reason = att.RejectionReason }, ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<AttachmentReviewedResponse>.Ok(new(att.Id, att.ReviewStatus.ToString(), att.RejectionReason));
    }

    // ───────────── 3-day rule override ─────────────

    public async Task<ServiceResult<DraftExtendedResponse>> ExtendDraftAsync(Guid reportId, ExtendDraftRequest req, CancellationToken ct)
    {
        var hours = req.ExtraHours <= 0 ? DefaultExtensionHours : req.ExtraHours;
        if (hours > MaxExtensionHours)
            return ServiceResult<DraftExtendedResponse>.Invalid($"A draft can be extended by at most {MaxExtensionHours / 24} days at a time.");

        var loaded = await access.LoadAsync(reportId, track: true, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<DraftExtendedResponse>();
        var report = loaded.Value!;

        if (report.Status is CrashReportStatus.Submitted or CrashReportStatus.Cancelled)
            return ServiceResult<DraftExtendedResponse>.Conflict($"A {report.Status} report cannot be extended.");

        report.ExtendOrReopenDraft(hours, user.UserId!.Value);
        await audit.RecordAsync(report.Id, user.UserId, "DraftExtended", new { hours }, ct: ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "DraftExtended", ct);

        return ServiceResult<DraftExtendedResponse>.Ok(new(report.Id, report.MarsId, report.Status.ToString(), report.ExpiresAtUtc));
    }

    // ───────────── Rule 29: 30-day fatal update ─────────────

    public async Task<ServiceResult<FatalUpdateResponse>> MarkFatalAsync(Guid reportId, Guid personId, Rule29FatalUpdateRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Reason))
            return ServiceResult<FatalUpdateResponse>.Invalid("Reason is required for Rule 29 fatal update.");

        var loaded = await access.LoadAsync(reportId, track: true, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<FatalUpdateResponse>();
        var report = loaded.Value!;

        if (report.Status == CrashReportStatus.Cancelled)
            return ServiceResult<FatalUpdateResponse>.Conflict("A cancelled report cannot be updated.");

        // SA date, so a crash late on the 30th isn't cut off by UTC.
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(2));
        if (report.Location is not null && today.DayNumber - report.Location.CrashDate.DayNumber > Rule29Days)
            return ServiceResult<FatalUpdateResponse>.Invalid($"CR1 Rule 29: Fatal updates must occur within {Rule29Days} days of crash date.");

        var person = report.Persons.FirstOrDefault(p => p.Id == personId);
        if (person is null) return ServiceResult<FatalUpdateResponse>.NotFound("Person not found on report.");
        if (person.InjurySeverityCode == FatalCode)
            return ServiceResult<FatalUpdateResponse>.Ok(new(person.Id, person.Surname, person.InjurySeverityCode));

        var previous = person.InjurySeverityCode;
        person.InjurySeverityCode = FatalCode;
        await audit.RecordAsync(report.Id, user.UserId, "Rule29FatalUpdate",
            new { personId, previousSeverity = previous, reason = req.Reason.Trim() }, ct: ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "FatalUpdated", ct);

        return ServiceResult<FatalUpdateResponse>.Ok(new(person.Id, person.Surname, person.InjurySeverityCode));
    }

    // ───────────── Rule 28: station transfers ─────────────

    public async Task<IReadOnlyList<StationTransfer>> PendingTransfersAsync(CancellationToken ct) =>
        await transfers.ListAsync(new PendingTransfersSpec(user.AuthorityOfficeId), ct);

    public async Task<ServiceResult<TransferAcceptedResponse>> AcceptTransferAsync(Guid transferId, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return ServiceResult<TransferAcceptedResponse>.Unauthorized();

        var transfer = await transfers.FirstOrDefaultAsync(new TransferByIdSpec(transferId), ct);
        if (transfer is null) return ServiceResult<TransferAcceptedResponse>.NotFound("Transfer not found.");

        // Only the receiving station, or provincial/national scope, may accept.
        var canAccept = user.ScopeLevel is UserScopeLevel.National or UserScopeLevel.Provincial
            || transfer.ToStationId == user.AuthorityOfficeId;
        if (!canAccept) return ServiceResult<TransferAcceptedResponse>.Forbidden("Only the receiving station can accept this transfer.");

        transfer.Accept(userId);
        transfers.Update(transfer);
        await audit.RecordAsync(transfer.CrashReportId, userId, "Rule28TransferAccepted", new { transferId }, ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<TransferAcceptedResponse>.Ok(new(transfer.Id, transfer.Status.ToString()));
    }

    // ───────────── Audit & analytics ─────────────

    public async Task<ServiceResult<IReadOnlyList<AuditLog>>> AuditLogsAsync(Guid reportId, CancellationToken ct)
    {
        var loaded = await access.LoadAsync(reportId, track: false, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<IReadOnlyList<AuditLog>>();

        var logs = await auditLogs.ListAsync(new AuditLogsByReportSpec(reportId), ct);
        return ServiceResult<IReadOnlyList<AuditLog>>.Ok(logs);
    }

    public async Task<AnalyticsSummaryResponse> AnalyticsAsync(CancellationToken ct)
    {
        var list = await reports.ListAsync(new CrashReportsAnalyticsSpec(user), ct);
        return new AnalyticsSummaryResponse(
            list.Count,
            list.GroupBy(r => r.Status.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            list.Count(r => r.RequiresChocorEscalation),
            list.SelectMany(r => r.Persons).Count(p => p.InjurySeverityCode == FatalCode));
    }

    private sealed class TransferByIdSpec : BaseSpecification<StationTransfer>
    {
        public TransferByIdSpec(Guid id)
        {
            Where(t => t.Id == id);
            EnableTracking();
        }
    }
}
