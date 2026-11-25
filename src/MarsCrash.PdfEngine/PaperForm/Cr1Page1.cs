using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// CR1 page 1: header, crash location, drivers (left / right) and their vehicles.
/// Row and column numbers follow <see cref="Cr1Sheet"/>'s grid, measured from the blank form.
/// Person blocks: left = columns 0–18, labels = 19–31, right = 32–50.
/// </summary>
internal static class Cr1Page1
{
    private const int Left = 0, Right = 32, LabelC0 = 19, LabelC1 = 31;

    // Province row, in the order printed on the form
    private static readonly (string Code, string Name)[] Provinces =
        [("1", "EC"), ("2", "FS"), ("3", "GP"), ("4", "KZN"), ("5", "MP"), ("6", "NW"), ("7", "NC"), ("8", "LM"), ("9", "WC")];

    public static void Draw(Cr1Sheet s, CrashReport report, string provinceCode, int formNo, int formTotal,
        CrashPerson? driverA, CrashPerson? driverB, CrashVehicle? vehicleA, CrashVehicle? vehicleB, XImage? rtmcLogo, XImage? dotLogo)
    {
        var loc = report.Location;
        s.Body(58);

        // ── Instruction bar (row -1) ──
        s.Bar(-1, 0, 50);
        s.Text(Cr1Sheet.X(25.5), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2,
            "Please fill in all fields as neatly and as accurately as possible. This information is used to analyse crash data towards implementing measures to Save Lives on South African Roads",
            6.7, bold: true, align: XStringAlignment.Center);
        s.Text(Cr1Sheet.X(51) - 1.0, Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2, "CR1", 10, bold: true, align: XStringAlignment.Far, narrow: false);

        Header(s, loc, report, provinceCode, formNo, formTotal, rtmcLogo, dotLogo);
        Location(s, loc);

        // ── Drivers ──
        s.Panel(13, 43, LabelC0, LabelC1);
        PersonBar(s, 13, "PARTICULARS OF DRIVER:", driverA?.PartyCode, driverB?.PartyCode, "DRIVER / MOTORCYCLIST");
        DriverLabels(s);
        Driver(s, Left, driverA);
        Driver(s, Right, driverB);

        // ── Vehicles ──
        s.Panel(44, 57, LabelC0, LabelC1);
        PersonBar(s, 44, "DETAILS OF VEHICLE:", vehicleA?.VehicleLetter, vehicleB?.VehicleLetter, "VEHICLES");
        VehicleLabels(s);
        Vehicle(s, Left, vehicleA);
        Vehicle(s, Right, vehicleB);

        // ── Footer bar ──
        s.Bar(58, 0, 50);
        s.LabelCentre(58, 58, 0, 50, "PAGE 1", 7.4, bold: true);
    }

