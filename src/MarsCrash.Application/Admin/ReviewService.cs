using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.CrashReports;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Application.Admin;

/// <summary>
/// Report review: every submission is checked by an admin of the area, who verifies it (final) or returns it
/// to the submitter with notes. A returned report is editable again with a fresh rework deadline and comes back
/// to the queue when resubmitted. Nobody reviews their own submission.
/// </summary>
public interface IReviewService
{
    Task<ReviewQueueResponse> QueueAsync(ReviewQueueQuery query, CancellationToken ct);
    Task<IReadOnlyList<ReviewSubmitterResponse>> SubmittersAsync(CrashReportStatus status, CancellationToken ct);
    Task<ServiceResult<ReviewDecisionResponse>> VerifyAsync(Guid reportId, CancellationToken ct);
    Task<ServiceResult<ReviewDecisionResponse>> ReturnAsync(Guid reportId, ReturnForReworkRequest req, CancellationToken ct);
}

public sealed class ReviewService(
    ICurrentUserContext user,
    IReportAccess access,
    IRepository<CrashReportReviewNote, Guid> reviewNotes,
    IReadRepository<CrashReport, Guid> readReports,
    IReadRepository<AuthorityOffice, Guid> offices,
    IReadRepository<SystemSetting, string> settings,
    IUserDirectory directory,
    IAuditTrail audit,
    IReportEventPublisher events,
    IUnitOfWork uow) : IReviewService
{
    private const int MaxPageSize = 50;

    public async Task<ReviewQueueResponse> QueueAsync(ReviewQueueQuery q, CancellationToken ct)
    {
        var size = Math.Clamp(q.PageSize, 1, MaxPageSize);
        var total = await readReports.CountAsync(new ReviewQueueSpec(user, q.Status, q.SubmittedBy, q.OfficerId, q.Search), ct);
        var page = Math.Clamp(q.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
        var rows = await readReports.ListAsync(
            new ReviewQueueSpec(user, q.Status, q.SubmittedBy, q.OfficerId, q.Search, page, size, withSummary: true), ct);

        var names = await directory.NamesAsync(rows.Where(r => r.SubmittedByUserId.HasValue).Select(r => r.SubmittedByUserId!.Value), ct);
        var officeById = (await offices.ListAsync(new AllActiveOfficesSpec(), ct)).ToDictionary(o => o.Id);

        var items = rows.Select(r =>
        {
            var station = r.OccurredAtStationId is Guid s && officeById.TryGetValue(s, out var o) ? o : null;
            return new ReviewQueueItem(
                r.Id, r.MarsId, r.PaperBookBarcode, r.Status.ToString(), r.ReviewRound, r.SubmittedAtUtc,
                r.SubmittedByUserId, r.SubmittedByUserId is Guid u ? names.GetValueOrDefault(u) : null, r.SubmittedByCitizen,
                station?.Name, station?.District?.Name, r.ExpiresAtUtc, r.IsReworkOverdue, Summarise(r));
        }).ToList();

        Task<int> Count(CrashReportStatus status, bool overdue = false) =>
            readReports.CountAsync(new ReviewQueueSpec(user, status, overdueOnly: overdue), ct);

        var counts = new ReviewQueueCounts(
            AwaitingReview: await Count(CrashReportStatus.Submitted),
            Returned: await Count(CrashReportStatus.Returned),
            ReworkOverdue: await Count(CrashReportStatus.Returned, overdue: true),
            Verified: await Count(CrashReportStatus.Verified));

        return new ReviewQueueResponse(items, page, size, total, counts);
    }

    public async Task<IReadOnlyList<ReviewSubmitterResponse>> SubmittersAsync(CrashReportStatus status, CancellationToken ct)
    {
        var rows = await readReports.ListAsync(new ReviewQueueSpec(user, status, SubmitterKind.Officer), ct);
        var byUser = rows.Where(r => r.SubmittedByUserId.HasValue)
            .GroupBy(r => r.SubmittedByUserId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var names = await directory.NamesAsync(byUser.Keys, ct);
        return [.. byUser
            .Select(kv => new ReviewSubmitterResponse(kv.Key, names.GetValueOrDefault(kv.Key) ?? "Unknown officer", kv.Value))
            .OrderBy(s => s.Name)];
    }

    public async Task<ServiceResult<ReviewDecisionResponse>> VerifyAsync(Guid reportId, CancellationToken ct)
    {
        var loaded = await LoadForReviewAsync(reportId, ct);
        if (!loaded.IsSuccess) return loaded.As<ReviewDecisionResponse>();
        var report = loaded.Value!;
        var reviewerId = user.UserId!.Value;

        // The submit rules still apply: a report that could not be submitted today must not be verified.
        var blockers = SubmitRules.MissingSections(report);
        if (blockers.Count > 0)
            return ServiceResult<ReviewDecisionResponse>.Invalid(new Dictionary<string, string[]> { ["MissingSections"] = [.. blockers] });

        report.Verify(reviewerId); // tracked: saved by SaveChanges
        await audit.RecordAsync(report.Id, reviewerId, "ReviewVerified", new { round = report.ReviewRound }, ct: ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "Verified", ct);
        return ServiceResult<ReviewDecisionResponse>.Ok(new(report.Id, report.MarsId, report.Status.ToString(), report.ExpiresAtUtc));
    }

    public async Task<ServiceResult<ReviewDecisionResponse>> ReturnAsync(Guid reportId, ReturnForReworkRequest req, CancellationToken ct)
    {
        var loaded = await LoadForReviewAsync(reportId, ct);
        if (!loaded.IsSuccess) return loaded.As<ReviewDecisionResponse>();
        var report = loaded.Value!;
        var reviewerId = user.UserId!.Value;

        var reworkDays = int.TryParse((await settings.GetByIdAsync("DraftExpiryDays", ct))?.Value, out var d) ? d : 3;
        var reason = req.Reason.Trim();
        var notes = new List<(SectionCode? Section, string Note)> { (null, reason) };
        notes.AddRange((req.Notes ?? []).Where(n => !string.IsNullOrWhiteSpace(n.Note)).Select(n => (n.Section, n.Note.Trim())));

        // The report is tracked; the new notes are added explicitly so they are inserted, not treated as existing rows.
        foreach (var note in report.ReturnForRework(reviewerId, reason, notes, reworkDays))
            await reviewNotes.AddAsync(note, ct);
        await audit.RecordAsync(report.Id, reviewerId, "ReviewReturned",
            new { round = report.ReviewRound, reason, sections = notes.Where(n => n.Section.HasValue).Select(n => n.Section.ToString()) }, ct: ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "Returned", ct);
        return ServiceResult<ReviewDecisionResponse>.Ok(new(report.Id, report.MarsId, report.Status.ToString(), report.ExpiresAtUtc));
    }

    /// <summary>A submitted report in the reviewer's area that they did not submit themselves.</summary>
    private async Task<ServiceResult<CrashReport>> LoadForReviewAsync(Guid reportId, CancellationToken ct)
    {
        if (user.UserId is not Guid reviewerId) return ServiceResult<CrashReport>.Unauthorized();
        var loaded = await access.LoadAsync(reportId, track: true, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded;
        var report = loaded.Value!;

        if (report.Status != CrashReportStatus.Submitted)
            return ServiceResult<CrashReport>.Conflict($"Only reports awaiting review can be decided (this one is {report.Status}).");
        if (report.SubmittedByUserId == reviewerId || report.CreatedByUserId == reviewerId)
            return ServiceResult<CrashReport>.Forbidden("You can't review a report you captured or submitted. Another admin must review it.");
        return loaded;
    }

    private static ReviewCaptureSummary Summarise(CrashReport r) => new(
        SectionsSaved: r.SectionProgress.Count(s => s.IsSaved),
        Vehicles: r.Vehicles.Count,
        Drivers: r.Persons.Count(p => p.Role == PersonRole.Driver),
        Passengers: r.Persons.Count(p => p.Role == PersonRole.Passenger),
        Pedestrians: r.Persons.Count(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist),
        Fatal: r.Persons.Count(p => p.InjurySeverityCode == "1"),
        Serious: r.Persons.Count(p => p.InjurySeverityCode == "2"),
        Slight: r.Persons.Count(p => p.InjurySeverityCode == "3"),
        Factors: r.ContributoryFactors.Count,
        Witnesses: r.Witnesses.Count,
        Attachments: r.Attachments.Count,
        AttachmentsPending: r.Attachments.Count(a => a.ReviewStatus == AttachmentReviewStatus.PendingReview),
        AttachmentsRejected: r.Attachments.Count(a => a.ReviewStatus == AttachmentReviewStatus.Rejected),
        HasSketch: r.Attachments.Any(a => a.Category == AttachmentCategory.AccidentSketch),
        HasLocation: r.Location is not null);
}
