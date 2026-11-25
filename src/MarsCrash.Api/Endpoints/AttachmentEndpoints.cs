using MarsCrash.Api.Common;
using MarsCrash.Application.Attachments;
using MarsCrash.Application.Contracts;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Api.Endpoints;

/// <summary>Routing only: rules live in <see cref="IAttachmentService"/>.</summary>
public static class AttachmentEndpoints
{
    public static void MapAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports/{id:guid}/attachments")
            .WithTags("Report & Evidence Uploads")
            .RequireAuthorization();

        // Scanned CR1 PDF, damage photo, sketch or appendix. file in the form; category/vehicleId/personId in the query.
        group.MapPost("/", async (
                Guid id, IFormFile file, AttachmentCategory category, Guid? vehicleId, Guid? personId,
                IAttachmentService attachments, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            var result = await attachments.UploadAsync(
                id, new AttachmentUpload(stream, file.FileName, file.Length), category, vehicleId, personId, ct);
            return result.ToHttpResult(a => $"/api/crash-reports/{id}/attachments/{a.Id}");
        })
            .DisableAntiforgery()
            .Produces<AttachmentUploadedResponse>(StatusCodes.Status201Created)
            .Produces<AttachmentUploadedResponse>();

        // Authenticated secure download
        group.MapGet("/{attachmentId:guid}", async (Guid id, Guid attachmentId, IAttachmentService attachments, CancellationToken ct) =>
        {
            var result = await attachments.OpenAsync(id, attachmentId, ct);
            return result.IsSuccess
                ? Results.File(result.Value!.Content, result.Value.ContentType, result.Value.FileName)
                : result.ToHttpResult();
        });
    }
}
