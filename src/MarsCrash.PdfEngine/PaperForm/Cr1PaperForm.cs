using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// Draws the CR1 as the printed A4 form, like an e-filing return: the blank form is reproduced
/// in vector graphics and the captured values are written into its blocks.
/// </summary>
public static class Cr1PaperForm
{
    static Cr1PaperForm()
    {
        GlobalFontSettings.FontResolver ??= new Cr1FontResolver();
    }

    /// <summary>
    /// Renders the full CR1. Each form is pages 1–4; Rule 19 adds forms when there are more than two vehicles,
    /// and further page 3 / page 4 sheets are added when there are more persons, pedestrians or witnesses
    /// than one form holds. Text that does not fit its lines goes on an "additional page" at the end.
    /// </summary>
    public static byte[] Render(CrashReport report, string provinceCode, byte[]? sketchImage = null,
        byte[]? inspectedSignature = null, byte[]? completedSignature = null, bool certifiedCopy = false)
    {
        var vehicles = report.Vehicles.OrderBy(v => v.VehicleLetter).ToList();
        var drivers = report.Persons.Where(p => p.Role == PersonRole.Driver).OrderBy(p => p.PartyCode).ToList();
        var others = report.Persons.Where(p => p.Role != PersonRole.Driver).OrderBy(p => p.Role).ThenBy(p => p.PartyCode).ToList();
        var injured = others.Where(p => p.Role != PersonRole.Passenger || p.InjurySeverityCode is "1" or "2" or "3").ToList();
        var uninjured = others.Where(p => p.Role == PersonRole.Passenger && p.InjurySeverityCode is not ("1" or "2" or "3")).ToList();
        var pedestrians = others.Where(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist).ToList();
        var dgVehicles = vehicles.Where(v => v.DangerousGoods is not null).ToList();
        var witnesses = report.Witnesses.ToList();

        // Rule 19: two vehicles per form sheet; extra page 3 / page 4 sheets as the data needs
        var vehicleSheets = vehicles.Count == 0 ? [[]] : vehicles.Chunk(2).Select(c => c.ToList()).ToList();
        var page3Sheets = Math.Max(1, Math.Max(Ceil(injured.Count, Cr1Page3.InjuredPerPage), Ceil(uninjured.Count, Cr1Page3.UninjuredPerPage)));
        var page4Sheets = new[] { 1, pedestrians.Count, dgVehicles.Count, Ceil(vehicles.Count, 2), Ceil(witnesses.Count, 2) }.Max();
        var forms = new[] { vehicleSheets.Count, page3Sheets, page4Sheets }.Max();

        using var rtmc = LoadImage("rtmc-logo.png");
        using var dot = LoadImage("dot-transport-logo.png");
        using var sketch = FromBytes(sketchImage);
        using var inspected = FromBytes(inspectedSignature);
        using var completed = FromBytes(completedSignature);
        var pictograms = new Dictionary<string, XImage?>();
        XImage? Picto(string name) => pictograms.TryGetValue(name, out var img) ? img : pictograms[name] = LoadImage($"p2.{name}.png");
        var barcode = report.PaperBookBarcode ?? report.MarsId;

        using var doc = new PdfDocument();
        doc.Info.Title = $"CR1 {report.MarsId}";
        doc.Info.Creator = "MarsCrash";

        string? overflow = null;
        var tooLong = new List<string>();
        Cr1Sheet Sheet(XGraphics gfx, int form, int page) => new(gfx) { Overflow = tooLong, PageLabel = forms > 1 ? $"Form {form + 1}, page {page}" : $"Page {page}" };
        try
        {
            for (var f = 0; f < forms; f++)
            {
                var pair = vehicleSheets.ElementAtOrDefault(f) ?? [];
                var vA = pair.ElementAtOrDefault(0);
                var vB = pair.ElementAtOrDefault(1);
                var dA = vA is not null ? drivers.FirstOrDefault(d => d.CrashVehicleId == vA.Id) : drivers.ElementAtOrDefault(f * 2);
                var dB = vB is not null ? drivers.FirstOrDefault(d => d.CrashVehicleId == vB.Id) : drivers.ElementAtOrDefault(f * 2 + 1);

                // Page 1
                using (var gfx = XGraphics.FromPdfPage(NewPage(doc)))
                {
                    var sheet = Sheet(gfx, f, 1);
                    Cr1Page1.Draw(sheet, report, provinceCode, f + 1, forms, dA, dB, vA, vB, rtmc, dot);
                    sheet.Barcode(106.7, Cr1Sheet.Y(59) + 5.5, 6.4, 42.7, barcode);
                    if (f == 0) Marks(sheet, report, certifiedCopy);
                }

                // Page 2 (the sketch and description belong to the report, so they print on the first form)
                using (var gfx = XGraphics.FromPdfPage(NewPage(doc)))
                {
                    var spill = Cr1Page2.Draw(Sheet(gfx, f, 2), report, [vA, vB], Picto, f == 0 ? sketch : null);
                    if (f == 0) overflow = spill;
                }

                // Page 3
                using (var gfx = XGraphics.FromPdfPage(NewPage(doc)))
                    Cr1Page3.Draw(Sheet(gfx, f, 3), report,
                        injured.Skip(f * Cr1Page3.InjuredPerPage).Take(Cr1Page3.InjuredPerPage).ToList(),
                        uninjured.Skip(f * Cr1Page3.UninjuredPerPage).Take(Cr1Page3.UninjuredPerPage).ToList());

                // Page 4
                using (var gfx = XGraphics.FromPdfPage(NewPage(doc)))
                {
                    var sheet = Sheet(gfx, f, 4);
                    Cr1Page4.Draw(sheet, report, new Cr1Page4.Sheet(
                        pedestrians.ElementAtOrDefault(f), dgVehicles.ElementAtOrDefault(f),
                        vehicles.ElementAtOrDefault(f * 2), vehicles.ElementAtOrDefault(f * 2 + 1),
                        witnesses.ElementAtOrDefault(f * 2), witnesses.ElementAtOrDefault(f * 2 + 1),
                        IsFirst: f == 0), f == 0 ? inspected : null, f == 0 ? completed : null);
                    sheet.Barcode(106.7, Cr1Sheet.Y(60) + 3.0, 6.4, 42.7, barcode);
                }
            }

            var sections = new List<(string, IReadOnlyList<string>)>();
            if (overflow is not null) sections.Add(("BRIEF DESCRIPTION OF CRASH (continued from page 2)", [overflow]));
            if (tooLong.Count > 0) sections.Add(("ENTRIES CONTINUED (marked * on the form: one character per block, the rest continues here)", tooLong));
            if (sections.Count > 0) Cr1Continuation.Draw(doc, NewPage, report, sections);
        }
        finally
        {
            foreach (var img in pictograms.Values) img?.Dispose();
        }

        using var ms = new MemoryStream();
        doc.Save(ms, false);
        return ms.ToArray();
    }

