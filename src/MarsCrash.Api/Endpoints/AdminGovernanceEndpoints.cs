using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Attachments;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Api.Endpoints;

public sealed record ReviewAttachmentRequest(bool Approve, string? RejectionReason);
public sealed record ExtendDraftRequest(int ExtraHours);
public sealed record Rule29FatalUpdateRequest(string Reason);
public sealed record AssignUserOfficeRequest(string Role, UserScopeLevel ScopeLevel, int? ProvinceId, Guid? DistrictId, Guid? AuthorityOfficeId);

public static class AdminGovernanceEndpoints
{
    public static void MapAdminGovernanceEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin")
            .WithTags("Admin & Law Enforcement Governance")
            .RequireAuthorization(p => p.RequireRole("Officer", "DistrictAdmin", "NationalAdmin"));

        // 1. Moderate Pending Uploads
        admin.MapGet("/attachments/pending", async (IReadRepository<CrashReportAttachment, Guid> repo, CancellationToken ct) =>
        {
            var items = await repo.ListAsync(new PendingAttachmentsSpec(), ct);
            return Results.Ok(items.Select(a => new
            {
                a.Id,
                a.CrashReportId,
                category = a.Category.ToString(),
                a.OriginalFileName,
                a.FileSizeBytes,
                a.CreatedAtUtc
            }));
        });

        admin.MapPost("/attachments/{attachmentId:guid}/review", async (
            Guid attachmentId, ReviewAttachmentRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReportAttachment, Guid> repo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            var att = await repo.FirstOrDefaultAsync(new AttachmentByIdSpec(attachmentId), ct);
            if (att is null) return Results.NotFound();

            if (req.Approve) att.Verify(currentUser.UserId!.Value);
            else att.Reject(currentUser.UserId!.Value, req.RejectionReason ?? "Rejected by reviewer.");

            repo.Update(att);
            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), att.CrashReportId, currentUser.UserId,
                req.Approve ? "AttachmentVerified" : "AttachmentRejected"), ct);
            await uow.SaveChangesAsync(ct);

            return Results.Ok(new { att.Id, reviewStatus = att.ReviewStatus.ToString(), att.RejectionReason });
        });

        // 2. Extend or Reopen Expired Draft (3-Day Rule Override)
        admin.MapPost("/crash-reports/{id:guid}/extend-draft", async (
            Guid id, ExtendDraftRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();

            report.ExtendOrReopenDraft(req.ExtraHours <= 0 ? 48 : req.ExtraHours, currentUser.UserId!.Value);
            reportRepo.Update(report);
            await auditRepo.AddAsync(new AuditLog(Guid.NewGuid(), report.Id, currentUser.UserId, "DraftExtended"), ct);
            await uow.SaveChangesAsync(ct);

            return Results.Ok(new { report.Id, report.MarsId, status = report.Status.ToString(), report.ExpiresAtUtc });
        });

        // 3. Rule 29: Regulated 30-Day Fatal Injury Update
        admin.MapPost("/crash-reports/{id:guid}/persons/{personId:guid}/mark-fatal", async (
            Guid id, Guid personId, Rule29FatalUpdateRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Reason))
                return Results.BadRequest(new { error = "Reason is required for Rule 29 fatal update." });

            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();

            if (report.Location is not null && DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - report.Location.CrashDate.DayNumber > 30)
                return Results.BadRequest(new { error = "CR1 Rule 29: Fatal updates must occur within 30 days of crash date." });

            var person = report.Persons.FirstOrDefault(p => p.Id == personId);
            if (person is null) return Results.NotFound(new { error = "Person not found on report." });

            person.InjurySeverityCode = "1"; // Fatal
            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, currentUser.UserId, "Rule29FatalUpdate",
                $"{{\"personId\":\"{personId}\",\"reason\":\"{req.Reason.Trim()}\"}}"), ct);
            await uow.SaveChangesAsync(ct);

            return Results.Ok(new { person.Id, person.Surname, injurySeverityCode = person.InjurySeverityCode });
        });

        // 4. Rule 28: Cross-Station Transfers Queue & Acceptance
        admin.MapGet("/transfers", async (ICurrentUserContext currentUser, IReadRepository<StationTransfer, Guid> repo, CancellationToken ct) =>
        {
            var transfers = await repo.ListAsync(new PendingTransfersSpec(currentUser.AuthorityOfficeId), ct);
            return Results.Ok(transfers);
        });

        admin.MapPost("/transfers/{transferId:guid}/accept", async (
            Guid transferId, ICurrentUserContext currentUser,
            IRepository<StationTransfer, Guid> repo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            var transfer = await repo.FirstOrDefaultAsync(new PendingTransfersSpec(), ct);
            if (transfer is null || transfer.Id != transferId) return Results.NotFound();

            transfer.Accept(currentUser.UserId!.Value);
            repo.Update(transfer);
            await auditRepo.AddAsync(new AuditLog(Guid.NewGuid(), transfer.CrashReportId, currentUser.UserId, "Rule28TransferAccepted"), ct);
            await uow.SaveChangesAsync(ct);

            return Results.Ok(new { transfer.Id, status = transfer.Status.ToString() });
        });

        // 5. Audit Logs & Analytics Dashboard
        admin.MapGet("/crash-reports/{id:guid}/audit-logs", async (Guid id, IReadRepository<AuditLog, Guid> repo, CancellationToken ct) =>
        {
            var logs = await repo.ListAsync(new AuditLogsByReportSpec(id), ct);
            return Results.Ok(logs);
        });

        admin.MapGet("/analytics/summary", async (
            ICurrentUserContext currentUser, IReadRepository<CrashReport, Guid> repo, CancellationToken ct) =>
        {
            var reports = await repo.ListAsync(new CrashReportsAnalyticsSpec(currentUser), ct);
            return Results.Ok(new
            {
                totalReports = reports.Count,
                byStatus = reports.GroupBy(r => r.Status.ToString()).ToDictionary(g => g.Key, g => g.Count()),
                chocorEscalations = reports.Count(r => r.RequiresChocorEscalation),
                totalFatalities = reports.SelectMany(r => r.Persons).Count(p => p.InjurySeverityCode == "1")
            });
        });

        // 6. User Role & Jurisdiction Assignment (DistrictAdmin / NationalAdmin)
        admin.MapGet("/users", async (UserManager<ApplicationUser> userManager, CancellationToken ct) =>
        {
            var users = await userManager.Users.OrderByDescending(u => u.CreatedAtUtc).Take(100).ToListAsync(ct);
            return Results.Ok(users.Select(u => new { u.Id, u.IdNumber, u.Email, u.FirstName, u.LastName, u.IsActivated }));
        }).RequireAuthorization(p => p.RequireRole("DistrictAdmin", "NationalAdmin"));

        admin.MapPost("/users/{userId:guid}/assign-office", async (
            Guid userId, AssignUserOfficeRequest req,
            UserManager<ApplicationUser> userManager,
            IRepository<UserOfficeAssignment, Guid> assignRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null) return Results.NotFound();

            if (!await userManager.IsInRoleAsync(user, req.Role))
                await userManager.AddToRoleAsync(user, req.Role);

            await assignRepo.AddAsync(new UserOfficeAssignment(
                Guid.NewGuid(), userId, req.ScopeLevel, req.ProvinceId, req.DistrictId, req.AuthorityOfficeId), ct);
            await uow.SaveChangesAsync(ct);

            return Results.Ok(new { userId, req.Role, scopeLevel = req.ScopeLevel.ToString() });
        }).RequireAuthorization(p => p.RequireRole("DistrictAdmin", "NationalAdmin"));
    }
}