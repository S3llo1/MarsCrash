using MarsCrash.Domain.CrashReports;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// "Add additional page if required": ruled continuation sheets in the form's style for text that did not fit
/// on the form — the rest of the brief description, and entries longer than their blocks (marked * on the form).
/// </summary>
internal static class Cr1Continuation
{
    private const double Size = 7.6;
    private const int FirstRow = 1, LastRow = 59;

    public static void Draw(PdfDocument doc, Func<PdfDocument, PdfPage> newPage, CrashReport report, IReadOnlyList<(string Heading, IReadOnlyList<string> Paragraphs)> sections)
    {
        // Lay out every line first (heading lines are bold), then fill as many sheets as needed.
        var lines = new List<(string Text, bool Heading)>();
        using (var measure = XGraphics.CreateMeasureContext(new XSize(595, 842), XGraphicsUnit.Point, XPageDirection.Downwards))
        {
            var m = new Cr1Sheet(measure);
            var width = Cr1Sheet.X(51) - Cr1Sheet.X(0.2) - 1;
            foreach (var (heading, paragraphs) in sections)
            {
                if (lines.Count > 0) lines.Add(("", false));
                lines.Add((heading, true));
                foreach (var p in paragraphs)
                    lines.AddRange(Wrap(m, p, width).Select(l => (l, false)));
            }
        }

        var perPage = LastRow - FirstRow + 1;
        var pages = Math.Max(1, (lines.Count + perPage - 1) / perPage);
        for (var page = 0; page < pages; page++)
        {
            using var gfx = XGraphics.FromPdfPage(newPage(doc));
            var s = new Cr1Sheet(gfx);
            s.Body(60);
            s.Bar(-1, 0, 50);
            s.Text(Cr1Sheet.X(1), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2, $"ADDITIONAL PAGE  ·  MARS ID {report.MarsId}", 7.4, bold: true);
            s.Text(Cr1Sheet.X(51) - 1.0, Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2, "CR1", 10, bold: true, align: XStringAlignment.Far, narrow: false);
            s.Label(0, 0.1, "Continued from the form (entries marked * did not fit their blocks)", 7.4, bold: true);

            for (var r = FirstRow; r <= LastRow; r++)
                s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(r) + 0.3, Cr1Sheet.X(51) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.6, XColors.White);

            foreach (var (i, (text, heading)) in lines.Skip(page * perPage).Take(perPage).Index())
                if (text.Length > 0)
                    s.Text(Cr1Sheet.X(0.2), Cr1Sheet.Y(FirstRow + i) + Cr1Sheet.RowH / 2, text, Size, bold: heading, color: heading ? Cr1Sheet.Ink : Cr1Sheet.Fill);

            s.Bar(60, 0, 50);
            s.LabelCentre(60, 60, 0, 50, pages > 1 ? $"ADDITIONAL PAGE {page + 1} OF {pages}" : "ADDITIONAL PAGE", 7.4, bold: true);
        }
    }

    private static IEnumerable<string> Wrap(Cr1Sheet s, string text, double width)
    {
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && s.TextWidth(next, Size) > width) { yield return line; line = word; }
            else line = next;
        }
        if (line.Length > 0) yield return line;
    }
}
