namespace MarsCrash.Application.Common;

/// <summary>Normalisation rules of the paper CR1, shared by every section.</summary>
public static class CrFormat
{
    /// <summary>Dates on the paper form are South African local time (SAST, UTC+2, no DST).</summary>
    public static readonly TimeSpan SastOffset = TimeSpan.FromHours(2);

    private static readonly HashSet<string> Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public static string? Upper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    public static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>8-point compass (the web sends N/S/E/W, the phone all eight).</summary>
    public static string? CompassDirection(string? value) =>
        Upper(value) is { } v && Compass.Contains(v) ? v : null;

    /// <summary>"Other number" type ticks: H(ome) or W(ork).</summary>
    public static string? PhoneType(string? value) => Upper(value) is "H" or "W" ? Upper(value) : null;

    /// <summary>Keep "specify" text only while the option that carries the box is ticked.</summary>
    public static string? SpecifyWhen(bool ticked, string? text) => ticked ? Upper(text) : null;

    public static DateTimeOffset SastStamp(DateOnly? date, TimeOnly? time = null) =>
        date is DateOnly d
            ? new DateTimeOffset(d.ToDateTime(time ?? TimeOnly.MinValue), SastOffset)
            : DateTimeOffset.UtcNow;
}