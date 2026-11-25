using MarsCrash.Api.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Lookups;

namespace MarsCrash.Api.Endpoints;

/// <summary>Routing only: CR1 code lists and jurisdictions come from <see cref="ILookupService"/>.</summary>
public static class LookupEndpoints
{
    public static void MapLookupEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/lookups").WithTags("CR1 Lookups")
            .MapGet("/", async (ILookupService lookups, CancellationToken ct) =>
                (await lookups.GetLookupsAsync(ct)).ToHttpResult())
            .Produces<LookupsResponse>();

        var juris = app.MapGroup("/api/jurisdictions").WithTags("National Jurisdictions");

        juris.MapGet("/provinces/{provinceId:int}/districts", async (int provinceId, ILookupService lookups, CancellationToken ct) =>
                (await lookups.DistrictsAsync(provinceId, ct)).ToHttpResult())
            .Produces<IReadOnlyList<DistrictResponse>>();

        juris.MapGet("/districts/{districtId:guid}/offices", async (Guid districtId, ILookupService lookups, CancellationToken ct) =>
                (await lookups.OfficesAsync(districtId, ct)).ToHttpResult())
            .Produces<IReadOnlyList<OfficeResponse>>();

        // GPS smart-match: the five closest SAPS / MMT stations nationwide
        juris.MapGet("/nearest-offices", async (double lat, double lng, ILookupService lookups, CancellationToken ct) =>
                lat is < -90 or > 90 || lng is < -180 or > 180
                    ? Results.ValidationProblem(new Dictionary<string, string[]> { ["lat/lng"] = ["Latitude must be −90…90 and longitude −180…180."] })
                    : (await lookups.NearestOfficesAsync(lat, lng, ct)).ToHttpResult())
            .Produces<IReadOnlyList<NearestOfficeResponse>>()
            .ProducesValidationProblem();

        // CR1 Rule 6: the station whose precinct the crash is in (nearest without boundaries) + metro / traffic office
        juris.MapGet("/at", async (double lat, double lng, ILookupService lookups, CancellationToken ct) =>
                lat is < -90 or > 90 || lng is < -180 or > 180
                    ? Results.ValidationProblem(new Dictionary<string, string[]> { ["lat/lng"] = ["Latitude must be −90…90 and longitude −180…180."] })
                    : (await lookups.MatchAsync(lat, lng, ct)).ToHttpResult())
            .Produces<JurisdictionMatchResponse>()
            .ProducesValidationProblem();

        // Every active office, compact, for offline matching on the phone (?version= returns 304 when unchanged)
        juris.MapGet("/offices", async (string? version, ILookupService lookups, CancellationToken ct) =>
            {
                var result = await lookups.DirectoryAsync(ct);
                return result.IsSuccess && version is not null && version == result.Value!.Version
                    ? Results.StatusCode(StatusCodes.Status304NotModified)
                    : result.ToHttpResult();
            })
            .Produces<OfficeDirectoryResponse>()
            .Produces(StatusCodes.Status304NotModified);
    }
}
