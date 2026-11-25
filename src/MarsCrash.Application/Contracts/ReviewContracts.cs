using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Contracts;

// ───────────── Report review (admins of the area review every submission) ─────────────

/// <summary>Who submitted: everyone, members of the public, or officials.</summary>
public enum SubmitterKind { All = 0, Citizen = 1, Officer = 2 }

/// <summary>GET /api/admin/review/reports. Status: Submitted (awaiting review, default), Returned or Verified.</summary>
public sealed record ReviewQueueQuery(
    CrashReportStatus Status = CrashReportStatus.Submitted,
    SubmitterKind SubmittedBy = SubmitterKind.All,
    Guid? OfficerId = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 25);

/// <summary>A report in the review queue with a summary of what was captured.</summary>
public sealed record ReviewQueueItem(
    Guid Id,
    string MarsId,
    string? PaperBookBarcode,
    string Status,
    int ReviewRound,
    DateTimeOffset? SubmittedAtUtc,
    Guid? SubmittedByUserId,
    string? SubmittedByName,
    bool SubmittedByCitizen,
    string? StationName,
    string? DistrictName,
    DateTimeOffset? ExpiresAtUtc,
    bool IsReworkOverdue,
    ReviewCaptureSummary Summary);

/// <summary>Counts for the summary column: enough to judge a report before opening it.</summary>
public sealed record ReviewCaptureSummary(
    int SectionsSaved,
    int Vehicles,
    int Drivers,
    int Passengers,
    int Pedestrians,
    int Fatal,
    int Serious,
    int Slight,
    int Factors,
    int Witnesses,
    int Attachments,
    int AttachmentsPending,
    int AttachmentsRejected,
    bool HasSketch,
    bool HasLocation);

public sealed record ReviewQueueCounts(int AwaitingReview, int Returned, int ReworkOverdue, int Verified);

public sealed record ReviewQueueResponse(IReadOnlyList<ReviewQueueItem> Items, int Page, int PageSize, int Total, ReviewQueueCounts Counts);

/// <summary>Officials who submitted reports in the reviewer's area (for the "officer" filter).</summary>
public sealed record ReviewSubmitterResponse(Guid UserId, string Name, int Reports);

/// <summary>One thing to fix. Section null = about the whole report.</summary>
public sealed record ReviewNoteRequest(SectionCode? Section, string Note);

/// <summary>Send back to the submitter: an overall reason plus optional notes per section.</summary>
public sealed record ReturnForReworkRequest(string Reason, IReadOnlyList<ReviewNoteRequest>? Notes);

public sealed record ReviewDecisionResponse(Guid Id, string MarsId, string Status, DateTimeOffset? ExpiresAtUtc);

/// <summary>A reviewer's note on a report (all rounds), shown to the submitter while reworking.</summary>
public sealed class ReviewNoteDto
{
    public int Round { get; init; }
    public SectionCode? Section { get; init; }
    public string Note { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
}
