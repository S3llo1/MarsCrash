using MarsCrash.Domain.CrashReports;
using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// "Add additional page if required": a ruled continuation sheet in the form's style,
/// used when free text (the brief description) does not fit on its printed lines.
/// </summary>
internal static class Cr1Continuation
{
    public static void Draw(Cr1Sheet s, CrashReport report, string title, string text)
    {
        s.Body(61);
        s.Bar(-1, 0, 50);
        s.Text(Cr1Sheet.X(1), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2, $"ADDITIONAL PAGE  ·  MARS ID {report.MarsId}", 7.4, bold: true);
        s.Text(Cr1Sheet.X(51) - 1.0, Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2, "CR1", 10, bold: true, align: XStringAlignment.Far, narrow: false);
        s.Label(0, 0.1, title, 8.6, bold: true);

        for (var r = 1; r <= 60; r++)
            s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(r) + 0.3, Cr1Sheet.X(51) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.6, XColors.White);

        const double size = 7.6;
        var width = Cr1Sheet.X(51) - Cr1Sheet.X(0.2) - 1;
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var wi = 0;
        for (var r = 1; r <= 60 && wi < words.Length; r++)
        {
            var line = "";
            while (wi < words.Length)
            {
                var next = line.Length == 0 ? words[wi] : line + " " + words[wi];
                if (s.TextWidth(next, size) > width && line.Length > 0) break;
                line = next; wi++;
            }
            s.Text(Cr1Sheet.X(0.2), Cr1Sheet.Y(r) + Cr1Sheet.RowH / 2, line, size, color: Cr1Sheet.Fill);
        }

        s.Bar(61, 0, 50);
        s.LabelCentre(61, 61, 0, 50, "ADDITIONAL PAGE", 7.4, bold: true);
    }
}
