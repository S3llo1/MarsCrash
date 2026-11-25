using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// CR1 page 3: summary of persons, four blocks of particulars for fatally / seriously / slightly injured
/// passengers, pedestrians and bicyclists (two rows of left / right blocks), and seven lines for
/// passengers visibly not injured. Same grid as page 1; rows 0–60.
/// </summary>
internal static class Cr1Page3
{
    public const int InjuredPerPage = 4, UninjuredPerPage = 7;
    private const int LabelC0 = 19, LabelC1 = 31;

    public static void Draw(Cr1Sheet s, CrashReport report, IReadOnlyList<CrashPerson> injured, IReadOnlyList<CrashPerson> uninjured)
    {
        s.Body(60);
        s.Bar(-1, 0, 50);
        s.Text(Cr1Sheet.X(25.5), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2,
            "Please fill in all fields as neatly and as accurately as possible. This information is used to analyse crash data towards implementing measures to Save Lives on South African Roads",
            6.7, bold: true, align: XStringAlignment.Center);

        Summary(s, report);

        var letters = report.Vehicles.ToDictionary(v => v.Id, v => v.VehicleLetter);
        for (var block = 0; block < 2; block++)
        {
            var b = block == 0 ? 3 : 24;
            s.Panel(b, b + 20, LabelC0, LabelC1);
            Labels(s, b);
            Person(s, b, 0, injured.ElementAtOrDefault(block * 2), letters);
            Person(s, b, 32, injured.ElementAtOrDefault(block * 2 + 1), letters);
        }

        Uninjured(s, uninjured, letters);

        s.Bar(60, 0, 50);
        s.LabelCentre(60, 60, 0, 50, "PAGE 3", 7.4, bold: true);
    }

    private static void Summary(Cr1Sheet s, CrashReport report)
    {
        s.Bar(0, 0, 50);
        s.LabelCentre(0, 0, 0, 50, "SUMMARY OF PERSONS INVOLVED (including driver / bicyclist)", 7.6, bold: true);
        int Count(string code) => report.Persons.Count(p => p.InjurySeverityCode?.Trim() == code);
        s.Label(1, 9.0, "1. Number of fatalities", 6.9);
        s.Blocks(1, 21, 3, Count("1").ToString());
        s.Label(2, 9.0, "2. Number of persons seriously injured:", 6.9);
        s.Blocks(2, 21, 3, Count("2").ToString());
        s.Label(1, 26.2, "3. Number of persons slightly injured:", 6.9);
        s.Blocks(1, 38, 3, Count("3").ToString());
        s.Label(2, 26.2, "4. Number of persons visibly not injured:", 6.9);
        s.Blocks(2, 38, 3, Count("4").ToString());
    }

    private static void Labels(Cr1Sheet s, int b)
    {
        s.Bar(b, LabelC0, LabelC1);
        s.Rect(Cr1Sheet.X(LabelC0), Cr1Sheet.Y(b + 1) - 0.3, Cr1Sheet.X(LabelC1 + 1) - Cr1Sheet.X(LabelC0), 0.6, Cr1Sheet.Cream);
        s.Bar(b + 1, LabelC0, LabelC1);
        s.LabelCentre(b, b + 1, LabelC0, LabelC1, "PARTICULARS OF FATALITIES OR INJURED\nPASSENGERS, PEDESTRIANS OR BICYCLISTS", 7.4, bold: true);
        s.Bar(b + 2, LabelC0, LabelC1);
        s.LabelCentre(b + 2, b + 2, LabelC0, LabelC1, "If Passenger, seating position", 7.6, bold: true);

        (int R0, int R1, string Text)[] labels =
        [
            (b + 3, b + 3, "ID type / ID number / age"), (b + 4, b + 4, "Country of origin of ID"), (b + 5, b + 5, "Surname & Initials"),
            (b + 6, b + 7, "Home / Contact address"), (b + 8, b + 9, "Cell phone / other number"), (b + 10, b + 11, "Population Group"),
            (b + 12, b + 12, "Gender"), (b + 13, b + 13, "Severity of injury"), (b + 14, b + 15, "Ambulance service, driver,\nreference number & hospital"),
            (b + 16, b + 17, "Seatbelt (SB) / helmet (H) usage"), (b + 18, b + 18, "Child restraint used"),
            (b + 19, b + 19, "Liquor / Drug use suspected"), (b + 20, b + 20, "Liquor / Drug use: evidentiary tested"),
        ];
        foreach (var (r0, r1, text) in labels) s.LabelCentre(r0, r1, LabelC0, LabelC1, text);
        foreach (var r in new[] { 1, 2, 3, 4, 5, 7, 9, 11, 12, 13, 15, 17, 18, 19, 20 })
            s.RuleUnder(b + r, 0, 50);
    }

