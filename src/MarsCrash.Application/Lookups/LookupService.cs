using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Organization;
using Microsoft.Extensions.Caching.Memory;

namespace MarsCrash.Application.Lookups;

public interface ILookupService
{
    Task<ServiceResult<LookupsResponse>> GetLookupsAsync(CancellationToken ct);
    Task<ServiceResult<IReadOnlyList<DistrictResponse>>> DistrictsAsync(int provinceId, CancellationToken ct);
    Task<ServiceResult<IReadOnlyList<OfficeResponse>>> OfficesAsync(Guid districtId, CancellationToken ct);
    Task<ServiceResult<IReadOnlyList<NearestOfficeResponse>>> NearestOfficesAsync(double lat, double lng, CancellationToken ct);

    /// <summary>CR1 Rule 6: the SAPS station whose precinct the crash is in (nearest when boundaries are not loaded), the metro / traffic office for that municipality, and nearby offices.</summary>
    Task<ServiceResult<JurisdictionMatchResponse>> MatchAsync(double lat, double lng, CancellationToken ct);

    /// <summary>All active offices, compact, for the phone to cache and match offline.</summary>
    Task<ServiceResult<OfficeDirectoryResponse>> DirectoryAsync(CancellationToken ct);
}

/// <summary>CR1 code lists and the national jurisdiction tree (provinces, districts, SAPS / MMT offices).</summary>
public sealed class LookupService(
    IReadRepository<LookupCode, int> lookups,
    IReadRepository<Province, int> provinces,
    IReadRepository<District, Guid> districts,
    IReadRepository<AuthorityOffice, Guid> offices,
    IPrecinctLocator precincts,
    IMemoryCache cache) : ILookupService
{
    private const string LookupsCacheKey = "cr1-lookups-v1";
    private const string OfficesCacheKey = "authority-offices-v1";
    private const int NearestCount = 5;

    public async Task<ServiceResult<LookupsResponse>> GetLookupsAsync(CancellationToken ct)
    {
        var payload = await cache.GetOrCreateAsync(LookupsCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            var codes = await lookups.ListAsync(new ActiveLookupsSpec(), ct);
            var provinceList = await provinces.ListAsync(new AllProvincesSpec(), ct);

            return new LookupsResponse(
                [.. provinceList.Select(p => new ProvinceResponse(p.Id, p.Code, p.Name))],
                codes.GroupBy(c => c.Category).ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<LookupCodeResponse>)[.. g.Select(x => new LookupCodeResponse(x.Code, x.Label))]));
        });

        return ServiceResult<LookupsResponse>.Ok(payload!);
    }

    public async Task<ServiceResult<IReadOnlyList<DistrictResponse>>> DistrictsAsync(int provinceId, CancellationToken ct)
    {
        if (provinceId is < 1 or > 9) return ServiceResult<IReadOnlyList<DistrictResponse>>.NotFound("Province must be 1–9 as printed on the CR1.");
        var list = await districts.ListAsync(new DistrictsByProvinceSpec(provinceId), ct);
        return ServiceResult<IReadOnlyList<DistrictResponse>>.Ok([.. list.Select(d => new DistrictResponse(d.Id, d.Code, d.Name))]);
    }

    public async Task<ServiceResult<IReadOnlyList<OfficeResponse>>> OfficesAsync(Guid districtId, CancellationToken ct)
    {
        var list = await offices.ListAsync(new OfficesByDistrictSpec(districtId), ct);
        return ServiceResult<IReadOnlyList<OfficeResponse>>.Ok(
            [.. list.Select(o => new OfficeResponse(o.Id, o.StationCode, o.Name, o.OfficeType.ToString(), o.Latitude, o.Longitude))]);
    }

    /// <summary>GPS smart-match: the five closest SAPS / MMT stations nationwide.</summary>
    public async Task<ServiceResult<IReadOnlyList<NearestOfficeResponse>>> NearestOfficesAsync(double lat, double lng, CancellationToken ct)
    {
        var list = await offices.ListAsync(new AllActiveOfficesSpec(), ct);
        return ServiceResult<IReadOnlyList<NearestOfficeResponse>>.Ok(
        [
            .. list
                .Where(o => o.Latitude.HasValue && o.Longitude.HasValue)
                .Select(o => new NearestOfficeResponse(
                    o.Id, o.StationCode, o.Name, o.OfficeType.ToString(), o.DistrictId, o.District?.ProvinceId,
                    Math.Round(HaversineKm(lat, lng, o.Latitude!.Value, o.Longitude!.Value), 2)))
                .OrderBy(x => x.DistanceKm)
                .Take(NearestCount),
        ]);
    }

    /// <summary>South Africa (with Lesotho / Eswatini inside it), so a phone's default or spoofed position abroad gets no suggestion.</summary>
    public static bool InSouthAfrica(double lat, double lng) => lat is >= -35.2 and <= -22.0 && lng is >= 16.3 and <= 33.0;

    /// <summary>Beyond this the "nearest station" is unlikely to be responsible; clients ask the officer to choose.</summary>
    public const double MaxSuggestKm = 60;

    public async Task<ServiceResult<JurisdictionMatchResponse>> MatchAsync(double lat, double lng, CancellationToken ct)
    {
        if (!InSouthAfrica(lat, lng))
            return ServiceResult<JurisdictionMatchResponse>.Ok(new(null, "OutsideSouthAfrica", null, []));

        var all = await ActiveOfficesAsync(ct);
        var located = all.Where(o => o.Latitude.HasValue && o.Longitude.HasValue)
            .Select(o => (Office: o, Km: HaversineKm(lat, lng, o.Latitude!.Value, o.Longitude!.Value)))
            .OrderBy(x => x.Km)
            .ToList();

        // 1. Inside a precinct boundary (when the boundary file is loaded), matched to an office by code or name.
        AuthorityOffice? station = null;
        var method = "None";
        if (precincts.PrecinctAt(lat, lng) is { } key)
        {
            var wanted = NameKey(key);
            station = all.FirstOrDefault(o => o.OfficeType == Domain.Enums.OfficeType.Saps &&
                (string.Equals(o.StationCode, key, StringComparison.OrdinalIgnoreCase) || NameKey(o.Name) == wanted));
            if (station is not null) method = "Precinct";
        }

        // 2. Otherwise the closest SAPS station.
        if (station is null && located.FirstOrDefault(x => x.Office.OfficeType == Domain.Enums.OfficeType.Saps) is { Office: not null } nearest)
        {
            station = nearest.Office;
            // Too far to be a sensible guess (e.g. no station mapped in this area yet): show it, but let the officer choose.
            method = nearest.Km <= MaxSuggestKm ? "Nearest" : "TooFar";
        }

        // Metro police / traffic for the same municipality, closest first.
        var metro = station is null ? default : located.FirstOrDefault(x =>
            x.Office.OfficeType == Domain.Enums.OfficeType.Mmt && x.Office.DistrictId == station.DistrictId);

        OfficeMatchResponse? Match(AuthorityOffice? o) => o is null ? null : new(
            o.Id, o.StationCode, o.Name, o.OfficeType.ToString(), o.DistrictId, o.District?.Name, o.District?.ProvinceId,
            located.Where(x => x.Office.Id == o.Id).Select(x => (double?)Math.Round(x.Km, 2)).FirstOrDefault());

        var nearby = located.Take(NearestCount).Select(x => new NearestOfficeResponse(
            x.Office.Id, x.Office.StationCode, x.Office.Name, x.Office.OfficeType.ToString(), x.Office.DistrictId,
            x.Office.District?.ProvinceId, Math.Round(x.Km, 2))).ToList();

        return ServiceResult<JurisdictionMatchResponse>.Ok(new(Match(station), method, Match(metro.Office), nearby));
    }

    public async Task<ServiceResult<OfficeDirectoryResponse>> DirectoryAsync(CancellationToken ct)
    {
        var all = await ActiveOfficesAsync(ct);
        var items = all
            .OrderBy(o => o.District?.ProvinceId).ThenBy(o => o.Name)
            .Select(o => new OfficeDirectoryItem(o.Id, o.StationCode, o.Name, o.OfficeType.ToString(), o.DistrictId,
                o.District?.ProvinceId ?? 0, o.Latitude, o.Longitude, o.District?.Name))
            .ToList();

        // Version = content hash, so the phone only downloads the list again when something changed.
        var fingerprint = string.Join('|', items.Select(i => $"{i.Id}:{i.Name}:{i.Lat}:{i.Lng}:{i.DistrictId}:{i.DistrictName}"));
        var version = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fingerprint)))[..16];
        return ServiceResult<OfficeDirectoryResponse>.Ok(new(version, items));
    }

    /// <summary>Active offices with their district, cached briefly (the list changes only through admin edits or a data refresh).</summary>
    private async Task<IReadOnlyList<AuthorityOffice>> ActiveOfficesAsync(CancellationToken ct) =>
        (await cache.GetOrCreateAsync(OfficesCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return await offices.ListAsync(new AllActiveOfficesSpec(), ct);
        }))!;

    /// <summary>Clears the cached office list after an admin edit.</summary>
    public static void InvalidateOffices(IMemoryCache cache) => cache.Remove(OfficesCacheKey);

    /// <summary>"Sandton SAPS", "SANDTON POLICE STATION" and "Sandton" all become "sandton".</summary>
    private static string NameKey(string name) =>
        System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(), @"\b(saps|police station|police|station)\b|[^a-z0-9]", "");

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