    // ───────────── Rows 0–3: references, date, time, province + brand block ─────────────
    private static void Header(Cr1Sheet s, CrashLocation? loc, CrashReport report, string provinceCode, int formNo, int formTotal, XImage? rtmcLogo, XImage? dotLogo)
    {
        // Row 0
        s.Label(0, 1.3, "SAPS area where crash occurred");
        s.Blocks(0, 9.2, 20, loc?.SapsArea);
        s.Label(0, 29.9, "Form");
        s.Blocks(0, 31.4, 2, (loc?.FormOfCurrent ?? formNo).ToString());
        s.Label(0, 33.5, "of");
        s.Blocks(0, 34.3, 2, (loc?.FormOfTotal ?? formTotal).ToString());

        // Row 1
        var cas = Split(loc?.CasNumber, '/', 3);
        s.Label(1, 1.0, "CAS No.");
        s.Blocks(1, 3, 4, cas[0]);
        s.Glyph(1, 7, "/");
        s.Blocks(1, 8, 2, cas[1]);
        s.Glyph(1, 10, "/");
        s.Blocks(1, 11, 4, cas[2]);
        s.Label(1, 16.6, "CR No.");
        s.Blocks(1, 18.2, 11, loc?.CrNumber);
        s.Label(1, 29.9, "No. of Appendices");
        s.Blocks(1, 34.3, 2, loc?.NoOfAppendices?.ToString());

        // Row 2 — the date and time blocks sit off the main grid on the paper
        s.Label(2, 0.4, "Incident Report No.");
        s.Blocks(2, 5.1, 10, loc?.IncidentReportNumber);
        s.Label(2, 16.1, "Crash Date (DD/MM/YYYY)");
        DateOnly? date = loc?.CrashDate;
        s.Blocks(2, 22.7, 2, date?.ToString("dd"));
        s.Glyph(2, 24.7, "/");
        s.Blocks(2, 25.7, 2, date?.ToString("MM"));
        s.Glyph(2, 27.7, "/");
        s.Blocks(2, 28.4, 4, date?.ToString("yyyy"));
        s.Label(2, 32.8, "Time of crash (24h)");
        TimeOnly? time = loc?.CrashTime;
        s.Blocks(2, 37.3, 2, time?.ToString("HH"));
        s.Glyph(2, 39.3, ":");
        s.Blocks(2, 40.2, 2, time?.ToString("mm"));
        s.Label(2, 43.6, "No of vehicles involved:", 6.9);
        s.Blocks(2, 49, 2, loc is null ? null : loc.NumberOfVehiclesInvolved.ToString());

        // Row 3 — province codes as printed: number, block, abbreviation
        s.Label(3, 0.6, "Capturing Number");
        s.Blocks(3, 5.1, 10, loc?.CapturingNumber);
        s.Label(3, 17.0, "Prov:");
        var code = provinceCode.Trim().ToUpperInvariant() is "LP" ? "LM" : provinceCode.Trim().ToUpperInvariant();
        double[] numberAt = [18.7, 21.7, 25.7, 28.6, 32.6, 36.5, 40.5, 44.5, 48.5];
        double[] nameAt = [20.8, 23.7, 27.7, 30.6, 34.5, 38.5, 42.5, 46.5, 50.4];
        var mid = Cr1Sheet.Y(3) + Cr1Sheet.RowH / 2;
        for (var i = 0; i < Provinces.Length; i++)
        {
            s.Text(Cr1Sheet.X(numberAt[i]), mid, Provinces[i].Code, 7.2, align: XStringAlignment.Center);
            s.Tick(3, numberAt[i] + 0.5, Provinces[i].Name == code);
            s.Text(Cr1Sheet.X(nameAt[i]), mid, Provinces[i].Name, 7.2, align: XStringAlignment.Center);
        }

        Brand(s, rtmcLogo, dotLogo);
    }

    /// <summary>Logos and title, right of rows 0–1, as printed (positions in mm from the scan).</summary>
    private static void Brand(Cr1Sheet s, XImage? rtmcLogo, XImage? dotLogo)
    {
        const double Pt = 72.0 / 25.4;
        s.Rect(Cr1Sheet.X(36.6), Cr1Sheet.Y(0) + 0.2, Cr1Sheet.X(51) - Cr1Sheet.X(36.6), Cr1Sheet.Y(2) - Cr1Sheet.Y(0) - 0.4, Cr1Sheet.LabelBg);

        // Road Traffic Management Corporation
        if (rtmcLogo is not null)
        {
            const double h = 6.6;
            var w = h * rtmcLogo.PixelWidth / rtmcLogo.PixelHeight;
            s.G.DrawImage(rtmcLogo, (156.8 - w / 2) * Pt, 11.6 * Pt, w * Pt, h * Pt);
        }

        // Department of Transport lockup (coat of arms + "transport"), official artwork from transport.gov.za;
        // spans x 161.3–180.9 mm and shares the RTMC logo's bottom line, as printed.
        if (dotLogo is not null)
        {
            const double w = 19.6;
            var h = w * dotLogo.PixelHeight / dotLogo.PixelWidth;
            s.G.DrawImage(dotLogo, 161.3 * Pt, (18.2 - h) * Pt, w * Pt, h * Pt);
        }

        // Title block, centred under each other
        const double cx = 194.8;
        s.Text(cx, 11.9, "Crash Report Form", 9.2, bold: true, align: XStringAlignment.Center);
        s.Text(cx, 15.1, "CR-Form", 9.2, bold: true, align: XStringAlignment.Center);
        s.Text(cx, 17.6, "CR1 (1) 2020/8.3", 5.4, align: XStringAlignment.Center);
    }