    private static void Person(Cr1Sheet s, int b, int L, CrashPerson? p, IReadOnlyDictionary<Guid, string> letters)
    {
        var right = L > 0;
        var isPassenger = p?.Role == PersonRole.Passenger;

        // Party: passenger number + vehicle, or pedestrian (P) / bicyclist (Q)
        double labelL = right ? 33.3 : 0.3, inVehL = right ? 43.8 : 10.5, numC = right ? 41 : 8, vehC = right ? 49 : 16;
        s.Label(b, labelL, "Passenger number (1, 2, etc.)", 6.8);
        s.Blocks(b, numC, 2, isPassenger ? p!.PartyCode : null);
        s.Label(b, inVehL, "in vehicle (A, B, etc.)", 6.8);
        s.Blocks(b, vehC, 2, isPassenger && p!.CrashVehicleId is Guid vid && letters.TryGetValue(vid, out var letter) ? letter : null);
        s.Label(b + 1, labelL + 2.2, "Pedestrian (P)", 6.8);
        s.Blocks(b + 1, numC, 2, p?.Role == PersonRole.Pedestrian ? p.PartyCode : null);
        s.Label(b + 1, inVehL + 1.6, "Bicyclist (Q)", 6.8);
        s.Blocks(b + 1, vehC, 2, p?.Role == PersonRole.Bicyclist ? p.PartyCode : null);

        var seat = isPassenger ? p!.SeatingPositionCode : null;
        s.Option(b + 2, L + 0, "1", "Front", seat == "1");
        s.Option(b + 2, L + 4, "2", "Rear", seat == "2");
        s.Option(b + 2, L + 8, "98", "Other", seat == "98");
        s.Option(b + 2, L + 12, "99", "Unknown", seat == "99");

        // ID type / ID number / age
        s.Blocks(b + 3, L + 0, 2, p?.Age?.ToString());
        s.Blocks(b + 3, L + 3, 2, IdTypeCode(p?.IdType));
        s.Glyph(b + 3, L + 5, "/");
        s.Blocks(b + 3, L + 6, 13, p?.IdNumber);

        s.Blocks(b + 4, L, 19, p?.CountryOfOrigin);
        s.Blocks(b + 5, L, 16, p?.Surname);
        s.Glyph(b + 5, L + 16, "/");
        s.Blocks(b + 5, L + 17, 2, p?.Initials);

        var addr = (p?.ResidentialAddress ?? "").Split('\n', 2);
        s.Blocks(b + 6, L, 19, addr.ElementAtOrDefault(0));
        s.Blocks(b + 7, L, 19, addr.ElementAtOrDefault(1)?.Replace('\n', ' '));

        Phone(s, b + 8, L, p?.CellPhone, null);
        Phone(s, b + 9, L, p?.OtherPhone, p?.OtherPhoneType);

        var pop = p?.PopulationGroupCode;
        s.Option(b + 10, L + 0, "1", "Black African", pop == "1");
        s.Option(b + 10, L + 7, "2", "Coloured", pop == "2");
        s.Option(b + 10, L + 13, "3", "Indian / Asian", pop == "3");
        s.Option(b + 11, L + 0, "4", "White", pop == "4");
        s.Option(b + 11, L + 7, "98", "Other", pop == "98");
        s.Option(b + 11, L + 13, "99", "Unknown", pop == "99");

        var g = p?.GenderCode;
        s.Option(b + 12, L + 0, "1", "Male", g == "1");
        s.Option(b + 12, L + 7, "2", "Female", g == "2");
        s.Option(b + 12, L + 13, "99", "Unknown", g == "99");

        var sev = p?.InjurySeverityCode;
        s.Option(b + 13, L + 0, "1", "Fatal", sev == "1");
        s.Option(b + 13, L + 4, "2", "Serious", sev == "2");
        s.Option(b + 13, L + 9, "3", "Slight", sev == "3");
        s.Option(b + 13, L + 14, "4", "No injury", sev == "4");

        var amb = (p?.AmbulanceAndHospital ?? "").Split('\n', 2);
        s.Blocks(b + 14, L, 19, amb.ElementAtOrDefault(0));
        s.Blocks(b + 15, L, 19, amb.ElementAtOrDefault(1)?.Replace('\n', ' '));

        var sb = p?.SeatbeltHelmetCode;
        s.Option(b + 16, L + 0, "1", "SB available used", sb == "1");
        s.Option(b + 16, L + 8, "2", "SB available not used", sb == "2");
        s.Option(b + 17, L + 0, "3", "H used", sb == "3");
        s.Option(b + 17, L + 8, "4", "H not used", sb == "4");
        s.Option(b + 17, L + 13, "99", "Unknown", sb == "99");

        // Child restraint and liquor / drug rows sit one column further left on the right-hand block.
        var C = right ? 31 : 0;
        var cr = p?.ChildRestraintCode;
        s.Option(b + 18, C + 0, "1", "Yes", cr == "1");
        s.Option(b + 18, C + 4, "2", "No", cr == "2");
        s.Option(b + 18, C + 7, "3", "Available not used", cr == "3");
        s.Option(b + 18, C + 15, "99", "Unknown", cr == "99");

        // Passengers, pedestrians and bicyclists answer one "Liquor / Drug" question, kept in the alcohol fields.
        var second = right ? 38 : 4;
        s.Option(b + 19, C + 0, "1", "Yes", p?.AlcoholSuspectedCode == "1");
        s.Option(b + 19, (right ? 0 : C) + second, "2", "No", p?.AlcoholSuspectedCode == "2");
        s.Option(b + 20, C + 0, "1", "Yes", p?.AlcoholTestCode == "1");
        s.Option(b + 20, (right ? 0 : C) + second, "2", "No", p?.AlcoholTestCode == "2");
    }

