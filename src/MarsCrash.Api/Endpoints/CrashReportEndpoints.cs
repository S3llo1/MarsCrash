using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Api.Endpoints;

public sealed record CreateCrashReportRequest(
    int ProvinceId,
    Guid? DistrictId,
    Guid? OccurredAtStationId,
    Guid? ReportedAtOfficeId,
    string? PaperBookBarcode);

public sealed record CancelCrashReportRequest(string Reason);

public static class CrashReportEndpoints
{
    public static void MapCrashReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports")
            .WithTags("CR1 Crash Reports (Main Record)")
            .RequireAuthorization();

        group.MapGet("/", async (
            CrashReportStatus? status,
            ICurrentUserContext currentUser,
            IReadRepository<CrashReport, Guid> repo,
            CancellationToken ct) =>
        {
            var reports = await repo.ListAsync(new CrashReportsByJurisdictionSpec(currentUser, status), ct);

            return Results.Ok(reports.Select((r, index) => new
            {
                rowNumber = index + 1,
                id = r.Id,
                reporterIdNumber = r.ReporterIdNumber,
                createdAtUtc = r.CreatedAtUtc,
                marsId = r.MarsId,
                paperBookBarcode = r.PaperBookBarcode,
                status = r.Status.ToString(),
                updatedAtUtc = r.UpdatedAtUtc ?? r.CreatedAtUtc,
                expiresAtUtc = r.ExpiresAtUtc,
                savedSections = r.SectionProgress.Count(s => s.IsSaved),
                totalSections = r.SectionProgress.Count
            }));
        });

        group.MapPost("/", async (
            CreateCrashReportRequest req,
            ICurrentUserContext currentUser,
            IReadRepository<Province, int> provinceRepo,
            IReadRepository<SystemSetting, string> settingRepo,
            IRepository<CrashReport, Guid> reportRepo,
            IRepository<AuditLog, Guid> auditRepo,
            IMarsIdGenerator marsIdGen,
            IUnitOfWork uow,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (currentUser.UserId is not Guid userId) return Results.Unauthorized();

            var province = await provinceRepo.GetByIdAsync(req.ProvinceId, ct);
            if (province is null) return Results.BadRequest(new { error = "Invalid provinceId." });

            var expirySetting = await settingRepo.GetByIdAsync("DraftExpiryDays", ct);
            var expiryDays = int.TryParse(expirySetting?.Value, out var d) ? d : 3;

            var marsId = await marsIdGen.NextMarsIdAsync(province.Code, ct);
            var report = new CrashReport(
                Guid.NewGuid(),
                marsId,
                currentUser.IdNumber ?? string.Empty,
                userId,
                req.ProvinceId,
                expiryDays);

            report.AssignJurisdiction(req.ProvinceId, req.DistrictId, req.OccurredAtStationId, req.ReportedAtOfficeId);
            report.SetPaperBookBarcode(req.PaperBookBarcode);

            await reportRepo.AddAsync(report, ct);
            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, userId, "Created",
                $"{{\"marsId\":\"{marsId}\"}}", http.Connection.RemoteIpAddress?.ToString()), ct);

            await uow.SaveChangesAsync(ct);

