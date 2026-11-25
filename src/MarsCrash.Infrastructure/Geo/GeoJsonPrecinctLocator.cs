using System.Text.Json;
using MarsCrash.Application.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarsCrash.Infrastructure.Geo;

/// <summary>
/// Finds the SAPS precinct a point lies in, from an optional boundary file
/// <c>App_Data/reference/saps-precincts.geojson</c> (WGS84 polygons / multipolygons, one feature per precinct).
/// The station is identified by the first property present of: station_code, StationCode, code, station, COMPNT_NM, name, NAME.
/// Without the file <see cref="IsAvailable"/> is false and callers fall back to the nearest station.
/// </summary>
public sealed class GeoJsonPrecinctLocator : IPrecinctLocator
{
    private static readonly string[] KeyProperties = ["station_code", "StationCode", "code", "station", "COMPNT_NM", "name", "NAME"];
    private readonly List<Precinct> _precincts = [];

    public GeoJsonPrecinctLocator(IHostEnvironment env, ILogger<GeoJsonPrecinctLocator> log)
    {
        var path = Path.Combine(env.ContentRootPath, "App_Data", "reference", "saps-precincts.geojson");
        if (!File.Exists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
            foreach (var feature in doc.RootElement.GetProperty("features").EnumerateArray())
            {
                var key = Key(feature);
                if (key is null || !feature.TryGetProperty("geometry", out var geometry) || geometry.ValueKind != JsonValueKind.Object) continue;
                var polygons = Polygons(geometry).ToList();
                if (polygons.Count > 0) _precincts.Add(new Precinct(key, polygons, Bounds(polygons)));
            }
            log.LogInformation("Loaded {Count} SAPS precinct boundaries from {Path}", _precincts.Count, path);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Could not read precinct boundaries from {Path}; using nearest-station matching", path);
            _precincts.Clear();
        }
    }

    public bool IsAvailable => _precincts.Count > 0;

    public string? PrecinctAt(double lat, double lng)
    {
        foreach (var p in _precincts)
        {
            var (minX, minY, maxX, maxY) = p.Bounds;
            if (lng < minX || lng > maxX || lat < minY || lat > maxY) continue;
            if (p.Polygons.Any(poly => Contains(poly, lng, lat))) return p.Key;
        }
        return null;
    }

    private static string? Key(JsonElement feature)
    {
        if (!feature.TryGetProperty("properties", out var props) || props.ValueKind != JsonValueKind.Object) return null;
        foreach (var k in KeyProperties)
            if (props.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                return v.GetString()!.Trim();
        return null;
    }

    // A polygon = outer ring + holes; each ring is a list of (x = lng, y = lat).
    private static IEnumerable<List<double[][]>> Polygons(JsonElement geometry)
    {
        var type = geometry.GetProperty("type").GetString();
        var coords = geometry.GetProperty("coordinates");
        if (type == "Polygon") yield return Rings(coords);
        else if (type == "MultiPolygon")
            foreach (var poly in coords.EnumerateArray()) yield return Rings(poly);
    }

    private static List<double[][]> Rings(JsonElement polygon) =>
        [.. polygon.EnumerateArray().Select(ring => ring.EnumerateArray().Select(pt => new[] { pt[0].GetDouble(), pt[1].GetDouble() }).ToArray())];

    private static (double, double, double, double) Bounds(List<List<double[][]>> polygons)
    {
        var pts = polygons.SelectMany(p => p[0]);
        return (pts.Min(p => p[0]), pts.Min(p => p[1]), pts.Max(p => p[0]), pts.Max(p => p[1]));
    }

    /// <summary>Inside the outer ring and outside every hole (even-odd ray casting).</summary>
    private static bool Contains(List<double[][]> polygon, double x, double y) =>
        InRing(polygon[0], x, y) && !polygon.Skip(1).Any(hole => InRing(hole, x, y));

    private static bool InRing(double[][] ring, double x, double y)
    {
        var inside = false;
        for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
        {
            double xi = ring[i][0], yi = ring[i][1], xj = ring[j][0], yj = ring[j][1];
            if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
        }
        return inside;
    }

    private sealed record Precinct(string Key, List<List<double[][]>> Polygons, (double MinX, double MinY, double MaxX, double MaxY) Bounds);
}