    private static void Uninjured(Cr1Sheet s, IReadOnlyList<CrashPerson> people, IReadOnlyDictionary<Guid, string> letters)
    {
        s.Bar(45, 0, 50);
        s.LabelCentre(45, 45, 0, 50, "PARTICULARS OF PASSENGERS VISIBLY NOT INJURED", 7.6, bold: true);

        for (var i = 0; i < UninjuredPerPage; i++)
        {
            var p = people.ElementAtOrDefault(i);
            int r1 = 46 + i * 2, r2 = r1 + 1;
            s.RuleUnder(r2, 0, 50, 0.5);

            s.Label(r1, 0.8, "Surname and initials", 6.8);
            s.Blocks(r1, 6, 28, p is null ? null : $"{p.Surname} {p.Initials}".Trim());
            s.Label(r1, 34.6, "Passenger number", 6.8);
            s.Blocks(r1, 40, 2, p?.PartyCode);
            s.Label(r1, 43.3, "in vehicle (A, B, C etc.)", 6.8);
            s.Blocks(r1, 49, 2, p?.CrashVehicleId is Guid vid && letters.TryGetValue(vid, out var l) ? l : null);

            s.Label(r2, 0.8, "ID number", 6.8);
            s.Blocks(r2, 5.3, 2, IdTypeCode(p?.IdType));
            s.Glyph(r2, 7.3, "/");
            s.Blocks(r2, 8.3, 13, p?.IdNumber);
            s.Label(r2, 22.0, "Telephone / Cellphone number", 6.8);
            var digits = new string((p?.CellPhone ?? "").Where(char.IsDigit).ToArray());
            s.Glyph(r2, 31, "(");
            s.Blocks(r2, 32, 3, digits.Length > 3 ? digits[..3] : digits);
            s.Glyph(r2, 35, ")");
            s.Blocks(r2, 36, 8, digits.Length > 3 ? digits[3..] : null);
            s.Glyph(r2, 44.4, "H", 6.8);
            s.Tick(r2, 45.4, p?.OtherPhoneType == "H");
            s.Glyph(r2, 48.4, "W", 6.8);
            s.Tick(r2, 49.4, p?.OtherPhoneType == "W");
        }
    }

    private static void Phone(Cr1Sheet s, int row, int L, string? number, string? type)
    {
        var digits = new string((number ?? "").Where(char.IsDigit).ToArray());
        s.Glyph(row, L + 0, "(");
        s.Blocks(row, L + 1, 3, digits.Length > 3 ? digits[..3] : digits);
        s.Glyph(row, L + 4, ")");
        s.Blocks(row, L + 5, 10, digits.Length > 3 ? digits[3..] : null);
        s.Glyph(row, L + 15, "H", 7.2);
        s.Tick(row, L + 16, type == "H");
        s.Glyph(row, L + 17, "W", 7.2);
        s.Tick(row, L + 18, type == "W");
    }

    internal static string? IdTypeCode(string? idType) => idType?.Trim().ToUpperInvariant() switch
    {
        null or "" => null,
        "SA ID" or "ID" or "RSA ID" => "ID",
        "PASSPORT" => "PP",
        var other => other.Length <= 2 ? other : other[..2],
    };
}
