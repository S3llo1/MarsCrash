using PdfSharp.Fonts;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// Fonts for the CR1. The paper form is set in a narrow grotesque (Arial Narrow).
/// Arial Narrow is used when the host has it; otherwise Arial is drawn condensed
/// (Arial Narrow is Arial at roughly 82% width), so every host prints the same shapes.
/// </summary>
public sealed class Cr1FontResolver : IFontResolver
{
    public const string Family = "CR1";

    private static readonly string FontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    /// <summary>True when Arial Narrow is installed, so text needs no horizontal condensing.</summary>
    public static bool HasNativeNarrow { get; } = File.Exists(Path.Combine(FontsDir, "ARIALN.TTF"));

    /// <summary>Horizontal scale applied to narrow text when Arial Narrow is missing.</summary>
    public static double NarrowScale => HasNativeNarrow ? 1.0 : 0.82;

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? "cr1-bold" : "cr1-regular");

    public byte[]? GetFont(string faceName)
    {
        var bold = faceName == "cr1-bold";
        string[] candidates = bold
            ? ["ARIALNB.TTF", "arialbd.ttf", "LiberationSans-Bold.ttf", "DejaVuSans-Bold.ttf"]
            : ["ARIALN.TTF", "arial.ttf", "LiberationSans-Regular.ttf", "DejaVuSans.ttf"];

        string[] dirs = [FontsDir, "/usr/share/fonts/truetype/msttcorefonts", "/usr/share/fonts/truetype/liberation", "/usr/share/fonts/truetype/dejavu"];
        foreach (var dir in dirs)
            foreach (var file in candidates)
            {
                var path = Path.Combine(dir, file);
                if (File.Exists(path)) return File.ReadAllBytes(path);
            }
        return null;
    }
}
