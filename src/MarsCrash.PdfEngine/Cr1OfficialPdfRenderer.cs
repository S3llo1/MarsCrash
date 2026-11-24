using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MarsCrash.PdfEngine;

public sealed class Cr1OfficialPdfRenderer : ICr1PdfRenderer
{
    private const string CrHeaderBg = "#E9EFE5";
    private const string CrSectionBg = "#DDE5D7";
    private const string CrBorder = "#64748B";

    static Cr1OfficialPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        GlobalFontSettings.FontResolver ??= new SystemFallbackFontResolver();
    }

    public Task<byte[]> RenderCr1PdfAsync(
        CrashReport report,
        string provinceCode,
        string? stationName,
        byte[]? sketchImageBytes = null,
        bool isCertifiedCopy = false,
        CancellationToken ct = default)
    {
        var vehicles = report.Vehicles.OrderBy(v => v.VehicleLetter).ToList();
        var drivers = report.Persons.Where(p => p.Role == PersonRole.Driver).OrderBy(p => p.PartyCode).ToList();
        var passengers = report.Persons.Where(p => p.Role == PersonRole.Passenger).OrderBy(p => p.PartyCode).ToList();
        var pedestrians = report.Persons.Where(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist).OrderBy(p => p.PartyCode).ToList();

        // Rule 19: If >2 vehicles/drivers, generate additional Form sheets (2 per sheet)
        var vehicleChunks = vehicles.Count == 0
            ? new List<List<CrashVehicle>> { new() }
            : vehicles.Chunk(2).Select(c => c.ToList()).ToList();

        var formCount = vehicleChunks.Count;

        var rawPdf = Document.Create(container =>
        {
            for (var formIdx = 0; formIdx < formCount; formIdx++)
            {
                var formNumber = formIdx + 1;
                var pairVehicles = vehicleChunks[formIdx];
                var vA = pairVehicles.ElementAtOrDefault(0);
                var vB = pairVehicles.ElementAtOrDefault(1);
                var dA = vA is not null ? drivers.FirstOrDefault(d => d.CrashVehicleId == vA.Id) : drivers.ElementAtOrDefault(formIdx * 2);
                var dB = vB is not null ? drivers.FirstOrDefault(d => d.CrashVehicleId == vB.Id) : drivers.ElementAtOrDefault(formIdx * 2 + 1);

                // ==================== PAGE 1: CRASH LOCATION + DRIVERS A/B + VEHICLES A/B ====================
                container.Page(page =>
                {
                    ConfigureCr1Page(page);
                    page.Header().Element(h => RenderTopBanner(h, report, formNumber, formCount, isCertifiedCopy));

                    page.Content().PaddingTop(4).Column(col =>
                    {
                        col.Spacing(4);
                        var loc = report.Location;

                        // Header metadata row
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                            GridCell(t, "SAPS Area", loc?.SapsArea ?? stationName);
                            GridCell(t, "CAS No.", loc?.CasNumber);
                            GridCell(t, "CR No.", loc?.CrNumber);
                            GridCell(t, "Capturing No.", loc?.CapturingNumber);

                            GridCell(t, "Incident Report No.", loc?.IncidentReportNumber);
                            GridCell(t, "Crash Date", loc?.CrashDate.ToString("dd/MM/yyyy"));
                            GridCell(t, "Time (24h)", loc?.CrashTime.ToString("HH:mm"));
                            GridCell(t, "No. of Vehicles", (loc?.NumberOfVehiclesInvolved ?? vehicles.Count).ToString());
                        });

                        // Crash Location bar
                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(3)
                            .Text($"CRASH LOCATION  |  Province: {provinceCode}  |  Built-Up: {(loc?.IsBuiltUpArea == true ? "1 Yes" : "2 No")}  |  Speed Limit: {loc?.SpeedLimitKmh} km/h  |  Road No: {loc?.RoadNumber}  |  Km: {loc?.KmMarkerNumber}")
                            .FontSize(7.5f).Bold();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(2); c.RelativeColumn(1.5f); });
                            GridCell(t, "Street / Road Name", loc?.StreetOrRoadName);
                            GridCell(t, "At Intersection With", loc?.IntersectionWith);
                            GridCell(t, "GPS X / Y", loc?.GpsX is not null ? $"{loc.GpsX}, {loc.GpsY}" : "");
                            GridCell(t, "Suburb", loc?.Suburb);
                            GridCell(t, "City / Town", loc?.CityOrTown);
                            GridCell(t, "Rural Reference", loc?.RuralFromDescription);
                        });

                        // Side-by-Side Driver Particulars (A | Label | B)
                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(3)
                            .Text("PARTICULARS OF DRIVER / MOTORCYCLIST").FontSize(7.5f).Bold().AlignCenter();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(2.2f); c.RelativeColumn(1.6f); c.RelativeColumn(2.2f); });
                            ComparisonRow(t, "Party / Vehicle", $"DRIVER {dA?.PartyCode ?? "A"}", $"DRIVER {dB?.PartyCode ?? "B"}", bold: true);
                            ComparisonRow(t, "ID Type / ID Number / Age", $"{dA?.IdType} {dA?.IdNumber} ({dA?.Age})", $"{dB?.IdType} {dB?.IdNumber} ({dB?.Age})");
                            ComparisonRow(t, "Surname & Full Names", $"{dA?.Surname} {dA?.FullNames}", $"{dB?.Surname} {dB?.FullNames}");
                            ComparisonRow(t, "Residential Address", dA?.ResidentialAddress, dB?.ResidentialAddress);
                            ComparisonRow(t, "Cell / Other Phone", dA?.CellPhone, dB?.CellPhone);
                            ComparisonRow(t, "Licence Type / No. / Code", $"{dA?.DriverLicence?.LicenceType} {dA?.DriverLicence?.LicenceNumber} [{dA?.DriverLicence?.LicenceCode}]", $"{dB?.DriverLicence?.LicenceType} {dB?.DriverLicence?.LicenceNumber} [{dB?.DriverLicence?.LicenceCode}]");
                            ComparisonRow(t, "PrPD Code / Expiry", $"{dA?.DriverLicence?.PrPdCode} {dA?.DriverLicence?.PrPdExpiryDate}", $"{dB?.DriverLicence?.PrPdCode} {dB?.DriverLicence?.PrPdExpiryDate}");
                            ComparisonRow(t, "Severity (1 Fatal..4 None)", dA?.InjurySeverityCode, dB?.InjurySeverityCode);
                            ComparisonRow(t, "Seatbelt (1 Used / 2 Not)", dA?.SeatbeltHelmetCode, dB?.SeatbeltHelmetCode);
                            ComparisonRow(t, "Alcohol / Drug Suspected", $"Alc:{dA?.AlcoholSuspectedCode} Drg:{dA?.DrugSuspectedCode}", $"Alc:{dB?.AlcoholSuspectedCode} Drg:{dB?.DrugSuspectedCode}");
                        });

                        // Side-by-Side Vehicle Details (A | Label | B)
                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(3)
                            .Text("DETAILS OF VEHICLES").FontSize(7.5f).Bold().AlignCenter();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(2.2f); c.RelativeColumn(1.6f); c.RelativeColumn(2.2f); });
                            ComparisonRow(t, "Vehicle Reference", $"VEHICLE {vA?.VehicleLetter ?? "A"}", $"VEHICLE {vB?.VehicleLetter ?? "B"}", bold: true);
                            ComparisonRow(t, "Reg Country / Licence & Disc", $"{vA?.RegistrationCountryCode} | {vA?.LicenceAndDiscNumber}", $"{vB?.RegistrationCountryCode} | {vB?.LicenceAndDiscNumber}");
                            ComparisonRow(t, "Colour, Make & Model", $"{vA?.ColourAndMake} {vA?.Model}", $"{vB?.ColourAndMake} {vB?.Model}");
                            ComparisonRow(t, "VIN Number", vA?.VinNumber, vB?.VinNumber);
                            ComparisonRow(t, "Damage Zones (1-21)", string.Join(", ", vA?.DamageZones.Select(z => z.DamageZoneCode) ?? []), string.Join(", ", vB?.DamageZones.Select(z => z.DamageZoneCode) ?? []));
                            ComparisonRow(t, "Breakdown Co.", vA?.BreakdownCompanyDetails, vB?.BreakdownCompanyDetails);
                        });
                    });

                    page.Footer().Element(f => RenderCr1Footer(f, report, 1));
                });

                // Only generate Pages 2-4 on Form 1 (Rules 18-19: additional forms only append extra parties)
                if (formIdx > 0) continue;

                // ==================== PAGE 2: ENVIRONMENT, VEHICLE CODES & ACCIDENT SKETCH ====================
                container.Page(page =>
                {
                    ConfigureCr1Page(page);
                    page.Header().Element(h => RenderTopBanner(h, report, 1, formCount, isCertifiedCopy));

                    page.Content().PaddingTop(6).Column(col =>
                    {
                        col.Spacing(6);
                        var env = report.Environment;

                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(4)
                            .Text("ROAD, TRAFFIC CONTROL, CRASH CLASSIFICATION & ENVIRONMENT (CR1 PAGE 2)").FontSize(8).Bold();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                            GridCell(t, "Traffic Control Type", env?.TrafficControlTypeCode);
                            GridCell(t, "Road Signs Condition", env?.RoadSignsConditionCode);
                            GridCell(t, "Road Marking Visibility", env?.RoadMarkingVisibilityCode);

                            GridCell(t, "Crash Type (1-12)", env?.CrashTypeCode);
                            GridCell(t, "Hit & Run", env?.IsHitAndRun == true ? "1 Yes" : "2 No");
                            GridCell(t, "Junction Type", env?.JunctionTypeCode);

                            GridCell(t, "Functional Class", env?.RoadFunctionalClassCode);
                            GridCell(t, "Road Layout / Surface", $"{env?.RoadLayoutCode} / {env?.RoadSurfaceTypeCode}");
                            GridCell(t, "Surface Quality / Cond.", $"{env?.RoadSurfaceQualityCode} / {env?.RoadSurfaceConditionCode}");

                            GridCell(t, "Light Condition", env?.LightConditionCode);
                            GridCell(t, "Weather Codes", string.Join(", ", env?.WeatherConditions.Select(w => w.WeatherCode) ?? []));
                            GridCell(t, "Obstructions / Overtaking", $"{env?.ObstructionCode} / {env?.OvertakingControlCode}");
                        });

                        col.Item().Border(0.75f).BorderColor(CrBorder).Padding(6).Column(box =>
                        {
                            box.Item().Text("BRIEF DESCRIPTION OF CRASH (It is alleged that...)").FontSize(7.5f).Bold();
                            box.Item().PaddingTop(4).MinHeight(55).Text(env?.BriefDescription ?? " ").FontSize(8.5f);
                        });

                        col.Item().Border(0.75f).BorderColor(CrBorder).Padding(6).Column(box =>
                        {
                            box.Item().Row(r =>
                            {
                                r.RelativeItem().Text("ACCIDENT SKETCH (Show Direction North ↑, vehicles, point of impact & measurements)").FontSize(7.5f).Bold();
                                r.ConstantItem(30).AlignRight().Text("N ↑").FontSize(9).Bold();
                            });

                            if (sketchImageBytes is { Length: > 0 })
                                box.Item().Height(230).AlignCenter().Image(sketchImageBytes).FitArea();
                            else
                                box.Item().Height(230);
                        });
                    });

                    page.Footer().Element(f => RenderCr1Footer(f, report, 2));
                });

                // ==================== PAGE 3: SUMMARY OF PERSONS INVOLVED & PASSENGERS ====================
                container.Page(page =>
                {
                    ConfigureCr1Page(page);
                    page.Header().Element(h => RenderTopBanner(h, report, 1, formCount, isCertifiedCopy));

                    page.Content().PaddingTop(6).Column(col =>
                    {
                        col.Spacing(6);
                        var allPersons = report.Persons.ToList();
                        var fatal = allPersons.Count(p => p.InjurySeverityCode == "1");
                        var serious = allPersons.Count(p => p.InjurySeverityCode == "2");
                        var slight = allPersons.Count(p => p.InjurySeverityCode == "3");
                        var uninjured = allPersons.Count(p => p.InjurySeverityCode is "4" or null);

                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(4)
                            .Text("SUMMARY OF PERSONS INVOLVED (INCLUDING DRIVER / BICYCLIST) — CR1 PAGE 3").FontSize(8).Bold().AlignCenter();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                            GridCell(t, "1. Fatalities", fatal.ToString());
                            GridCell(t, "2. Seriously Injured", serious.ToString());
                            GridCell(t, "3. Slightly Injured", slight.ToString());
                            GridCell(t, "4. Visibly Not Injured", uninjured.ToString());
                        });

                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(4)
                            .Text("PARTICULARS OF PASSENGERS, PEDESTRIANS & INJURED PERSONS").FontSize(7.5f).Bold();

                        var nonDrivers = passengers.Concat(pedestrians).ToList();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(45);
                                c.RelativeColumn(1.4f);
                                c.RelativeColumn(1.3f);
                                c.RelativeColumn(1.2f);
                                c.ConstantColumn(55);
                                c.RelativeColumn(1.2f);
                            });

                            TableHead(t, "Party", "Surname & Initials", "ID / Age", "Cellphone", "Severity", "Hospital / Seatbelt");

                            var rowCount = Math.Max(nonDrivers.Count, 7);
                            for (var i = 0; i < rowCount; i++)
                            {
                                var p = i < nonDrivers.Count ? nonDrivers[i] : null;
                                TableRow(t,
                                    p?.PartyCode ?? " ",
                                    p is not null ? $"{p.Surname} {p.Initials}" : " ",
                                    p is not null ? $"{p.IdNumber} ({p.Age})" : " ",
                                    p?.CellPhone ?? " ",
                                    p?.InjurySeverityCode ?? " ",
                                    p is not null ? $"{p.AmbulanceAndHospital} SB:{p.SeatbeltHelmetCode}" : " ");
                            }
                        });
                    });

                    page.Footer().Element(f => RenderCr1Footer(f, report, 3));
                });

                // ==================== PAGE 4: CONTRIBUTORY FACTORS, WITNESSES & OFFICIAL USE ====================
                container.Page(page =>
                {
                    ConfigureCr1Page(page);
                    page.Header().Element(h => RenderTopBanner(h, report, 1, formCount, isCertifiedCopy));

                    page.Content().PaddingTop(6).Column(col =>
                    {
                        col.Spacing(6);

                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(4)
                            .Text("ALLEGED CONTRIBUTORY FACTORS ([X] = Factor | [MAJOR] = Encircled Major Factor) — CR1 PAGE 4")
                            .FontSize(7.5f).Bold().AlignCenter();

                        col.Item().Row(r =>
                        {
                            r.Spacing(4);
                            RenderFactorColumn(r.RelativeItem(), "HUMAN FACTORS", report.ContributoryFactors, ContributoryFactorCategory.Human);
                            RenderFactorColumn(r.RelativeItem(), "VEHICLE FACTORS", report.ContributoryFactors, ContributoryFactorCategory.Vehicle);
                            RenderFactorColumn(r.RelativeItem(), "ROAD & ENVIRONMENTAL", report.ContributoryFactors, ContributoryFactorCategory.RoadEnvironmental);
                        });

                        col.Item().Background(CrSectionBg).Border(0.5f).BorderColor(CrBorder).Padding(4)
                            .Text("INDEPENDENT WITNESS / WITNESSES").FontSize(7.5f).Bold().AlignCenter();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(1.5f); c.RelativeColumn(1.2f); c.RelativeColumn(2); c.RelativeColumn(1.2f); });
                            TableHead(t, "Surname & Initials", "ID Number", "Work / Contact Address", "Phone");
                            var witCount = Math.Max(report.Witnesses.Count, 2);
                            var wits = report.Witnesses.ToList();
                            for (var i = 0; i < witCount; i++)
                            {
                                var w = i < wits.Count ? wits[i] : null;
                                TableRow(t, w?.SurnameAndInitials ?? " ", w?.IdNumber ?? " ", w?.WorkOrContactAddress ?? " ", w?.CellOrOtherPhone ?? " ");
                            }
                        });

                        // FOR OFFICIAL USE ONLY
                        var rev = report.OfficialReview;
                        col.Item().Background(CrSectionBg).Border(0.75f).BorderColor(CrBorder).Padding(4)
                            .Text("FOR OFFICIAL USE — TO BE COMPLETED BY A LAW ENFORCEMENT OFFICIAL").FontSize(7.5f).Bold().AlignCenter();

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); c.ConstantColumn(110); });
                            t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(4).Column(c =>
                            {
                                c.Item().Text("Office in which area crash occurred").FontSize(7).Bold();
                                c.Item().Text($"OB No: {rev?.OccurredObNumber}").FontSize(7.5f);
                                c.Item().Text($"Accident Reg No: {rev?.OccurredAccidentRegisterNo}").FontSize(7.5f);
                                c.Item().Text($"SAPS CAS No: {rev?.OccurredSapsCasNo}").FontSize(7.5f);
                                c.Item().Text($"Dept: {rev?.OccurredDepartmentName}").FontSize(7.5f);
                                c.Item().PaddingTop(4).Text($"INSPECTED BY: {rev?.InspectedByRank} {rev?.InspectedByInitials} {rev?.InspectedBySurname} ({rev?.InspectedByServiceNumber})").FontSize(7);
                            });

                            t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(4).Column(c =>
                            {
                                c.Item().Text("Office where reported / Completed By").FontSize(7).Bold();
                                c.Item().Text($"Dept: {rev?.ReportedDepartmentName}").FontSize(7.5f);
                                c.Item().Text($"OB No: {rev?.ReportedObNumber}").FontSize(7.5f);
                                c.Item().Text($"Completed By: {rev?.CompletedByRank} {rev?.CompletedByInitials} {rev?.CompletedBySurname}").FontSize(7.5f);
                                c.Item().Text($"Service No: {rev?.CompletedByServiceNumber}").FontSize(7.5f);
                                c.Item().Text($"Date: {rev?.CompletedAtUtc:dd/MM/yyyy HH:mm}").FontSize(7.5f);
                            });

                            t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(4).AlignCenter().AlignMiddle().Column(c =>
                            {
                                c.Item().Text("OFFICIAL DATE STAMP").FontSize(6.5f).Bold().AlignCenter();
                                c.Item().PaddingTop(8).Text(rev?.OfficialDateStampUtc?.ToString("yyyy-MM-dd") ?? " ").FontSize(8).AlignCenter();
                            });
                        });
                    });

                    page.Footer().Element(f => RenderCr1Footer(f, report, 4));
                });
            }
        }).GeneratePdf();

        // Post-process with PDFsharp: Vector Barcode + Rule 31 CANCELLED double diagonal lines
        var finalPdf = ApplyBarcodeAndRule31Watermark(rawPdf, report);
        return Task.FromResult(finalPdf);
    }

    private static byte[] ApplyBarcodeAndRule31Watermark(byte[] pdfBytes, CrashReport report)
    {
        using var inStream = new MemoryStream(pdfBytes);
        using var doc = PdfReader.Open(inStream, PdfDocumentOpenMode.Modify);

        var codeFont = new XFont("Arial", 8, XFontStyleEx.Bold);
        var barcodeText = report.PaperBookBarcode ?? report.MarsId;

        // Draw crisp vector barcode bars at bottom center of Page 1 & Page 4
        for (var i = 0; i < doc.PageCount; i++)
        {
            using var gfx = XGraphics.FromPdfPage(doc.Pages[i]);
            var xStart = 215.0;
            foreach (var ch in barcodeText)
            {
                var w = (ch % 3) + 1.2;
                gfx.DrawRectangle(XBrushes.Black, xStart, 795, w, 18);
                xStart += w + 2.2;
            }
            gfx.DrawString(barcodeText, codeFont, XBrushes.Black, new XRect(190, 815, 215, 12), XStringFormats.TopCenter);
        }

        // Rule 31: Spoilt/Cancelled CR forms -> double diagonal lines + CANCELLED across Page 1
        if (report.Status == CrashReportStatus.Cancelled && doc.PageCount > 0)
        {
            using var gfx = XGraphics.FromPdfPage(doc.Pages[0]);
            var redPen = new XPen(XColors.DarkRed, 2.5);
            gfx.DrawLine(redPen, 40, 760, 520, 120);
            gfx.DrawLine(redPen, 70, 780, 550, 140);

            var state = gfx.Save();
            gfx.TranslateTransform(297, 421);
            gfx.RotateTransform(-48);
            var cancelFont = new XFont("Arial", 54, XFontStyleEx.Bold);
            gfx.DrawString("CANCELLED", cancelFont, XBrushes.DarkRed, new XRect(-220, -35, 440, 70), XStringFormats.Center);
            gfx.Restore(state);
        }

        using var outStream = new MemoryStream();
        doc.Save(outStream, false);
        return outStream.ToArray();
    }

    private static void ConfigureCr1Page(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(22);
        page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(7.5f).FontColor("#0F172A"));
    }

    private static void RenderTopBanner(IContainer container, CrashReport r, int formNo, int totalForms, bool certified)
    {
        container.Background(CrHeaderBg).Border(0.75f).BorderColor(CrBorder).Padding(5).Row(row =>
        {
            row.RelativeItem().Column(c =>
            {
                c.Item().Text("Please fill in all fields as neatly and as accurately as possible. Used to Save Lives on South African Roads.")
                    .FontSize(6.5f).Bold();
                c.Item().Text($"CR1 CRASH REPORT FORM (CR-Form)  |  MARS_ID: {r.MarsId}  |  Status: {r.Status}")
                    .FontSize(9.5f).Bold();
            });
            row.ConstantItem(130).AlignRight().Column(c =>
            {
                c.Item().Text($"Form {formNo} of {totalForms}").FontSize(8).Bold().AlignRight();
                if (certified)
                    c.Item().Text("[RULE 5 CERTIFIED COPY]").FontSize(7.5f).Bold().FontColor("#B91C1C").AlignRight();
            });
        });
    }

    private static void RenderCr1Footer(IContainer container, CrashReport r, int pageNum)
    {
        container.PaddingBottom(26).Row(row =>
        {
            row.RelativeItem().Text($"MARS_ID: {r.MarsId} | Status: {r.Status}").FontSize(7).FontColor("#475569");
            row.ConstantItem(80).AlignRight().Text($"PAGE {pageNum}").FontSize(7.5f).Bold();
        });
    }

    private static void GridCell(TableDescriptor t, string label, string? value)
    {
        t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(3).Column(c =>
        {
            c.Item().Text(label).FontSize(6.5f).FontColor("#475569").Bold();
            c.Item().Text(string.IsNullOrWhiteSpace(value) ? " " : value).FontSize(8);
        });
    }

    private static void ComparisonRow(TableDescriptor t, string label, string? valA, string? valB, bool bold = false)
    {
        t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(2.5f).Text(string.IsNullOrWhiteSpace(valA) ? " " : valA)
            .FontSize(bold ? 7.5f : 7f).Bold();
        t.Cell().Background("#F1F5F9").Border(0.5f).BorderColor(CrBorder).Padding(2.5f).AlignCenter().Text(label).FontSize(6.8f).Bold();
        t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(2.5f).Text(string.IsNullOrWhiteSpace(valB) ? " " : valB)
            .FontSize(bold ? 7.5f : 7f).Bold();
    }

    private static void TableHead(TableDescriptor t, params string[] headers)
    {
        foreach (var h in headers)
            t.Cell().Background("#F1F5F9").Border(0.5f).BorderColor(CrBorder).Padding(3).Text(h).FontSize(7).Bold();
    }

    private static void TableRow(TableDescriptor t, params string[] cells)
    {
        foreach (var c in cells)
            t.Cell().Border(0.5f).BorderColor(CrBorder).Padding(3).Text(c).FontSize(7.2f);
    }

    private static void RenderFactorColumn(IContainer container, string title, ICollection<CrashContributoryFactor> all, ContributoryFactorCategory cat)
    {
        container.Border(0.5f).BorderColor(CrBorder).Padding(4).Column(c =>
        {
            c.Item().Background("#F1F5F9").Padding(2).Text(title).FontSize(7).Bold().AlignCenter();
            var items = all.Where(f => f.Category == cat).ToList();
            if (items.Count == 0)
            {
                c.Item().PaddingTop(4).Text("None selected").FontSize(7).FontColor("#64748B");
                return;
            }
            foreach (var f in items)
            {
                var badge = f.IsMajorFactor ? "[X] ((MAJOR))" : "[X]";
                c.Item().PaddingTop(2).Text($"{badge} {f.FactorCode} {f.OtherSpecify}").FontSize(7).Bold();
            }
        });
    }

    private sealed class SystemFallbackFontResolver : IFontResolver
    {
        public byte[]? GetFont(string faceName)
        {
            var fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            var candidate = Path.Combine(fontsDir, "arial.ttf");
            if (!File.Exists(candidate)) candidate = Path.Combine(fontsDir, "segoeui.ttf");
            return File.Exists(candidate) ? File.ReadAllBytes(candidate) : null;
        }
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) => new("Default");
    }
}