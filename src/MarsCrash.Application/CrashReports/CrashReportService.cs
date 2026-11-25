using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Mapping;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;

namespace MarsCrash.Application.CrashReports;

public interface ICrashReportService
{
    Task<CrashReportPageResponse> ListAsync(CrashReportListQuery query, CancellationToken ct);

    /// <summary>The filtered list as CSV (admins), newest first, at most <see cref="CrashReportService.MaxExportRows"/> rows.</summary>
    Task<ServiceResult<CsvFile>> ExportCsvAsync(CrashReportListQuery query, CancellationToken ct);
    Task<ServiceResult<CrashReportCreatedResponse>> CreateAsync(CreateCrashReportRequest req, string? ipAddress, CancellationToken ct);
    Task<ServiceResult<CrashReportDetailResponse>> GetAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<CrashReportCancelledResponse>> CancelAsync(Guid id, CancelCrashReportRequest req, string? ipAddress, CancellationToken ct);
    Task<ServiceResult<PdfFile>> RenderPdfAsync(Guid id, bool certified, CancellationToken ct);
}

public sealed class CrashReportService(
    ICurrentUserContext user,
    IReportAccess access,
    IRepository<CrashReport, Guid> reports,
    IReadRepository<CrashReport, Guid> readReports,
    IReadRepository<Province, int> provinces,
    IReadRepository<SystemSetting, string> settings,
    IReadRepository<AuthorityOffice, Guid> offices,
    IMarsIdGenerator marsIds,
    IFileStorageService storage,
    ICr1PdfRenderer pdfRenderer,
    IAuditTrail audit,
    IReportEventPublisher events,
    IUnitOfWork uow) : ICrashReportService
{
    private const int MaxPageSize = 100;

    /// <summary>One page from the database (not the whole list), with per-status counts for the tiles and tabs.</summary>
    public async Task<CrashReportPageResponse> ListAsync(CrashReportListQuery q, CancellationToken ct)
    {
        var size = Math.Clamp(q.PageSize, 1, MaxPageSize);
        var filtered = new CrashReportsByJurisdictionSpec(user, q.Status, q.Search, mineOnly: q.Mine);
        var total = await readReports.CountAsync(filtered, ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
        var page = Math.Clamp(q.Page, 1, pages);   // a page past the end (e.g. after a filter) shows the last one

        var rows = await readReports.ListAsync(
            new CrashReportsByJurisdictionSpec(user, q.Status, q.Search, page, size, mineOnly: q.Mine, sort: q.Sort, descending: q.Desc), ct);
        var offset = (page - 1) * size;
        var items = rows.Select((r, i) => CrashReportResponseMapper.ToListItem(r, offset + i + 1)).ToList();

        Task<int> Count(CrashReportStatus? status = null, DateTimeOffset? expiringBefore = null) =>
            readReports.CountAsync(new CrashReportsByJurisdictionSpec(user, status, draftExpiringBefore: expiringBefore, mineOnly: q.Mine), ct);

        var counts = new ReportCountsResponse(
            All: await Count(),
            New: await Count(CrashReportStatus.New),
            Incomplete: await Count(CrashReportStatus.Incomplete),
            Submitted: await Count(CrashReportStatus.Submitted),
            Expired: await Count(CrashReportStatus.Expired),
            Cancelled: await Count(CrashReportStatus.Cancelled),
            ExpiringWithin24h: await Count(expiringBefore: DateTimeOffset.UtcNow.AddHours(24)),
            Returned: await Count(CrashReportStatus.Returned),
            Verified: await Count(CrashReportStatus.Verified));

        return new CrashReportPageResponse(items, page, size, total, counts);
    }

    public const int MaxExportRows = 5000;

    public async Task<ServiceResult<CsvFile>> ExportCsvAsync(CrashReportListQuery q, CancellationToken ct)
    {
        if (!Roles.Admins.Any(user.IsInRole)) return ServiceResult<CsvFile>.Forbidden("Only admins can export reports.");

        var rows = await readReports.ListAsync(
            new CrashReportsByJurisdictionSpec(user, q.Status, q.Search, 1, MaxExportRows, mineOnly: q.Mine, sort: q.Sort, descending: q.Desc), ct);
        var officeNames = (await offices.ListAsync(new AllActiveOfficesSpec(), ct)).ToDictionary(o => o.Id, o => (o.Name, District: o.District?.Name));

        // No personal data (ID numbers, names): the export is for counting and follow-up, not for sharing records.
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("MARS ID,Paper barcode,Status,Created (UTC),Last updated (UTC),Submitted (UTC),Station,District,Sections saved,Review round,Draft expires (UTC)");
        foreach (var r in rows)
        {
            var station = r.OccurredAtStationId is Guid s && officeNames.TryGetValue(s, out var o) ? o : default;
            csv.AppendJoin(',', [
                Cell(r.MarsId), Cell(r.PaperBookBarcode), Cell(r.Status.ToString()),
                Cell(r.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm")), Cell(r.UpdatedAtUtc?.ToString("yyyy-MM-dd HH:mm")),
                Cell(r.SubmittedAtUtc?.ToString("yyyy-MM-dd HH:mm")), Cell(station.Name), Cell(station.District),
                Cell(r.SectionProgress.Count(p => p.IsSaved).ToString()), Cell(r.ReviewRound.ToString()),
                Cell(r.ExpiresAtUtc?.ToString("yyyy-MM-dd HH:mm")),
            ]);
            csv.AppendLine();
        }
        // UTF-8 with BOM so Excel shows names with accents correctly.
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return ServiceResult<CsvFile>.Ok(new CsvFile(bytes, $"mars-reports-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv", rows.Count));
    }

    /// <summary>Quoted CSV cell; a leading = + - @ is neutralised so a spreadsheet never runs it as a formula.</summary>
    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    public async Task<ServiceResult<CrashReportCreatedResponse>> CreateAsync(CreateCrashReportRequest req, string? ipAddress, CancellationToken ct)
    {
        if (user.UserId is not Guid userId) return ServiceResult<CrashReportCreatedResponse>.Unauthorized();

        var clientId = req.ClientReportId is Guid c && c != Guid.Empty ? c : (Guid?)null;

        // Idempotent create: the same client id again returns the report that already exists.
        if (clientId is Guid existingId)
        {
            var existing = await reports.FirstOrDefaultAsync(new CrashReportDetailSpec(existingId), ct);
            if (existing is not null)
            {
                return existing.CreatedByUserId == userId
                    ? ServiceResult<CrashReportCreatedResponse>.Ok(CrashReportResponseMapper.ToCreated(existing))
                    : ServiceResult<CrashReportCreatedResponse>.Conflict("This report id is already in use.");
            }
        }

        var province = await provinces.GetByIdAsync(req.ProvinceId, ct);
        if (province is null) return ServiceResult<CrashReportCreatedResponse>.Invalid("Invalid provinceId.");

        var expirySetting = await settings.GetByIdAsync("DraftExpiryDays", ct);
        var expiryDays = int.TryParse(expirySetting?.Value, out var d) ? d : 3;

        var marsId = await marsIds.NextMarsIdAsync(province.Code, ct);
        var report = new CrashReport(clientId ?? Guid.NewGuid(), marsId, user.IdNumber ?? string.Empty, userId, req.ProvinceId, expiryDays);
        report.AssignJurisdiction(req.ProvinceId, req.DistrictId, req.OccurredAtStationId, req.ReportedAtOfficeId);
        report.SetPaperBookBarcode(req.PaperBookBarcode);

        await reports.AddAsync(report, ct);
        await audit.RecordAsync(report.Id, userId, "Created", new { marsId, fromDevice = clientId.HasValue }, ipAddress, ct);

        // CR1 Rule 6: the station was suggested from GPS; record when the officer chose a different one.
        if (req.SuggestedStationId is Guid suggested && req.OccurredAtStationId is Guid chosen && suggested != chosen)
            await audit.RecordAsync(report.Id, userId, "StationOverridden", new { suggested, chosen }, ipAddress, ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "Created", ct);

        return ServiceResult<CrashReportCreatedResponse>.Created(CrashReportResponseMapper.ToCreated(report));
    }

    public async Task<ServiceResult<CrashReportDetailResponse>> GetAsync(Guid id, CancellationToken ct)
    {
        var loaded = await access.LoadAsync(id, track: false, requireEditable: false, ct);
        return loaded.IsSuccess
            ? ServiceResult<CrashReportDetailResponse>.Ok(CrashReportResponseMapper.ToDetail(loaded.Value!))
            : loaded.As<CrashReportDetailResponse>();
    }

    public async Task<ServiceResult<CrashReportCancelledResponse>> CancelAsync(Guid id, CancelCrashReportRequest req, string? ipAddress, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Reason))
            return ServiceResult<CrashReportCancelledResponse>.Invalid("Cancellation reason is required (CR1 Rule 31).");

        var loaded = await access.LoadAsync(id, track: true, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<CrashReportCancelledResponse>();

        var report = loaded.Value!;
        var reason = req.Reason.Trim();
        report.Cancel(reason, user.UserId!.Value);
        reports.Update(report);
        await audit.RecordAsync(report.Id, user.UserId, "Rule31Cancelled", new { reason }, ipAddress, ct);
        await uow.SaveChangesAsync(ct);
        await events.PublishAsync(report, "Cancelled", ct);

        return ServiceResult<CrashReportCancelledResponse>.Ok(
            new CrashReportCancelledResponse(report.Id, report.MarsId, report.Status.ToString(), report.CancelledReason));
    }

    public async Task<ServiceResult<PdfFile>> RenderPdfAsync(Guid id, bool certified, CancellationToken ct)
    {
        var loaded = await access.LoadAsync(id, track: false, requireEditable: false, ct);
        if (!loaded.IsSuccess) return loaded.As<PdfFile>();
        var report = loaded.Value!;

        var province = await provinces.GetByIdAsync(report.ProvinceId, ct);
        var station = report.OccurredAtStationId is Guid stationId ? await offices.GetByIdAsync(stationId, ct) : null;

        // Newest of each wins (an edited sketch or re-signed block replaces the earlier one).
        var sketch = await LatestAttachmentBytesAsync(report, AttachmentCategory.AccidentSketch, ct);
        var inspected = await LatestAttachmentBytesAsync(report, AttachmentCategory.InspectedBySignature, ct);
        var completed = await LatestAttachmentBytesAsync(report, AttachmentCategory.CompletedBySignature, ct);

        var pdf = await pdfRenderer.RenderCr1PdfAsync(report, province?.Code ?? "ZA", station?.Name, sketch, certified,
            inspectedSignature: inspected, completedSignature: completed, ct: ct);
        await audit.RecordAsync(report.Id, user.UserId, certified ? "CertifiedCopyIssued" : "PdfExported", ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<PdfFile>.Ok(new PdfFile(pdf, $"{report.MarsId}-CR1.pdf"));
    }

    private async Task<byte[]?> LatestAttachmentBytesAsync(CrashReport report, AttachmentCategory category, CancellationToken ct)
    {
        var att = report.Attachments.Where(a => a.Category == category).OrderByDescending(a => a.CreatedAtUtc).FirstOrDefault();
        if (att is null) return null;
        await using var stream = await storage.OpenReadAsync(att.StorageBlobKey, ct);
        if (stream is null) return null;
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        return ms.ToArray();
    }
}
