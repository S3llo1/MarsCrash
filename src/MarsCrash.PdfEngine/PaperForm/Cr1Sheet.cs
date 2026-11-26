using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// Drawing primitives for one CR1 page, laid out on the paper form's own grid:
/// 51 columns of white blocks across the page and 60 rows (row -1 is the instruction bar,
/// rows 0–58 the form). All positions are in millimetres on A4 and are converted to points here.
/// Measured from a scan of the blank CR1 (1) 2020/8.3.
/// </summary>
public sealed class Cr1Sheet(XGraphics g)
{
    public const double PageW = 210, PageH = 297;
    public const int Cols = 51;
    public const double X0 = 5.6, Width = 202.0, CellW = Width / Cols;   // ≈ 3.96 mm; printed area sits 5.6 mm from the left edge
    public const double Y0 = 5.3, RowH = 4.52;                         // top of row -1

    // Paper colours (CR1 green tint, cream title bars, white blocks)
    public static readonly XColor Frame = XColor.FromArgb(0xC4, 0xCE, 0xBD);
    public static readonly XColor FrameBand = XColor.FromArgb(0xE3, 0xEA, 0xDE);
    public static readonly XColor Field = XColor.FromArgb(0xD9, 0xE2, 0xD2);
    public static readonly XColor Rule = XColor.FromArgb(0xB3, 0xC0, 0xA9);
    public static readonly XColor LabelBg = XColor.FromArgb(0xF1, 0xF3, 0xEE);
    public static readonly XColor Cream = XColor.FromArgb(0xF4, 0xEB, 0xD8);
    public static readonly XColor Ink = XColor.FromArgb(0x1A, 0x1A, 0x1A);
    public static readonly XColor Fill = XColor.FromArgb(0x0B, 0x2A, 0x6F);   // captured values: dark blue, like a ballpoint

    private const double Pt = 72.0 / 25.4;
    private const double BoxGapX = 0.32, BoxGapY = 0.42;

    public XGraphics G { get; } = g;

    public static double X(double col) => X0 + col * CellW;
    public static double Y(double row) => Y0 + (row + 1) * RowH;

    // ───────────── Basic shapes (mm) ─────────────
    public void Rect(double x, double y, double w, double h, XColor fill) =>
        G.DrawRectangle(new XSolidBrush(fill), x * Pt, y * Pt, w * Pt, h * Pt);

    public void Line(double x1, double y1, double x2, double y2, XColor color, double widthMm) =>
        G.DrawLine(new XPen(color, widthMm * Pt), x1 * Pt, y1 * Pt, x2 * Pt, y2 * Pt);