    // ───────────── Rows 4–12: crash location ─────────────
    private static void Location(Cr1Sheet s, CrashLocation? loc)
    {
        // Row 4
        s.Bar(4, 0, 6.8);
        s.Label(4, 1.0, "CRASH LOCATION", 7.8, bold: true);
        s.Label(4, 7.7, "Built-up area:");
        s.Option(4, 11, "1", "Yes", loc?.IsBuiltUpArea == true);
        s.Option(4, 14, "2", "No", loc is not null && !loc.IsBuiltUpArea);
        s.Label(4, 19.7, "Speed Limit on Road", 6.9);
        s.Blocks(4, 24.3, 3, loc?.SpeedLimitKmh?.ToString());
        s.Label(4, 27.4, "Km/h");
        s.Label(4, 29.6, "Road Number:", 6.9, bold: true);
        s.Blocks(4, 33.4, 4, loc?.RoadNumber);
        s.Label(4, 38.0, "(e.g., N1; P39/1)");
        s.Label(4, 43.5, "Km Marker No", 7.2, bold: true);
        s.Blocks(4, 47, 4, loc?.KmMarkerNumber);

        // Row 5
        s.Label(5, 0.7, "Street /Road Name", 7.0);
        s.Blocks(5, 5.15, 45, loc?.StreetOrRoadName);

        // Row 6
        s.Label(6, 0.9, "GPS reading:");
        s.Label(6, 4.8, "X Co-ordinate:");
        s.Blocks(6, 8.5, 19, loc?.GpsX?.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture));
        s.Bar(6, 27.2, 31.2);
        s.Label(6, 28.6, "Y Co-ordinate:");
        s.Blocks(6, 32.4, 18, loc?.GpsY?.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture));

        // Rows 7–12, town / city (left) and freeway / rural (right), each with a vertical caption strip
        VerticalCaption(s, 7, 10, 0, "TOWN/CITY");
        s.Rect(Cr1Sheet.X(25.15), Cr1Sheet.Y(6.6), Cr1Sheet.CellW * 0.95, Cr1Sheet.Y(10.9) - Cr1Sheet.Y(6.6), Cr1Sheet.Cream);
        VerticalCaption(s, 7, 10, 25.15, "FREEWAY / RURAL", 6.3);

        s.Label(7, 1.3, "At intersection with (Street / road name / road no)");
        s.Blocks(7, 13.3, 11, loc?.TownAtIntersection ?? loc?.IntersectionWith);
        s.Label(8, 1.0, "Or between (street / road name / road no.)");
        s.Blocks(8, 11.2, 13, loc?.TownOrBetween);
        s.Label(9, 2.3, "Suburb (if in city / town)");
        s.Blocks(9, 8.2, 16, loc?.Suburb);
        s.Label(10, 2.2, "City/Town name");
        s.Blocks(10, 6.1, 18, loc?.CityOrTown);
        s.Bar(11, 0, 24.1);
        s.Label(12, 1.0, "Between (city/ town)");
        s.Blocks(12, 6, 19, loc?.BetweenTowns);

        s.Label(7, 27.9, "At intersection with (Road number / name)", 6.6);
        s.Blocks(7, 37.0, 14, loc?.RuralAtIntersection);
        s.Label(8, 27.4, "Or approximately", 6.8);
        s.Blocks(8, 31.2, 3, loc?.RuralApproxKm?.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
        s.Label(8, 34.1, "km, measured in compass direction", 6.8);
        var dir = loc?.CompassDirection?.Trim().ToUpperInvariant();
        string[] compass = ["N", "S", "E", "W"];
        for (var i = 0; i < compass.Length; i++)
        {
            var c = 43 + i * 2;
            s.Glyph(8, c, compass[i], 7.2);
            s.Tick(8, c + 1.2, dir is not null && dir.Contains(compass[i]));
        }
        s.Label(9, 27.0, "From");
        s.Blocks(9, 28.2, 22, loc?.RuralFromPoint ?? loc?.RuralFromDescription);
        s.Text(Cr1Sheet.X(28.4), Cr1Sheet.Y(10) + 1.4,
            "(Describe fixed point e.g. town, river, bridge, culvert, intersecting street or road, on/off ramp of interchange, name of building/house,", 5.1);
        s.Text(Cr1Sheet.X(28.4), Cr1Sheet.Y(10) + 3.1, "pole number, etc.)", 5.1);
        s.Label(11, 28.4, "Information on kilometre marker: road no/section", 6.3);
        s.Blocks(11, 38.2, 9, loc?.RuralMarkerRoadSection);
        s.Label(11, 47.3, "km");
        s.Blocks(11, 48.1, 3, loc?.RuralMarkerKm);
        s.Label(12, 27.5, "and (next city / town)", 6.8);
        s.Blocks(12, 32.2, 18, loc?.RuralNextCityTown);
    }

    private static void VerticalCaption(Cr1Sheet s, int r0, int r1, double col, string text, double size = 7.2)
    {
        const double Pt = 72.0 / 25.4;
        var cx = Cr1Sheet.X(col) + Cr1Sheet.CellW * 0.45;
        var cy = (Cr1Sheet.Y(r0) + Cr1Sheet.Y(r1 + 1)) / 2;
        var state = s.G.Save();
        s.G.RotateAtTransform(-90, new XPoint(cx * Pt, cy * Pt));
        s.Text(cx, cy, text, size, bold: true, align: XStringAlignment.Center);
        s.G.Restore(state);
    }

    // ───────────── Person / vehicle blocks ─────────────
    private static void PersonBar(Cr1Sheet s, int row, string title, string? letterA, string? letterB, string centre)
    {
        foreach (var (c0, letter) in new[] { (Left, letterA), (Right, letterB) })
        {
            s.Bar(row, c0, c0 + 12.9);
            s.Text(Cr1Sheet.X(c0 + 7.1), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, title, 7.4, bold: true, align: XStringAlignment.Center);
            s.Blocks(row, c0 + 14.15, 1, letter);
            s.Label(row, c0 + 15.6, "(A,B,C etc.)", 7.6, bold: true);
        }
        s.Bar(row, LabelC0, LabelC1);
        s.LabelCentre(row, row, LabelC0, LabelC1, centre, 7.8, bold: true);
    }

    private static void DriverLabels(Cr1Sheet s)
    {
        (int R0, int R1, string Text)[] labels =
        [
            (14, 14, "ID type / ID number / age"), (15, 15, "Country of origin of ID"),
            (16, 16, "Driver / Motorcyclist nationality"), (17, 17, "Surname"), (18, 18, "Full names"),
            (19, 20, "Residential / home address"), (21, 22, "Cell phone / other number"),
            (23, 24, "Work / contact address"), (25, 26, "Population Group"), (27, 27, "Gender"),
            (28, 29, "Driving / Learner Licence\nnumber & date of issue"), (30, 31, "Driving / Learner Licence\ncode"),
            (32, 32, "PrPD Code"), (34, 34, "Severity of injury"),
            (35, 36, "Tending ambulance service, driver,\nreference number & hospital"),
            (37, 38, "Seatbelt (SB) / Helmet (H) usage"), (39, 39, "Alcohol use suspected"), (40, 40, "Alcohol test"),
            (41, 41, "Drug use suspected"), (42, 42, "Drug test"), (43, 43, "Any passengers / pedestrian"),
        ];
        foreach (var (r0, r1, text) in labels) s.LabelCentre(r0, r1, LabelC0, LabelC1, text);
        foreach (var r in new[] { 14, 15, 16, 17, 18, 20, 22, 24, 26, 27, 29, 31, 33, 34, 36, 38, 39, 40, 41, 42 })
            s.RuleUnder(r, 0, 50);
    }

    private static void Driver(Cr1Sheet s, int L, CrashPerson? p)
    {
        var lic = p?.DriverLicence;

        // ID type / ID number / age
        s.Blocks(14, L + 0, 2, IdTypeCode(p?.IdType));
        s.Glyph(14, L + 2, "/");
        s.Blocks(14, L + 3, 13, p?.IdNumber);
        s.Glyph(14, L + 16, "/");
        s.Blocks(14, L + 17, 2, p?.Age?.ToString());

        s.Blocks(15, L, 19, p?.CountryOfOrigin);
        s.Blocks(16, L, 19, p?.Nationality);
        s.Blocks(17, L, 19, p?.Surname);
        s.Blocks(18, L, 19, p?.FullNames);
        TwoLines(s, 19, L, p?.ResidentialAddress);

        Phone(s, 21, L, p?.CellPhone, null);
        Phone(s, 22, L, p?.OtherPhone, p?.OtherPhoneType);

        TwoLines(s, 23, L, p?.WorkAddress);

        var pop = p?.PopulationGroupCode;
        s.Option(25, L + 0, "1", "Black African", pop == "1");
        s.Option(25, L + 7, "2", "Coloured", pop == "2");
        s.Option(25, L + 13, "3", "Indian / Asian", pop == "3");
        s.Option(26, L + 0, "4", "White", pop == "4");
        s.Option(26, L + 7, "98", "Other", pop == "98");
        s.Option(26, L + 13, "99", "Unknown", pop == "99");

        var gender = p?.GenderCode;
        s.Option(27, L + 0, "1", "Male", gender == "1");
        s.Option(27, L + 7, "2", "Female", gender == "2");
        s.Option(27, L + 13, "99", "Unknown", gender == "99");

        // Licence type, number and date of issue
        var type = lic?.LicenceType;
        s.Option(28, L + 0, "1", "DL", type == DriverLicenceType.Dl);
        s.Option(28, L + 4, "2", "LL", type == DriverLicenceType.Ll);
        s.Blocks(28, L + 7.2, 12, lic?.LicenceNumber);
        s.Option(29, L + 0, "9", "None", type == DriverLicenceType.None);
        s.Label(29, L + 6.1, "Date of issue");
        DateBlocks(s, 29, L + 9.2, lic?.IssueDate);

        // Licence code
        var code = lic?.LicenceCode?.Trim().ToUpperInvariant();
        (string Code, double Col)[] codes = [("A1", 1), ("A", 3), ("B", 5), ("EB", 8), ("C1", 10), ("C", 12), ("EC1", 15), ("EC", 17)];
        foreach (var (c, col) in codes)
        {
            s.Text(Cr1Sheet.X(L + col + 1) - 0.6, Cr1Sheet.Y(30) + Cr1Sheet.RowH / 2, c, 7.2, align: XStringAlignment.Far);
            s.Tick(30, L + col + 1, code == c);
        }
        s.Label(31, L + 2.5, "Other (specify)");
        s.Blocks(31, L + 6.0, 13, lic?.LicenceCodeOther);

        // PrDP
        var prdp = lic?.PrPdCode;
        s.Option(32, L + 0, "1", "Passengers", prdp == "1");
        s.Option(32, L + 6, "2", "Goods", prdp == "2");
        s.Option(32, L + 11, "3", "Dangerous Goods", prdp == "3");
        s.Label(33, L + 1.1, "Expiry Date");
        DateBlocks(s, 33, L + 4, lic?.PrPdExpiryDate);

        var sev = p?.InjurySeverityCode;
        s.Option(34, L + 0, "1", "Fatal", sev == "1");
        s.Option(34, L + 4, "2", "Serious", sev == "2");
        s.Option(34, L + 9, "3", "Slight", sev == "3");
        s.Option(34, L + 14, "4", "No injury", sev == "4");

        TwoLines(s, 35, L, p?.AmbulanceAndHospital);

        var sb = p?.SeatbeltHelmetCode;
        s.Option(37, L + 0, "1", "SB available used", sb == "1");
        s.Option(37, L + 8, "2", "SB available not used", sb == "2");
        s.Option(38, L + 0, "3", "H used", sb == "3");
        s.Option(38, L + 8, "4", "H not used", sb == "4");
        s.Option(38, L + 13, "99", "Unknown", sb == "99");

        YesNoUnknown(s, 39, L, p?.AlcoholSuspectedCode);
        TestOutcome(s, 40, L, p?.AlcoholTestCode);
        YesNoUnknown(s, 41, L, p?.DrugSuspectedCode);
        TestOutcome(s, 42, L, p?.DrugTestCode);

        var any = p?.AnyPassengersOrPedestrians;
        s.Label(43, L + 2.3, "No");
        s.Tick(43, L + 4.5, any == false);
        s.Label(43, L + 6.2, "Yes");
        s.Tick(43, L + 7.25, any == true);
        s.Label(43, L + 8.3, "(indicate particulars on page 3)");
    }

    private static void VehicleLabels(Cr1Sheet s)
    {
        (int R0, int R1, string Text)[] labels =
        [
            (45, 45, "Country of Vehicle's registration"), (46, 46, "Vehicle licence & Disc number"),
            (47, 47, "Colour & Make (E.g. Isuzu)"), (48, 48, "Model (e.g. KB 250 D/C)"), (49, 49, "VIN number"),
            (50, 50, "Trailer vehicle licence number/s"), (51, 52, "Vehicle special function"),
            (53, 53, "Carried passengers for reward?"), (54, 54, "Driver license type fitting for vehicle"),
            (55, 55, "Private/Business use?"), (56, 57, "Breakdown company, telephone number &\nDriver"),
        ];
        foreach (var (r0, r1, text) in labels) s.LabelCentre(r0, r1, LabelC0, LabelC1, text);
        foreach (var r in new[] { 45, 46, 47, 48, 49, 50, 52, 53, 54, 55 })
            s.RuleUnder(r, 0, 50);
    }

    private static void Vehicle(Cr1Sheet s, int L, CrashVehicle? v)
    {
        var reg = v?.RegistrationCountryCode;
        s.Option(45, L + 0, "1", "RSA", reg == "1");
        s.Option(45, L + 4, "2", "Other", reg == "2");
        s.Blocks(45, L + 9, 10, v?.RegistrationCountryOther);
        s.Cue(45, L + 8.2);

        var disc = Split(v?.LicenceAndDiscNumber, '&', 2);
        s.Blocks(46, L, 8, disc[0]);
        s.Glyph(46, L + 8, "&");
        s.Blocks(46, L + 9, 10, disc[1]);

        var make = Split(v?.ColourAndMake, '&', 2);
        s.Blocks(47, L, 9, make[0]);
        s.Glyph(47, L + 9, "&");
        s.Blocks(47, L + 10, 9, make[1]);

        s.Blocks(48, L, 19, v?.Model);
        s.Blocks(49, L, 19, v?.VinNumber);

        var trailer = Split(v?.TrailerLicenceNumbers, '&', 2);
        s.Blocks(50, L, 9, trailer[0]);
        s.Glyph(50, L + 9, "&");
        s.Blocks(50, L + 10, 9, trailer[1]);

        var fn = v?.SpecialFunctionCode;
        s.Option(51, L + 0, "1", "None", fn == "1");
        s.Option(51, L + 4, "2", "Taxi", fn == "2");
        s.Option(51, L + 8, "3", "Bus", fn == "3");
        s.Option(51, L + 12, "4", "Police", fn == "4");
        s.Option(51, L + 16, "5", "Military", fn == "5", 6.8);
        s.Option(52, L + 0, "6", "EMS", fn == "6");
        s.Option(52, L + 4, "99", "Unknown", fn == "99");
        s.Option(52, L + 9, "98", "Other", fn == "98");
        s.WriteIn(52, L + 13.25, L + 20.1, v?.SpecialFunctionOther);
        s.Cue(52, L + 13.35);

        var reward = v?.CarriedPassengersForRewardCode;
        s.Option(53, L + 0, "1", "Yes", reward == "1");
        s.Option(53, L + 7, "2", "No", reward == "2");
        s.Option(53, L + 13, "99", "Unknown", reward == "99");

        var fits = v?.DriverLicenceFitsVehicleCode;
        s.Option(54, L + 0, "1", "Yes", fits == "1");
        s.Option(54, L + 7, "2", "No", fits == "2");
        s.Option(54, L + 12, "99", "Unknown", fits == "99");

        var use = v?.PrivateOrBusinessUseCode;
        s.Option(55, L + 0, "1", "Private", use == "1");
        s.Option(55, L + 6, "2", "Business", use == "2");
        s.Option(55, L + 12, "99", "Unknown", use == "99");

        TwoLines(s, 56, L, v?.BreakdownCompanyDetails);
    }

    // ───────────── Helpers ─────────────
    private static void YesNoUnknown(Cr1Sheet s, int row, int L, string? value)
    {
        s.Option(row, L + 0, "1", "Yes", value == "1");
        s.Option(row, L + 4, "2", "No", value == "2");
        s.Option(row, L + 8, "99", "Unknown", value == "99");
    }

    private static void TestOutcome(Cr1Sheet s, int row, int L, string? value)
    {
        s.Option(row, L + 0, "1", "Test given", value == "1");
        s.Option(row, L + 6, "2", "Test not given", value == "2");
        s.Option(row, L + 13, "3", "Test refused", value == "3");
    }

    private static void Phone(Cr1Sheet s, int row, int L, string? number, string? type)
    {
        var digits = new string((number ?? "").Where(char.IsDigit).ToArray());
        var area = digits.Length > 3 ? digits[..3] : digits;
        var rest = digits.Length > 3 ? digits[3..] : "";
        s.Glyph(row, L + 0, "(");
        s.Blocks(row, L + 1, 3, area);
        s.Glyph(row, L + 4, ")");
        s.Blocks(row, L + 5, 10, rest);
        s.Glyph(row, L + 15, "H", 7.2);
        s.Tick(row, L + 16, type == "H");
        s.Glyph(row, L + 17, "W", 7.2);
        s.Tick(row, L + 18, type == "W");
    }

    private static void TwoLines(Cr1Sheet s, int row, int L, string? value)
    {
        var lines = (value ?? "").Split('\n', 2);
        s.Blocks(row, L, 19, lines.ElementAtOrDefault(0));
        s.Blocks(row + 1, L, 19, lines.ElementAtOrDefault(1)?.Replace('\n', ' '));
    }

    private static void DateBlocks(Cr1Sheet s, int row, double col, DateOnly? date)
    {
        s.Blocks(row, col, 2, date?.ToString("dd"));
        s.Glyph(row, col + 2, "/");
        s.Blocks(row, col + 3, 2, date?.ToString("MM"));
        s.Glyph(row, col + 5, "/");
        s.Blocks(row, col + 6, 4, date?.ToString("yyyy"));
    }

    /// <summary>The ID type block takes the printed abbreviation of the type captured on screen.</summary>
    private static string? IdTypeCode(string? idType) => idType?.Trim().ToUpperInvariant() switch
    {
        null or "" => null,
        "SA ID" or "ID" or "RSA ID" => "ID",
        "PASSPORT" => "PP",
        var other => other.Length <= 2 ? other : other[..2],
    };

    private static string?[] Split(string? value, char sep, int parts)
    {
        var result = new string?[parts];
        if (string.IsNullOrWhiteSpace(value)) return result;
        var bits = value.Split(sep, parts);
        for (var i = 0; i < bits.Length; i++) result[i] = bits[i].Trim();
        return result;
    }
}
