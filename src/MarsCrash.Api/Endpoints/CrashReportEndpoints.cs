using MarsCrash.Api.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Api.Endpoints;

/// <summary>Routing only: every endpoint hands straight to <see cref="ICrashReportService"/>.</summary>
public static class CrashReportEndpoints
{
    public static void MapCrashReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports")
            .WithTags("CR1 Crash Reports (Main Record)")
            .RequireAuthorization();

        group.MapGet("/", async (CrashReportStatus? status, ICrashReportService reports, CancellationToken ct) =>
                Results.Ok(await reports.ListAsync(status, ct)))
            .Produces<IReadOnlyList<CrashReportListItemResponse>>();

        group.MapPost("/", async (CreateCrashReportRequest req, ICrashReportService reports, HttpContext http, CancellationToken ct) =>
                (await reports.CreateAsync(req, http.ClientIp(), ct)).ToHttpResult(r => $"/api/crash-reports/{r.Id}"))
            .Produces<CrashReportCreatedResponse>(StatusCodes.Status201Created)
            .Produces<CrashReportCreatedResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}", async (Guid id, ICrashReportService reports, CancellationToken ct) =>
                (await reports.GetAsync(id, ct)).ToHttpResult())
            .Produces<CrashReportDetailResponse>();

        group.MapPost("/{id:guid}/cancel", async (Guid id, CancelCrashReportRequest req, ICrashReportService reports, HttpContext http, CancellationToken ct) =>
                (await reports.CancelAsync(id, req, http.ClientIp(), ct)).ToHttpResult())
            .Produces<CrashReportCancelledResponse>();

        // Exact 4-page CR1 PDF (+ ?certified=true for Rule 5)
        group.MapGet("/{id:guid}/pdf", async (Guid id, bool? certified, ICrashReportService reports, CancellationToken ct) =>
        {
            var result = await reports.RenderPdfAsync(id, certified == true, ct);
            return result.IsSuccess
                ? Results.File(result.Value!.Content, "application/pdf", result.Value.FileName)
                : result.ToHttpResult();
        })
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf");
    }
}
