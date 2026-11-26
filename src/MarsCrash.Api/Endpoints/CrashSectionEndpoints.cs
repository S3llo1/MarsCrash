using MarsCrash.Api.Common;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.CrashReports;

namespace MarsCrash.Api.Endpoints;

/// <summary>Routing only: the CR1 rules live in <see cref="ICrashSectionService"/>.</summary>
public static class CrashSectionEndpoints
{
    public static void MapCrashSectionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports/{id:guid}")
            .WithTags("CR1 Modular Sections A-G & Submit")
            .RequireAuthorization();

        group.MapPut("/section-a", async (Guid id, SaveSectionALocationRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SaveLocationAsync(id, req, ct)).ToHttpResult()).Validate<SaveSectionALocationRequest>().Produces<SectionSavedResponse>();

        group.MapPut("/section-b", async (Guid id, SaveSectionBVehiclesRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SaveVehiclesAsync(id, req, ct)).ToHttpResult()).Validate<SaveSectionBVehiclesRequest>().Produces<SectionSavedResponse>();

        group.MapPut("/section-c", async (Guid id, SaveSectionCPersonsRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SavePersonsAsync(id, req, pedestrians: false, ct)).ToHttpResult()).Validate<SaveSectionCPersonsRequest>().Produces<SectionSavedResponse>();

        group.MapPut("/section-d", async (Guid id, SaveSectionDEnvironmentRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SaveEnvironmentAsync(id, req, ct)).ToHttpResult()).Validate<SaveSectionDEnvironmentRequest>().Produces<SectionSavedResponse>();

        group.MapPut("/section-e", async (Guid id, SaveSectionCPersonsRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SavePersonsAsync(id, req, pedestrians: true, ct)).ToHttpResult()).Validate<SaveSectionCPersonsRequest>().Produces<SectionSavedResponse>();

        group.MapPut("/section-f", async (Guid id, SaveSectionFFactorsWitnessesRequest req, ICrashSectionService sections, CancellationToken ct) =>
            (await sections.SaveFactorsAsync(id, req, ct)).ToHttpResult()).Validate<SaveSectionFFactorsWitnessesRequest>().Produces<SectionSavedResponse>();

        // Section G: law-enforcement officials only
        group.MapPut("/section-g", async (Guid id, SaveSectionGOfficialRequest req, ICrashSectionService sections, CancellationToken ct) =>
                (await sections.SaveOfficialAsync(id, req, ct)).ToHttpResult())
            .Validate<SaveSectionGOfficialRequest>()
            .RequireAuthorization(p => p.RequireRole(Roles.Officials))
            .Produces<SectionSavedResponse>();

        // Submit: CR1 Rules 10, 11, 28 (cross-station) & 30 (CHoCOR)
        group.MapPost("/submit", async (Guid id, ICrashSectionService sections, CancellationToken ct) =>
                (await sections.SubmitAsync(id, ct)).ToHttpResult())
            .Produces<CrashReportSubmittedResponse>()
            .ProducesValidationProblem();
    }
}
