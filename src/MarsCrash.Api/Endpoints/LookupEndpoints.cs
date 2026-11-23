using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Organization;
using Microsoft.Extensions.Caching.Memory;

namespace MarsCrash.Api.Endpoints;

public static class LookupEndpoints
{
    public static void MapLookupEndpoints(this IEndpointRouteBuilder app)
    {
        var lookups = app.MapGroup("/api/lookups").WithTags("CR1 Lookups");

        lookups.MapGet("/", async (
            IReadRepository<LookupCode, int> lookupRepo,
            IReadRepository<Province, int> provinceRepo,
            IMemoryCache cache,
            CancellationToken ct) =>
        {
            var payload = await cache.GetOrCreateAsync("cr1-lookups-v1", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                var codes = await lookupRepo.ListAsync(new ActiveLookupsSpec(), ct);
                var provinces = await provinceRepo.ListAsync(new AllProvincesSpec(), ct);

                return new
                {
                    provinces = provinces.Select(p => new { p.Id, p.Code, p.Name }),
                    categories = codes
                        .GroupBy(c => c.Category)
                        .ToDictionary(g => g.Key, g => g.Select(x => new { x.Code, x.Label }))
                };
            });

            return Results.Ok(payload);
        });

        var juris = app.MapGroup("/api/jurisdictions").WithTags("National Jurisdictions");

        juris.MapGet("/provinces/{provinceId:int}/districts", async (
            int provinceId,
            IReadRepository<District, Guid> repo,
            CancellationToken ct) =>
        {
            var list = await repo.ListAsync(new DistrictsByProvinceSpec(provinceId), ct);
            return Results.Ok(list.Select(d => new { d.Id, d.Code, d.Name }));
        });

        juris.MapGet("/districts/{districtId:guid}/offices", async (
            Guid districtId,
            IReadRepository<AuthorityOffice, Guid> repo,
            CancellationToken ct) =>
        {
            var list = await repo.ListAsync(new OfficesByDistrictSpec(districtId), ct);
            return Results.Ok(list.Select(o => new { o.Id, o.StationCode, o.Name, officeType = o.OfficeType.ToString(), o.Latitude, o.Longitude }));
        });

        // GPS Smart-Match: Returns 5 closest SAPS/MMT stations nationwide
        juris.MapGet("/nearest-offices", async (
            double lat,
            double lng,
            IReadRepository<AuthorityOffice, Guid> repo,
            CancellationToken ct) =>
        {
            var offices = await repo.ListAsync(new AllActiveOfficesSpec(), ct);
            var nearest = offices
                .Where(o => o.Latitude.HasValue && o.Longitude.HasValue)
                .Select(o => new
                {
                    o.Id,
                    o.StationCode,
                    o.Name,
                    officeType = o.OfficeType.ToString(),
                    o.DistrictId,
                    provinceId = o.District?.ProvinceId,
                    distanceKm = Math.Round(HaversineKm(lat, lng, o.Latitude!.Value, o.Longitude!.Value), 2)
                })
                .OrderBy(x => x.distanceKm)
                .Take(5);

            return Results.Ok(nearest);
        });
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}