            return Results.Created($"/api/crash-reports/{report.Id}", new
            {
                id = report.Id,
                marsId = report.MarsId,
                status = report.Status.ToString(),
                expiresAtUtc = report.ExpiresAtUtc,
                sections = report.SectionProgress.Select(s => new { section = s.SectionCode.ToString(), s.IsSaved })
            });
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            ICurrentUserContext currentUser,
            IReadRepository<CrashReport, Guid> repo,
            CancellationToken ct) =>
        {
            var report = await repo.FirstOrDefaultAsync(new CrashReportDetailSpec(id), ct);
            if (report is null) return Results.NotFound();
            if (!CanAccessReport(report, currentUser)) return Results.Forbid();

            return Results.Ok(new
            {
                report.Id,
                report.MarsId,
                report.PaperBookBarcode,
                report.ReporterIdNumber,
                status = report.Status.ToString(),
                report.ProvinceId,
                report.DistrictId,
                report.OccurredAtStationId,
                report.ReportedAtOfficeId,
                report.ExpiresAtUtc,
                report.CreatedAtUtc,
                report.UpdatedAtUtc,
                sectionProgress = report.SectionProgress
                    .OrderBy(s => s.SectionCode)
                    .Select(s => new { section = s.SectionCode.ToString(), s.IsSaved, s.LastSavedAtUtc }),
                location = report.Location,
                environment = report.Environment,
                vehicles = report.Vehicles,
                persons = report.Persons,
                contributoryFactors = report.ContributoryFactors,
                witnesses = report.Witnesses,
                officialReview = report.OfficialReview,
                attachments = report.Attachments
            });
        });

        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            CancelCrashReportRequest req,
            ICurrentUserContext currentUser,
            IRepository<CrashReport, Guid> reportRepo,
            IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (currentUser.UserId is not Guid userId) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(req.Reason))
                return Results.BadRequest(new { error = "Cancellation reason is required (CR1 Rule 31)." });

            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
            if (report is null) return Results.NotFound();
            if (!CanAccessReport(report, currentUser)) return Results.Forbid();

            report.Cancel(req.Reason.Trim(), userId);
            reportRepo.Update(report);
            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, userId, "Rule31Cancelled",
                $"{{\"reason\":\"{req.Reason.Trim()}\"}}", http.Connection.RemoteIpAddress?.ToString()), ct);

            await uow.SaveChangesAsync(ct);
            return Results.Ok(new { report.Id, report.MarsId, status = report.Status.ToString(), report.CancelledReason });
        });

        // 5. Download Exact 4-Page CR1 PDF (+ ?certified=true for Rule 5)
        group.MapGet("/{id:guid}/pdf", async (
            Guid id,
            bool? certified,
            ICurrentUserContext currentUser,
            IReadRepository<CrashReport, Guid> reportRepo,
            IReadRepository<Province, int> provinceRepo,
            IReadRepository<AuthorityOffice, Guid> officeRepo,
            IRepository<AuditLog, Guid> auditRepo,
            IFileStorageService storage,
            ICr1PdfRenderer pdfRenderer,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id), ct);
            if (report is null) return Results.NotFound();
            if (!CanAccessReport(report, currentUser)) return Results.Forbid();

            var province = await provinceRepo.GetByIdAsync(report.ProvinceId, ct);
            var station = report.OccurredAtStationId.HasValue
                ? await officeRepo.GetByIdAsync(report.OccurredAtStationId.Value, ct) : null;

            byte[]? sketchBytes = null;
            var sketchAtt = report.Attachments.FirstOrDefault(a => a.Category == AttachmentCategory.AccidentSketch);
            if (sketchAtt is not null)
            {
                await using var stream = await storage.OpenReadAsync(sketchAtt.StorageBlobKey, ct);
                if (stream is not null)
                {
                    using var ms = new MemoryStream();
                    await stream.CopyToAsync(ms, ct);
                    sketchBytes = ms.ToArray();
                }
            }

            var isCertified = certified == true;
            var pdfBytes = await pdfRenderer.RenderCr1PdfAsync(
                report, province?.Code ?? "ZA", station?.Name, sketchBytes, isCertified, ct);

            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, currentUser.UserId,
                isCertified ? "CertifiedCopyIssued" : "PdfExported"), ct);
            await uow.SaveChangesAsync(ct);

            return Results.File(pdfBytes, "application/pdf", $"{report.MarsId}-CR1.pdf");
        });
    }

    internal static bool CanAccessReport(CrashReport r, ICurrentUserContext u) =>
        u.ScopeLevel == UserScopeLevel.National ||
        (u.ScopeLevel == UserScopeLevel.Provincial && r.ProvinceId == u.ProvinceId) ||
        (u.ScopeLevel == UserScopeLevel.District && r.DistrictId == u.DistrictId) ||
        (u.ScopeLevel == UserScopeLevel.Station && (r.OccurredAtStationId == u.AuthorityOfficeId || r.ReportedAtOfficeId == u.AuthorityOfficeId)) ||
        r.CreatedByUserId == u.UserId;
}