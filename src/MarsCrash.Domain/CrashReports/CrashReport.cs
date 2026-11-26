using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Common;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Domain.CrashReports;

public sealed class CrashReport : AuditableEntity<Guid>
{
    private CrashReport() { }

    public CrashReport(Guid id, string marsId, string reporterIdNumber, Guid createdByUserId, int provinceId, int expiryDays = 3)
    {
        Id = id;
        MarsId = marsId;
        ReporterIdNumber = reporterIdNumber;
        CreatedByUserId = createdByUserId;
        ProvinceId = provinceId;
        Status = CrashReportStatus.New;
        ExpiresAtUtc = CreatedAtUtc.AddDays(expiryDays);

        foreach (var sec in Enum.GetValues<SectionCode>())
            SectionProgress.Add(new CrashReportSectionProgress(Guid.NewGuid(), id, sec));
    }

    public string MarsId { get; private set; } = string.Empty; // e.g. GP-2026-000001
    public string? PaperBookBarcode { get; private set; }      // e.g. GP1711945
    public string ReporterIdNumber { get; private set; } = string.Empty;

    // National Jurisdiction Foreign Keys
    public int ProvinceId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public Guid? OccurredAtStationId { get; private set; } // Rule 6
    public Guid? ReportedAtOfficeId { get; private set; }  // Rule 26

    public CrashReportStatus Status { get; private set; }
    public bool RequiresOfficerVerification { get; private set; }
    public bool RequiresChocorEscalation { get; private set; } // Rule 30 (Fatal)
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public string? CancelledReason { get; private set; }