    /// <summary>Rule 5 certified copy stamp and Rule 31 "CANCELLED" (double diagonal lines) on page 1.</summary>
    private static void Marks(Cr1Sheet s, CrashReport report, bool certifiedCopy)
    {
        var red = XColor.FromArgb(0x9B, 0x1C, 0x1C);
        if (certifiedCopy)
            s.Text(Cr1Sheet.PageW - 6, 3.4, "RULE 5 CERTIFIED COPY", 7.6, bold: true, align: XStringAlignment.Far, color: red);

        if (report.Status != CrashReportStatus.Cancelled) return;
        s.Line(14, 270, 196, 40, red, 0.9);
        s.Line(24, 277, 206, 47, red, 0.9);
        const double Pt = 72.0 / 25.4;
        var state = s.G.Save();
        s.G.RotateAtTransform(-51.6, new XPoint(105 * Pt, 158 * Pt));
        s.Text(105, 158, "CANCELLED", 54, bold: true, align: XStringAlignment.Center, color: red, narrow: false);
        s.G.Restore(state);
    }

    private static int Ceil(int count, int per) => (count + per - 1) / per;

    private static XImage? FromBytes(byte[]? bytes) => bytes is { Length: > 0 } ? XImage.FromStream(new MemoryStream(bytes)) : null;

    private static PdfPage NewPage(PdfDocument doc)
    {
        var page = doc.AddPage();
        page.Width = XUnit.FromMillimeter(Cr1Sheet.PageW);
        page.Height = XUnit.FromMillimeter(Cr1Sheet.PageH);
        return page;
    }

    private static XImage? LoadImage(string name)
    {
        var stream = typeof(Cr1PaperForm).Assembly.GetManifestResourceStream($"MarsCrash.PdfEngine.PaperForm.Assets.{name}");
        return stream is null ? null : XImage.FromStream(stream);
    }
}
