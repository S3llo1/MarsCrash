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
    Task<IReadOnlyList<CrashReportListItemResponse>> ListAsync(CrashReportStatus? status, CancellationToken ct);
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
    IUnitOfWork uow) : ICrashReportService
{
    public async Task<IReadOnlyList<CrashReportListItemResponse>> ListAsync(CrashReportStatus? status, CancellationToken ct)
    {
        var list = await readReports.ListAsync(new CrashReportsByJurisdictionSpec(user, status), ct);
        return list.Select((r, i) => CrashReportResponseMapper.ToListItem(r, i + 1)).ToList();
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
        await uow.SaveChangesAsync(ct);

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

        // Newest drawn sketch wins (an edited sketch replaces the first one).
        byte[]? sketch = null;
        var sketchAtt = report.Attachments
            .Where(a => a.Category == AttachmentCategory.AccidentSketch)
            .OrderByDescending(a => a.CreatedAtUtc)
            .FirstOrDefault();
        if (sketchAtt is not null)
        {
            await using var stream = await storage.OpenReadAsync(sketchAtt.StorageBlobKey, ct);
            if (stream is not null)
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms, ct);
                sketch = ms.ToArray();
            }
        }

        var pdf = await pdfRenderer.RenderCr1PdfAsync(report, province?.Code ?? "ZA", station?.Name, sketch, certified, ct);
        await audit.RecordAsync(report.Id, user.UserId, certified ? "CertifiedCopyIssued" : "PdfExported", ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<PdfFile>.Ok(new PdfFile(pdf, $"{report.MarsId}-CR1.pdf"));
    }
}