    /// <summary>Narrow text. <paramref name="x"/> is the left, centre or right edge per <paramref name="align"/>; <paramref name="yMid"/> is the vertical centre.</summary>
    public void Text(double x, double yMid, string text, double sizePt, bool bold = false, XStringAlignment align = XStringAlignment.Near, XColor? color = null, bool narrow = true)
    {
        if (string.IsNullOrEmpty(text)) return;
        var font = new XFont(Cr1FontResolver.Family, sizePt, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
        var sx = narrow ? Cr1FontResolver.NarrowScale : 1.0;
        var width = G.MeasureString(text, font).Width * sx;
        var left = align switch
        {
            XStringAlignment.Center => x * Pt - width / 2,
            XStringAlignment.Far => x * Pt - width,
            _ => x * Pt,
        };
        // Baseline so that capitals sit centred on yMid.
        var baseline = yMid * Pt + sizePt * 0.36;
        var state = G.Save();
        G.TranslateTransform(left, baseline);
        G.ScaleTransform(sx, 1);
        G.DrawString(text, font, new XSolidBrush(color ?? Ink), 0, 0, XStringFormats.BaseLineLeft);
        G.Restore(state);
    }

    public double TextWidth(string text, double sizePt, bool bold = false)
    {
        var font = new XFont(Cr1FontResolver.Family, sizePt, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
        return G.MeasureString(text, font).Width * Cr1FontResolver.NarrowScale / Pt;
    }

    // ───────────── Page furniture ─────────────
    /// <summary>Outer frame, light band and the green body of the form from row -1 to <paramref name="lastRow"/>.</summary>
    public void Body(int lastRow)
    {
        var top = Y(-1) - 1.6;
        var bottom = PageH - 3.0;
        Rect(1.6, top - 1.2, PageW - 3.2, bottom - top + 1.2, Frame);
        Rect(2.4, top - 0.4, PageW - 4.8, bottom - top - 0.4, FrameBand);
        Rect(X0, Y(-1), Width, Y(lastRow + 1) - Y(-1), Field);
    }

    /// <summary>Cream title bar across columns <paramref name="c0"/>..<paramref name="c1"/> (inclusive).</summary>
    public void Bar(double row, double c0, double c1, XColor? color = null)
    {
        Rect(X(c0), Y(row) + 0.25, X(c1 + 1) - X(c0), RowH - 0.5, color ?? Cream);
    }

    /// <summary>Lighter panel behind labels, e.g. the centre column of the person blocks.</summary>
    public void Panel(double r0, double r1, double c0, double c1) =>
        Rect(X(c0), Y(r0), X(c1 + 1) - X(c0), Y(r1 + 1) - Y(r0), LabelBg);

    /// <summary>Darker rule under a row across columns c0..c1.</summary>
    public void RuleUnder(double row, double c0, double c1, double widthMm = 0.35) =>
        Line(X(c0), Y(row + 1), X(c1 + 1), Y(row + 1), Rule, widthMm);

    // ───────────── Labels ─────────────
    public void Label(double row, double col, string text, double size = 7.2, bool bold = false) =>
        Text(X(col), Y(row) + RowH / 2, text, size, bold);

    public void LabelRight(double row, double colEnd, string text, double size = 7.2, bool bold = false) =>
        Text(X(colEnd), Y(row) + RowH / 2, text, size, bold, XStringAlignment.Far);

    /// <summary>Centred label over columns c0..c1, spanning rows r0..r1 (one line per row of text).</summary>
    public void LabelCentre(double r0, double r1, double c0, double c1, string text, double size = 8.0, bool bold = false)
    {
        var lines = text.Split('\n');
        var mid = (Y(r0) + Y(r1 + 1)) / 2;
        var lineH = size / Pt * 1.18;
        var first = mid - (lines.Length - 1) * lineH / 2;
        var cx = (X(c0) + X(c1 + 1)) / 2;
        for (var i = 0; i < lines.Length; i++)
            Text(cx, first + i * lineH, lines[i], size, bold, XStringAlignment.Center);
    }

    /// <summary>Lines of text, left-aligned at <paramref name="col"/>, centred vertically on <paramref name="rowMid"/> (a fractional row).</summary>
    public void Lines(double rowMid, double col, string text, double size, double stepRows, bool bold = false)
    {
        var lines = text.Split('\n');
        var mid = Y(rowMid) - (lines.Length - 1) * stepRows * RowH / 2;
        for (var i = 0; i < lines.Length; i++)
            Text(X(col), mid + i * stepRows * RowH, lines[i], size, bold);
    }

    /// <summary>Section heading centred over columns c0..c1 (exclusive end) on a cream bar; an optional smaller suffix follows the title, e.g. "(Mark ONLY One)".</summary>
    public void Heading(double row, double c0, double c1, string title, string? suffix = null, double size = 8.6, double suffixSize = 6.6, bool bar = true, double barRows = 1)
    {
        if (bar) Rect(X(c0), Y(row) + 0.2, X(c1) - X(c0), barRows * RowH - 0.4, Cream);
        var mid = Y(row) + RowH / 2;
        var w1 = TextWidth(title, size, true);
        var w2 = suffix is null ? 0 : TextWidth(" " + suffix, suffixSize, true);
        var left = (X(c0) + X(c1)) / 2 - (w1 + w2) / 2;
        Text(left, mid, title, size, bold: true);
        if (suffix is not null) Text(left + w1, mid + (size - suffixSize) * 0.06, " " + suffix, suffixSize, bold: true);
    }

    /// <summary>Text centred over columns c0..c1 (exclusive end) at a fractional row centre.</summary>
    public void Centre(double rowMid, double c0, double c1, string text, double size, bool bold = false) =>
        Text((X(c0) + X(c1)) / 2, Y(rowMid), text, size, bold, XStringAlignment.Center);

    /// <summary>An image placed in a box given in grid units (c0, r0, c1, r1 are edges; rows are top edges).</summary>
    public void Image(XImage? image, double c0, double r0, double c1, double r1)
    {
        if (image is null) return;
        G.DrawImage(image, X(c0) * Pt, Y(r0) * Pt, (X(c1) - X(c0)) * Pt, (Y(r1) - Y(r0)) * Pt);
    }

    /// <summary>A white block of arbitrary width starting at a fractional column; writes one value centred in it.</summary>
    public void BlockAt(double row, double col, double widthCells, string? value)
    {
        Rect(X(col) + BoxGapX, Y(row) + BoxGapY, widthCells * CellW - 2 * BoxGapX, RowH - 2 * BoxGapY, XColors.White);
        if (!string.IsNullOrWhiteSpace(value))
            Text(X(col) + widthCells * CellW / 2, Y(row) + RowH / 2, value.Trim().ToUpperInvariant(), 8.4, color: Fill, align: XStringAlignment.Center, narrow: false);
    }

    /// <summary>Tiny "Specify" cue above a write-in area, as printed.</summary>
    public void Cue(double row, double col, string text = "Specify") =>
        Text(X(col) + 0.1, Y(row) + 1.0, text, 4.2);

    // ───────────── Blocks ─────────────
    public void Block(double row, double col, double widthCells = 1)
    {
        Rect(X(col) + BoxGapX, Y(row) + BoxGapY, widthCells * CellW - 2 * BoxGapX, RowH - 2 * BoxGapY, XColors.White);
    }

    /// <summary>A run of single-character blocks. The value is written one character per block in capitals;
    /// a value longer than the run is written across it in smaller type so nothing is lost.</summary>
    public void Blocks(double row, double col, int count, string? value)
    {
        for (var i = 0; i < count; i++) Block(row, col + i);
        WriteInBlocks(row, col, count, value);
    }

    public void WriteInBlocks(double row, double col, int count, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var text = string.Join(' ', value.Trim().ToUpperInvariant().Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));
        var cy = Y(row) + RowH / 2;

        // Strictly one character per block, as the form asks. What does not fit is continued on the additional page.
        var shown = Math.Min(text.Length, count);
        for (var i = 0; i < shown; i++)
            Text(X(col + i) + CellW / 2, cy, text[i].ToString(), 8.4, color: Fill, align: XStringAlignment.Center, narrow: false);

        if (text.Length > count)
        {
            Text(X(col + count) - 0.15, Y(row) + 0.9, "*", 6.5, bold: true, color: Fill, align: XStringAlignment.Far, narrow: false);
            Overflow?.Add($"{PageLabel}: \"{text[..count].TrimEnd()}…\"  in full:  {text}");
        }
    }

    /// <summary>Where this page sits (e.g. "Page 1" or "Form 2, page 3"), used in overflow notes.</summary>
    public string PageLabel { get; init; } = "";

    /// <summary>Values longer than their blocks, collected for the additional page (shared by every page of the PDF).</summary>
    public List<string>? Overflow { get; init; }

    /// <summary>Tick block: a white block that shows an X when <paramref name="on"/>.</summary>
    public void Tick(double row, double col, bool on)
    {
        Block(row, col);
        if (!on) return;
        var x = X(col) + BoxGapX + 0.55;
        var y = Y(row) + BoxGapY + 0.55;
        var w = CellW - 2 * BoxGapX - 1.1;
        var h = RowH - 2 * BoxGapY - 1.1;
        Line(x, y, x + w, y + h, Fill, 0.38);
        Line(x + w, y, x, y + h, Fill, 0.38);
    }

    /// <summary>Printed option "code [block] label": code right-aligned in column <paramref name="col"/>, block in the next column, label after it.</summary>
    public void Option(double row, double col, string code, string label, bool on, double size = 7.2)
    {
        Text(X(col) + CellW * 0.55, Y(row) + RowH / 2, code, size, align: XStringAlignment.Center);
        Tick(row, col + 1, on);
        if (!string.IsNullOrEmpty(label)) Label(row, col + 2 + 0.12, label, size);
    }

    /// <summary>Printed option "label code [block]" (label first), as in the province row.</summary>
    public void OptionAfter(double row, double col, string label, string code, bool on, double size = 7.2)
    {
        Label(row, col, label, size);
        Text(X(col + 2) - 0.6, Y(row) + RowH / 2, code, size, align: XStringAlignment.Far);
        Tick(row, col + 2, on);
    }

    /// <summary>One long white write-in field (no character blocks), as printed for "Specify" lines.</summary>
    public void WriteIn(double row, double c0, double c1, string? value)
    {
        Rect(X(c0) + BoxGapX, Y(row) + BoxGapY, X(c1) - X(c0) - 2 * BoxGapX, RowH - 2 * BoxGapY, XColors.White);
        if (string.IsNullOrWhiteSpace(value)) return;
        var text = value.Trim().ToUpperInvariant();
        var size = 7.6;
        var avail = X(c1) - X(c0) - 1.6;
        while (size > 4.5 && TextWidth(text, size) > avail) size -= 0.25;
        Text(X(c0) + 0.8, Y(row) + RowH / 2 + 0.35, text, size, color: Fill);
    }

    /// <summary>Separator glyph ("/", "&amp;", ":", "(", ")") centred in a cell.</summary>
    public void Glyph(double row, double col, string glyph, double size = 7.6) =>
        Text(X(col) + CellW / 2, Y(row) + RowH / 2, glyph, size, align: XStringAlignment.Center);

    // ───────────── Barcode ─────────────
    /// <summary>Code 128 barcode on a white label, as stuck under the paper form. Narrows the bars so it never exceeds <paramref name="maxWidthMm"/>.</summary>
    public void Barcode(double xMid, double yTop, double heightMm, double maxWidthMm, string text)
    {
        var widths = Code128.Encode(text);
        var moduleMm = Math.Min(0.33, maxWidthMm / widths.Sum());
        var total = widths.Sum() * moduleMm;
        Rect(xMid - maxWidthMm / 2 - 2.5, yTop - 1.6, maxWidthMm + 5, heightMm + 7.0, XColors.White);
        var x = xMid - total / 2;
        for (var i = 0; i < widths.Count; i++)
        {
            var w = widths[i] * moduleMm;
            if (i % 2 == 0) Rect(x, yTop, w, heightMm, XColors.Black);
            x += w;
        }
        Text(xMid, yTop + heightMm + 2.5, text, 10.5, align: XStringAlignment.Center, narrow: false);
    }
}
