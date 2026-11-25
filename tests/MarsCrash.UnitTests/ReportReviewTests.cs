using MarsCrash.Application.CrashReports;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.UnitTests;

/// <summary>The review workflow on the report itself: submit, return for rework, resubmit, verify.</summary>
public class ReportReviewTests
{
    private static readonly Guid Citizen = Guid.NewGuid();
    private static readonly Guid Reviewer = Guid.NewGuid();

    private static CrashReport Submitted()
    {
        var r = new CrashReport(Guid.NewGuid(), "GP-2026-000001", "9001015800088", Citizen, provinceId: 3);
        r.Submit(Citizen, hasFatalitiesOrSevere: false, submittedByCitizen: true);
        return r;
    }

    [Fact]
    public void Submit_records_who_submitted_and_starts_round_one()
    {
        var r = Submitted();

        Assert.Equal(CrashReportStatus.Submitted, r.Status);
        Assert.Equal(Citizen, r.SubmittedByUserId);
        Assert.True(r.SubmittedByCitizen);
        Assert.Equal(1, r.ReviewRound);
        Assert.True(ReportAccess.IsLocked(r.Status));
    }

    [Fact]
    public void Returned_report_is_editable_again_with_a_rework_deadline_and_notes()
    {
        var r = Submitted();

        var notes = r.ReturnForRework(Reviewer, "Vehicles missing", [(null, "Vehicles missing"), (SectionCode.B, "Add both vehicles")], reworkDays: 3);

        Assert.Equal(CrashReportStatus.Returned, r.Status);
        Assert.False(ReportAccess.IsLocked(r.Status));
        Assert.Equal("Vehicles missing", r.ReturnReason);
        Assert.InRange(r.ExpiresAtUtc!.Value, DateTimeOffset.UtcNow.AddDays(3).AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(3).AddMinutes(1));
        Assert.Equal(2, notes.Count);
        Assert.All(notes, n => Assert.Equal(1, n.Round));
        Assert.Contains(r.ReviewNotes, n => n.Section == SectionCode.B && n.Note == "Add both vehicles");
        Assert.False(r.IsReworkOverdue);
    }

    [Fact]
    public void Resubmitting_starts_the_next_round_and_keeps_earlier_notes()
    {
        var r = Submitted();
        r.ReturnForRework(Reviewer, "Fix B", [(SectionCode.B, "Add both vehicles")], 3);

        r.Submit(Citizen, hasFatalitiesOrSevere: false, submittedByCitizen: true);

        Assert.Equal(CrashReportStatus.Submitted, r.Status);
        Assert.Equal(2, r.ReviewRound);
        Assert.Null(r.ExpiresAtUtc);
        Assert.Single(r.ReviewNotes);
    }

    [Fact]
    public void Verified_report_is_final()
    {
        var r = Submitted();

        r.Verify(Reviewer);

        Assert.Equal(CrashReportStatus.Verified, r.Status);
        Assert.Equal(Reviewer, r.VerifiedByUserId);
        Assert.True(ReportAccess.IsLocked(r.Status));
        Assert.Throws<InvalidOperationException>(() => r.ReturnForRework(Reviewer, "late", [], 3));
    }

    [Fact]
    public void Only_a_submitted_report_can_be_decided()
    {
        var draft = new CrashReport(Guid.NewGuid(), "GP-2026-000002", "9001015800088", Citizen, provinceId: 3);

        Assert.Throws<InvalidOperationException>(() => draft.Verify(Reviewer));
        Assert.Throws<InvalidOperationException>(() => draft.ReturnForRework(Reviewer, "x", [], 3));
    }

    [Fact]
    public void Returned_report_past_its_deadline_is_flagged_overdue_not_expired()
    {
        var r = Submitted();
        r.ReturnForRework(Reviewer, "Fix", [], reworkDays: -1);

        r.Expire(); // the nightly expiry only closes drafts

        Assert.Equal(CrashReportStatus.Returned, r.Status);
        Assert.True(r.IsReworkOverdue);
    }
}