    // Review (every submission is reviewed by an admin of the area)
    public Guid? SubmittedByUserId { get; private set; }
    /// <summary>The submitter was a member of the public, not an official (decided at submission).</summary>
    public bool SubmittedByCitizen { get; private set; }
    /// <summary>1 on first submission, +1 each time a returned report is submitted again.</summary>
    public int ReviewRound { get; private set; }
    public DateTimeOffset? ReturnedAtUtc { get; private set; }
    public string? ReturnReason { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public Guid? VerifiedByUserId { get; private set; }
    public byte[] RowVersion { get; private set; } = []; // Optimistic Concurrency

    // Navigation Properties
    public ICollection<CrashReportSectionProgress> SectionProgress { get; private set; } = [];
    public CrashLocation? Location { get; private set; }
    public CrashEnvironment? Environment { get; private set; }
    public CrashOfficialReview? OfficialReview { get; private set; }
    public ICollection<CrashVehicle> Vehicles { get; private set; } = [];
    public ICollection<CrashPerson> Persons { get; private set; } = [];
    public ICollection<CrashContributoryFactor> ContributoryFactors { get; private set; } = [];
    public ICollection<CrashWitness> Witnesses { get; private set; } = [];
    public ICollection<CrashReportAttachment> Attachments { get; private set; } = [];
    public ICollection<CrashReportReviewNote> ReviewNotes { get; private set; } = [];

    /// <summary>A returned report whose rework deadline has passed (flagged for the reviewer, never deleted).</summary>
    public bool IsReworkOverdue => Status == CrashReportStatus.Returned && ExpiresAtUtc < DateTimeOffset.UtcNow;

    public void AssignJurisdiction(int provinceId, Guid? districtId, Guid? occurredStationId, Guid? reportedOfficeId)
    {
        ProvinceId = provinceId;
        DistrictId = districtId;
        OccurredAtStationId = occurredStationId;
        ReportedAtOfficeId = reportedOfficeId;
    }

    public void MarkSectionSaved(SectionCode section, Guid userId)
    {
        if (Status == CrashReportStatus.New)
            Status = CrashReportStatus.Incomplete;

        var prog = SectionProgress.FirstOrDefault(s => s.SectionCode == section);
        prog?.MarkSaved();
        Touch(userId);
    }

    public void Submit(Guid userId, bool hasFatalitiesOrSevere, bool submittedByCitizen)
    {
        SubmittedByUserId = userId;
        SubmittedByCitizen = submittedByCitizen;
        ReviewRound++;
        Status = CrashReportStatus.Submitted;
        SubmittedAtUtc = DateTimeOffset.UtcNow;
        ExpiresAtUtc = null;
        RequiresChocorEscalation = hasFatalitiesOrSevere;
        RequiresOfficerVerification = submittedByCitizen && hasFatalitiesOrSevere;
        Touch(userId);
    }

    public void Expire()
    {
        if (Status is CrashReportStatus.New or CrashReportStatus.Incomplete)
        {
            Status = CrashReportStatus.Expired;
            Touch();
        }
    }

    public void ExtendOrReopenDraft(int extraHours, Guid adminUserId)
    {
        if (Status == CrashReportStatus.Expired)
            Status = CrashReportStatus.Incomplete;

        ExpiresAtUtc = (ExpiresAtUtc ?? DateTimeOffset.UtcNow).AddHours(extraHours);
        Touch(adminUserId);
    }

    public void Cancel(string reason, Guid adminUserId)
    {
        Status = CrashReportStatus.Cancelled;
        CancelledReason = reason;
        CancelledAtUtc = DateTimeOffset.UtcNow;
        ExpiresAtUtc = null;
        Touch(adminUserId);
    }

    public void SetPaperBookBarcode(string? barcode) => PaperBookBarcode = barcode?.Trim().ToUpperInvariant();

    /// <summary>Reviewer accepts the submission: final and locked.</summary>
    public void Verify(Guid reviewerId)
    {
        if (Status != CrashReportStatus.Submitted) throw new InvalidOperationException("Only a submitted report can be verified.");
        Status = CrashReportStatus.Verified;
        VerifiedAtUtc = DateTimeOffset.UtcNow;
        VerifiedByUserId = reviewerId;
        Touch(reviewerId);
    }

    /// <summary>
    /// Reviewer sends the report back to the submitter with notes (overall and per section). It becomes editable
    /// again with a fresh rework deadline; notes from earlier rounds are kept.
    /// </summary>
    /// <returns>The notes added in this round (to be stored as new rows).</returns>
    public IReadOnlyList<CrashReportReviewNote> ReturnForRework(Guid reviewerId, string reason, IEnumerable<(SectionCode? Section, string Note)> notes, int reworkDays)
    {
        if (Status != CrashReportStatus.Submitted) throw new InvalidOperationException("Only a submitted report can be returned.");
        Status = CrashReportStatus.Returned;
        ReturnedAtUtc = DateTimeOffset.UtcNow;
        ReturnReason = reason;
        ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(reworkDays);
        var added = notes.Select(n => new CrashReportReviewNote(Guid.NewGuid(), Id, ReviewRound, n.Section, n.Note, reviewerId)).ToList();
        foreach (var note in added) ReviewNotes.Add(note);
        Touch(reviewerId);
        return added;
    }
}

/// <summary>What a reviewer asked to fix, per round; Section null = about the whole report.</summary>
public sealed class CrashReportReviewNote : EntityBase<Guid>
{
    private CrashReportReviewNote() { }
    public CrashReportReviewNote(Guid id, Guid crashReportId, int round, SectionCode? section, string note, Guid reviewerId)
    {
        Id = id; CrashReportId = crashReportId; Round = round; Section = section; Note = note;
        ReviewerUserId = reviewerId; CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid CrashReportId { get; private set; }
    public int Round { get; private set; }
    public SectionCode? Section { get; private set; }
    public string Note { get; private set; } = string.Empty;
    public Guid ReviewerUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
}

public sealed class CrashReportSectionProgress : EntityBase<Guid>
{
    private CrashReportSectionProgress() { }
    public CrashReportSectionProgress(Guid id, Guid crashReportId, SectionCode sectionCode)
    {
        Id = id; CrashReportId = crashReportId; SectionCode = sectionCode;
    }

    public Guid CrashReportId { get; private set; }
    public SectionCode SectionCode { get; private set; }
    public bool IsSaved { get; private set; }
    public DateTimeOffset? LastSavedAtUtc { get; private set; }

    public void MarkSaved()
    {
        IsSaved = true;
        LastSavedAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class StationTransfer : AuditableEntity<Guid> // Rule 28
{
    private StationTransfer() { }
    public StationTransfer(Guid id, Guid crashReportId, Guid fromOfficeId, Guid toStationId)
    {
        Id = id; CrashReportId = crashReportId; FromOfficeId = fromOfficeId; ToStationId = toStationId;
    }

    public Guid CrashReportId { get; private set; }
    public Guid FromOfficeId { get; private set; }
    public Guid ToStationId { get; private set; }
    public TransferStatus Status { get; private set; } = TransferStatus.Pending;
    public string? Notes { get; private set; }
    public void Accept(Guid officerId) { Status = TransferStatus.Accepted; Touch(officerId); }
}