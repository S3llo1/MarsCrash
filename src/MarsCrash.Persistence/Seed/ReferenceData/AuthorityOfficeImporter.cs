using System.Text.Json;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Persistence.Seed.ReferenceData;

/// <summary>
/// Loads the national list of district / metro municipalities and SAPS / metro-police offices from the
/// versioned reference file <c>za-authority-offices.json</c> (embedded in this assembly) and upserts it by code.
/// Safe to run on every start: existing rows keep their ids (old reports stay linked), names and positions are
/// refreshed, and offices added by administrators are left alone.
/// </summary>
public static class AuthorityOfficeImporter
{
    private const string ResourceName = "MarsCrash.Persistence.Seed.ReferenceData.za-authority-offices.json";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public sealed record Result(int DistrictsAdded, int DistrictsUpdated, int OfficesAdded, int OfficesUpdated, int OfficesRetired, string Version);

    public static async Task<Result?> ImportAsync(MarsCrashDbContext db, CancellationToken ct = default)
    {
        await using var stream = typeof(AuthorityOfficeImporter).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null) return null;
        var file = await JsonSerializer.DeserializeAsync<ReferenceFile>(stream, Json, ct)
                   ?? throw new InvalidOperationException("Authority office reference file is empty.");

        var provinces = await db.Provinces.ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, ct);
        var districts = await db.Districts.ToDictionaryAsync(d => d.Code, StringComparer.OrdinalIgnoreCase, ct);
        var offices = await db.AuthorityOffices.Include(o => o.District).ToListAsync(ct);
        var byCode = offices.ToDictionary(o => o.StationCode, StringComparer.OrdinalIgnoreCase);

        int dAdded = 0, dUpdated = 0, oAdded = 0, oUpdated = 0;

        foreach (var d in file.Districts)
        {
            if (!provinces.TryGetValue(d.ProvinceCode, out var province)) continue;
            if (districts.TryGetValue(d.Code, out var existing))
            {
                if (existing.Name != d.Name) { existing.Rename(d.Name); dUpdated++; }
                continue;
            }
            var district = new District(Guid.NewGuid(), province.Id, d.Code, d.Name);
            db.Districts.Add(district);
            districts[d.Code] = district;
            dAdded++;
        }

        foreach (var o in file.Offices)
        {
            if (!districts.TryGetValue(o.DistrictCode, out var district)) continue;
            var type = Enum.Parse<OfficeType>(o.Type, ignoreCase: true);

            // Same code, else an earlier hand-entered office with the same name in the same province (keep its id and code).
            var existing = byCode.GetValueOrDefault(o.Code) ?? offices.FirstOrDefault(x =>
                string.Equals(x.Name, o.Name, StringComparison.OrdinalIgnoreCase) && x.District?.ProvinceId == district.ProvinceId);

            if (existing is null)
            {
                var office = new AuthorityOffice(Guid.NewGuid(), district.Id, type, o.Code, o.Name, o.Lat, o.Lng);
                db.AuthorityOffices.Add(office);
                offices.Add(office);
                byCode[o.Code] = office;
                oAdded++;
            }
            else if (existing.DistrictId != district.Id || existing.OfficeType != type || existing.Name != o.Name
                     || existing.Latitude != o.Lat || existing.Longitude != o.Lng)
            {
                existing.Update(district.Id, type, o.Name, o.Lat, o.Lng);
                oUpdated++;
            }
        }

        // Codes dropped from the list (closed, or found not to be a station) are deactivated, never deleted.
        var retired = 0;
        foreach (var code in file.RetiredCodes ?? [])
            if (byCode.TryGetValue(code, out var gone) && gone.IsActive) { gone.SetActive(false); retired++; }

        await db.SaveChangesAsync(ct);
        return new Result(dAdded, dUpdated, oAdded, oUpdated, retired, file.Version);
    }

    private sealed record ReferenceFile(string Version, string Source, string Licence, List<DistrictRow> Districts, List<OfficeRow> Offices, List<string>? RetiredCodes);
    private sealed record DistrictRow(string Code, string Name, string ProvinceCode);
    private sealed record OfficeRow(string Code, string Name, string Type, string DistrictCode, double Lat, double Lng);
}
