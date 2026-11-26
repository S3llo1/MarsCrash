using MarsCrash.Api.Common;
using MarsCrash.Application.Admin;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;

namespace MarsCrash.Api.Endpoints;

/// <summary>Routing only: report governance goes to <see cref="IAdminService"/>, users to <see cref="IUserAdminService"/>.</summary>
public static class AdminGovernanceEndpoints
{
    public static void MapAdminGovernanceEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin")
            .WithTags("Admin & Law Enforcement Governance")
            .RequireAuthorization(p => p.RequireRole(Roles.Officials));

        // 0. Report review (admins of the area): queue, officer filter, verify, return for rework
        var review = admin.MapGroup("/review").RequireAuthorization(p => p.RequireRole(Roles.Admins));

        review.MapGet("/reports", async ([AsParameters] ReviewQueueQuery query, IReviewService svc, CancellationToken ct) =>
                Results.Ok(await svc.QueueAsync(query, ct)))
            .Produces<ReviewQueueResponse>();

        review.MapGet("/submitters", async (MarsCrash.Domain.Enums.CrashReportStatus? status, IReviewService svc, CancellationToken ct) =>
                Results.Ok(await svc.SubmittersAsync(status ?? MarsCrash.Domain.Enums.CrashReportStatus.Submitted, ct)))
            .Produces<IReadOnlyList<ReviewSubmitterResponse>>();

        review.MapPost("/reports/{id:guid}/verify", async (Guid id, IReviewService svc, CancellationToken ct) =>
                (await svc.VerifyAsync(id, ct)).ToHttpResult())
            .Produces<ReviewDecisionResponse>();

        review.MapPost("/reports/{id:guid}/return", async (Guid id, ReturnForReworkRequest req, IReviewService svc, CancellationToken ct) =>
                (await svc.ReturnAsync(id, req, ct)).ToHttpResult())
            .Validate<ReturnForReworkRequest>()
            .Produces<ReviewDecisionResponse>();

        // 1. Moderate pending uploads
        admin.MapGet("/attachments/pending", async (IAdminService svc, CancellationToken ct) =>
                Results.Ok(await svc.PendingAttachmentsAsync(ct)))
            .Produces<IReadOnlyList<PendingAttachmentResponse>>();

        admin.MapPost("/attachments/{attachmentId:guid}/review", async (Guid attachmentId, ReviewAttachmentRequest req, IAdminService svc, CancellationToken ct) =>
                (await svc.ReviewAttachmentAsync(attachmentId, req, ct)).ToHttpResult())
            .Produces<AttachmentReviewedResponse>();

        // 2. Extend or reopen an expired draft (3-day rule override)
        admin.MapPost("/crash-reports/{id:guid}/extend-draft", async (Guid id, ExtendDraftRequest req, IAdminService svc, CancellationToken ct) =>
                (await svc.ExtendDraftAsync(id, req, ct)).ToHttpResult())
            .Produces<DraftExtendedResponse>();

        // 3. Rule 29: regulated 30-day fatal injury update
        admin.MapPost("/crash-reports/{id:guid}/persons/{personId:guid}/mark-fatal", async (Guid id, Guid personId, Rule29FatalUpdateRequest req, IAdminService svc, CancellationToken ct) =>
                (await svc.MarkFatalAsync(id, personId, req, ct)).ToHttpResult())
            .Produces<FatalUpdateResponse>();

        // 4. Rule 28: cross-station transfers
        admin.MapGet("/transfers", async (IAdminService svc, CancellationToken ct) =>
                Results.Ok(await svc.PendingTransfersAsync(ct)));

        admin.MapPost("/transfers/{transferId:guid}/accept", async (Guid transferId, IAdminService svc, CancellationToken ct) =>
                (await svc.AcceptTransferAsync(transferId, ct)).ToHttpResult())
            .Produces<TransferAcceptedResponse>();

        // 5. Audit logs & analytics
        admin.MapGet("/crash-reports/{id:guid}/audit-logs", async (Guid id, IAdminService svc, CancellationToken ct) =>
                (await svc.AuditLogsAsync(id, ct)).ToHttpResult());

        admin.MapGet("/analytics/summary", async (IAdminService svc, CancellationToken ct) =>
                Results.Ok(await svc.AnalyticsAsync(ct)))
            .Produces<AnalyticsSummaryResponse>();

        // 6. Users: role & jurisdiction (DistrictAdmin / NationalAdmin)
        var users = admin.MapGroup("/users").RequireAuthorization(p => p.RequireRole(Roles.Admins));

        users.MapGet("/", async ([AsParameters] AdminUserQuery query, IUserAdminService svc, CancellationToken ct) =>
                Results.Ok(await svc.ListAsync(query, ct)))
            .Produces<PagedResponse<AdminUserResponse>>();

        users.MapPost("/{userId:guid}/assign-office", async (Guid userId, AssignUserOfficeRequest req, IUserAdminService svc, CancellationToken ct) =>
                (await svc.AssignOfficeAsync(userId, req, ct)).ToHttpResult())
            .Validate<AssignUserOfficeRequest>()
            .Produces<OfficeAssignedResponse>();

        // 7. SAPS stations and metro police / traffic offices (DistrictAdmin: own province; NationalAdmin: all)
        var offices = admin.MapGroup("/offices").RequireAuthorization(p => p.RequireRole(Roles.Admins));

        offices.MapGet("/", async ([AsParameters] AdminOfficeQuery query, IOfficeAdminService svc, CancellationToken ct) =>
                Results.Ok(await svc.ListAsync(query, ct)))
            .Produces<PagedResponse<AdminOfficeResponse>>();

        offices.MapPost("/", async (SaveOfficeRequest req, IOfficeAdminService svc, CancellationToken ct) =>
                (await svc.CreateAsync(req, ct)).ToHttpResult(o => $"/api/admin/offices/{o.Id}"))
            .Validate<SaveOfficeRequest>()
            .Produces<AdminOfficeResponse>(StatusCodes.Status201Created);

        offices.MapPut("/{id:guid}", async (Guid id, SaveOfficeRequest req, IOfficeAdminService svc, CancellationToken ct) =>
                (await svc.UpdateAsync(id, req, ct)).ToHttpResult())
            .Validate<SaveOfficeRequest>()
            .Produces<AdminOfficeResponse>();

        offices.MapPost("/{id:guid}/active", async (Guid id, SetOfficeActiveRequest req, IOfficeAdminService svc, CancellationToken ct) =>
                (await svc.SetActiveAsync(id, req.IsActive, ct)).ToHttpResult())
            .Produces<AdminOfficeResponse>();
    }
}
