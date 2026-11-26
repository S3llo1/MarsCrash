using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// CR1 page 4: pedestrians and bicyclists, pedestrian manoeuvre, dangerous goods, special observations,
/// alleged contributory factors, independent witnesses and the official-use block.
/// Positions are row centres measured from the blank form (rows here are not all on the page 1 grid).
/// </summary>
internal static class Cr1Page4
{
    private const double LeftEnd = 24.9, RightStart = 25.4, End = 51;

    public sealed record Sheet(
        CrashPerson? Pedestrian,
        CrashVehicle? DangerousGoodsVehicle,
        CrashVehicle? ObservationLeft,
        CrashVehicle? ObservationRight,
        CrashWitness? WitnessLeft,
        CrashWitness? WitnessRight,
        bool IsFirst);

    /// <summary>Row top for an item centred on <paramref name="centre"/>.</summary>
    private static double R(double centre) => centre - 0.5;

    public static void Draw(Cr1Sheet s, CrashReport report, Sheet sheet, XImage? inspectedSignature, XImage? completedSignature)
    {
        s.Body(59);
        s.Bar(-1, 0, 50);
        s.Text(Cr1Sheet.X(25.5), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2,
            "Please fill in all fields as neatly and as accurately as possible. This information is used to analyse crash data towards implementing measures to Save Lives on South African Roads",
            6.7, bold: true, align: XStringAlignment.Center);

        // Panel divider for the top half
        s.Rect(Cr1Sheet.X(LeftEnd), Cr1Sheet.Y(0), Cr1Sheet.X(RightStart) - Cr1Sheet.X(LeftEnd), Cr1Sheet.Y(19.5) - Cr1Sheet.Y(0), Cr1Sheet.Frame);

        Pedestrian(s, sheet.Pedestrian);
        PedestrianManoeuvre(s, sheet.Pedestrian);
        DangerousGoods(s, sheet.DangerousGoodsVehicle);
        Observations(s, 0, sheet.ObservationLeft);
        Observations(s, RightStart + 0.2, sheet.ObservationRight);
        Factors(s, sheet.IsFirst ? report.ContributoryFactors : []);
        Witnesses(s, sheet.WitnessLeft, sheet.WitnessRight);
        Official(s, sheet.IsFirst ? report : null, inspectedSignature, completedSignature);

        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(R(59.4)) + 0.25, Cr1Sheet.X(End) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.5, Cr1Sheet.Cream);
        s.Centre(59.4, 0, End, "PAGE 4", 7.4, bold: true);
    }

    // ───────────── Pedestrians and bicyclists (left, rows 0–14) ─────────────
    private static void Pedestrian(Cr1Sheet s, CrashPerson? p)
    {
        var d = p?.PedestrianDetails;
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(R(0.8)) + 0.2, Cr1Sheet.X(LeftEnd) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Label(R(0.8), 0.6, "PEDESTRIANS AND BICYCLISTS (P or Q):", 7.6, bold: true);
        s.Label(R(0.8), 17.0, "Person Reference", 7.4, bold: true);
        s.Blocks(R(0.8), 23.0, 1, p?.PartyCode);

        Heading(s, 2.0, "Position");
        var pos = d?.PositionCode;
        s.Option(R(3.0), 0, "1", "Roadway", pos == "1");
        s.Option(R(3.0), 7, "2", "\"Sidewalk/Verge\"", pos == "2");
        s.Option(R(3.0), 13.5, "3", "Shoulder of road", pos == "3");
        s.Option(R(3.0), 20.0, "4", "Median", pos == "4");

        Heading(s, 4.1, "Location");
        var loc = d?.LocationCode;
        s.Option(R(5.0), 0, "1", "Within marked crossing", loc == "1");
        s.Option(R(5.0), 9.6, "2", "Within 50m of crossing", loc == "2");
        s.Option(R(5.0), 17.8, "3", "Not at crossing", loc == "3");

        Heading(s, 6.2, "Manoeuvre");
        var man = d?.ManoeuvreCode;
        s.Option(R(7.05), 0, "1", "Facing traffic", man == "1");
        s.Option(R(7.05), 7, "2", "Back to traffic", man == "2");
        s.Option(R(7.05), 15.6, "3", "Crossing road", man == "3");

        Heading(s, 8.25, "Pedestrian action");
        var act = d?.ActionCode;
        s.Option(R(9.25), 0, "1", "Walking", act == "1");
        s.Option(R(9.25), 6.2, "2", "Running", act == "2");
        s.Option(R(9.25), 12.6, "3", "Standing", act == "3");
        s.Option(R(9.25), 18.6, "4", "Playing", act == "4");
        s.Option(R(10.35), 0, "5", "Sitting", act == "5");
        s.Option(R(10.35), 6.2, "6", "Lying down", act == "6");
        s.Option(R(10.35), 12.6, "7", "Working", act == "7");
        s.Option(R(10.35), 18.2, "98", "Other", act == "98");

        Heading(s, 11.5, "Colour of clothing");
        var col = d?.ClothingColourCode;
        s.Option(R(12.5), 0, "1", "Light", col == "1");
        s.Option(R(12.5), 6.2, "2", "Dark", col == "2");
        s.Option(R(12.5), 12.6, "3", "Light & Dark", col == "3");
        s.Option(R(12.5), 18.6, "4", "Reflective", col == "4");
        s.Option(R(13.6), 0, "98", "Other", col == "98");
        s.Label(R(13.6), 5.9, "(Specify)", 7.0);
        var specify = string.Join(" / ", new[] { d?.ActionOther, d?.ClothingOther }.Where(x => !string.IsNullOrWhiteSpace(x)));
        s.Blocks(R(13.6), 8.6, 16, specify.Length == 0 ? null : specify);
    }

    private static void Heading(Cr1Sheet s, double centre, string text) => s.Label(R(centre), 0.1, text, 7.6, bold: true);

    // ───────────── Pedestrian manoeuvre, dangerous goods (right, rows 0–14) ─────────────
    private static void PedestrianManoeuvre(Cr1Sheet s, CrashPerson? p)
    {
        var pm = p?.PedestrianDetails?.PedestrianManoeuvreCode;
        s.Rect(Cr1Sheet.X(RightStart), Cr1Sheet.Y(0) + 0.2, Cr1Sheet.X(End) - Cr1Sheet.X(RightStart), 1.6 * Cr1Sheet.RowH, Cr1Sheet.Cream);
        s.Centre(0.62, RightStart, End, "PEDESTRIAN MANOEUVRE", 7.6, bold: true);
        s.Centre(1.15, RightStart, End, "Indicate the pedestrian manoeuvre in the blocks", 5.8);
        s.Option(R(2.0), 25.5, "1", "Crossing on pedestrian crossing", pm == "1");
        s.Option(R(3.0), 25.5, "2", "Crossing not on pedestrian crossing", pm == "2");
        s.Option(R(4.05), 25.5, "3", "Walking on carriageway", pm == "3");
        s.Option(R(2.0), 39.8, "4", "Standing on carriageway", pm == "4");
        s.Option(R(3.0), 39.8, "98", "Other", pm == "98");
        s.Option(R(4.05), 39.8, "99", "Unknown", pm == "99");
    }

    private static void DangerousGoods(Cr1Sheet s, CrashVehicle? v)
    {
        var dg = v?.DangerousGoods;
        s.Rect(Cr1Sheet.X(RightStart), Cr1Sheet.Y(R(5.0)) + 0.2, Cr1Sheet.X(End) - Cr1Sheet.X(RightStart), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Label(R(5.0), 25.6, "DANGEROUS GOODS ONLY:", 7.6, bold: true);
        s.Label(R(5.0), 41.8, "Vehicle Reference", 7.4, bold: true);
        s.Blocks(R(5.0), 49.0, 1, v?.VehicleLetter);

        YesNoUnknown(s, 6.0, "Dangerous goods carried", dg?.DangerousGoodsCarriedCode);
        YesNoUnknown(s, 7.0, "Spillage observed", dg?.SpillageObservedCode);
        YesNoUnknown(s, 8.1, "Vapour / gas emission observed", dg?.VapourObservedCode);

        // Placard: hazard diamond above "UN No"
        double x0 = Cr1Sheet.X(25.6), y0 = Cr1Sheet.Y(R(9.0)), w = Cr1Sheet.X(30.6) - x0, h = Cr1Sheet.Y(R(11.4)) + Cr1Sheet.RowH * 0.9 - y0;
        s.Rect(x0, y0, w, h, Cr1Sheet.Ink);
        s.Rect(x0 + 0.2, y0 + 0.2, w - 0.4, h - 0.4, XColors.White);
        s.Line(x0, y0 + h - 3.0, x0 + w, y0 + h - 3.0, Cr1Sheet.Ink, 0.2);
        double cx = x0 + w / 2, cy = y0 + (h - 3.0) / 2, rx = 4.2, ry = (h - 3.0) / 2 - 0.6;
        s.Line(cx, cy - ry, cx + rx, cy, Cr1Sheet.Ink, 0.25); s.Line(cx + rx, cy, cx, cy + ry, Cr1Sheet.Ink, 0.25);
        s.Line(cx, cy + ry, cx - rx, cy, Cr1Sheet.Ink, 0.25); s.Line(cx - rx, cy, cx, cy - ry, Cr1Sheet.Ink, 0.25);
        s.Text(x0 + 0.5, y0 + h - 1.5, "UN No", 6.6);

        s.Centre(9.2, 32.0, 41.0, "Dangerous goods placard", 7.0);
        s.Centre(9.8, 32.0, 41.0, "displayed on vehicle:", 7.0);
        s.Option(R(9.5), 40.4, "1", "Yes", dg?.PlacardDisplayedCode == "1");
        s.Option(R(9.5), 44.2, "2", "", dg?.PlacardDisplayedCode == "2");
        s.Label(R(9.5), 46.3, "No", 7.0);

        s.Label(R(11.4), 32.0, "UN Number:", 7.0);
        s.Blocks(R(11.4), 36.0, 15, dg?.UnNumber);
        s.Label(R(12.5), 25.6, "Company name", 7.0);
        s.Blocks(R(12.5), 31.0, 20, dg?.CompanyName);
        s.Label(R(13.6), 25.6, "Which emergency services were activated?", 6.9);
        s.Blocks(R(13.6), 37.0, 14, dg?.EmergencyServicesActivated);
    }

    private static void YesNoUnknown(Cr1Sheet s, double centre, string label, string? value)
    {
        s.Label(R(centre), 25.6, label, 7.0);
        s.Option(R(centre), 36.9, "1", "Yes", value == "1");
        s.Option(R(centre), 40.4, "2", "No", value == "2");
        s.Option(R(centre), 44.0, "99", "Unknown", value == "99");
    }

    // ───────────── Special observations (rows 14.6–19.1, left and right) ─────────────
    private static void Observations(Cr1Sheet s, double L, CrashVehicle? v)
    {
        var c1 = L == 0 ? LeftEnd : End;
        s.Rect(Cr1Sheet.X(L), Cr1Sheet.Y(R(14.6)) + 0.2, Cr1Sheet.X(c1) - Cr1Sheet.X(L), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Label(R(14.6), L + 0.2, "SPECIAL OBSERVATIONS:", 7.6, bold: true);
        s.Label(R(14.6), L + 17.0, "Vehicle Reference", 7.4, bold: true);
        s.Blocks(R(14.6), L + 23.0, 1, v?.VehicleLetter);
        s.Label(R(15.7), L + 0.2, "(Please add descriptors on additional page for other vehicles)", 5.9, bold: true);

        s.Label(R(16.8), L + 0.2, "Tyre appears to have burst", 6.8);
        var tyre = v?.TyreBurstObservedCode;
        s.Option(R(16.8), L + 10.6, "1", "Yes", tyre == "1");
        s.Option(R(16.8), L + 14.2, "2", "No", tyre == "2");
        s.Option(R(16.8), L + 18.0, "99", "Unknown", tyre == "99");

        s.Label(R(17.9), L + 0.2, "Vehicle Lights", 6.8);
        var lights = v?.VehicleLightsConditionCode;
        s.Option(R(17.9), L + 5.6, "1", "Good", lights == "1");
        s.Option(R(17.9), L + 9.4, "2", "Faulty / not visible", lights == "2");
        s.Option(R(17.9), L + 18.0, "99", "Unknown", lights == "99");

        s.Label(R(19.05), L + 0.2, "Other / Comment", 6.8);
        s.Blocks(R(19.05), L + 5.0, 19, v?.SpecialObservationComment);
    }

    // ───────────── Alleged contributory factors (rows 20–37.7) ─────────────
    private static readonly (ContributoryFactorCategory Cat, double Col, (string Code, string Label)[] Items)[] FactorColumns =
    [
        (ContributoryFactorCategory.Human, 1.0,
        [
            ("CELL_PHONE_USAGE", "Cell phone holding / usage"), ("DISREGARD_RED_TRAFFIC_LIGHT", "Disregard for red traffic lights"),
            ("DISREGARD_STOP_SIGN", "Disregard for stop sign"), ("DISREGARD_YIELD_SIGN", "Disregard for yield sign"),
            ("FATIGUE_SLEEP", "Fatigue: driver falling asleep"), ("FOLLOWED_TOO_CLOSELY", "Followed vehicle too closely"),
            ("HIT_AND_RUN", "Hit and run"), ("JAY_WALKING", "Jay-walking pedestrian"),
            ("OVERTOOK_ONCOMING", "Overtook in face of oncoming traffic"), ("OVERTOOK_BARRIER_LINE", "Overtook across barrier line"),
            ("SPEED_TOO_HIGH", "Speed too high for circumstances"), ("TURNED_IN_FRONT", "Turned in front of oncoming traffic"),
            ("U_TURN", "U-turn"), ("HUMAN_OTHER", "Other:"),
        ]),
        (ContributoryFactorCategory.Vehicle, 17.3,
        [
            ("BICYCLE_NO_REAR_REFLECTORS", "Bicycle no rear reflectors"), ("BICYCLE_NO_HEAD_LAMP", "Bicycle no head lamp"),
            ("BRAKES_FAULTY", "Brakes faulty"), ("BRAKE_LIGHTS_DIRTY", "Brakes: lights dirty"), ("CHEVRONS_DIRTY", "Chevrons: dirty"),
            ("CHEVRONS_NO_REFLECTIVE", "Chevrons: no reflective stripes"), ("HEADLIGHTS_BLINDING", "Headlights blinding"),
            ("HEADLIGHTS_FAULTY", "Headlights faulty"), ("HEADLIGHTS_NOT_ON", "Headlights not switched on"),
            ("OVERLOAD_CARGO", "Overload Cargo"), ("OVERLOAD_PASSENGERS", "Overload: passengers"), ("STEERING_FAULTY", "Steering: faulty"),
            ("TYRES_BURST", "Tyres: burst prior to accident"), ("TYRES_SMOOTH", "Tyres: smooth"), ("VEHICLE_OTHER", "Other:"),
        ]),
        (ContributoryFactorCategory.RoadEnvironmental, 33.4,
        [
            ("ANIMALS_STRAY", "Animals: stray / wild"), ("BLIND_CORNER", "Blind corner"), ("BLIND_RISE", "Blind rise"),
            ("LIGHTING_POOR", "Lighting: poor"), ("ROAD_MARKINGS_POOR", "Road markings poor / inadequate / none"),
            ("TRAFFIC_LANE_NARROW", "Road traffic lane narrow"), ("ROAD_SIGNS_POOR", "Road signs poor / inadequate / none"),
            ("ROAD_SURFACE_POOR", "Road surface poor"), ("ROAD_SURFACE_WET", "Road surface wet / slippery"), ("ROAD_WORKS", "Road works"),
            ("SHARP_BEND", "Sharp bend"), ("TRAFFIC_LIGHTS_DEFECTIVE", "Traffic lights defective"), ("VISIBILITY_POOR", "Visibility poor"),
            ("VISIBILITY_SMOKE_FOG_RAIN", "Visibility smoke / fog / rain / etc."), ("ROAD_OTHER", "Other:"),
        ]),
    ];

    private static void Factors(Cr1Sheet s, IEnumerable<CrashContributoryFactor> selected)
    {
        var chosen = selected.ToList();
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(19.62), Cr1Sheet.X(End) - Cr1Sheet.X(0), 1.35 * Cr1Sheet.RowH, Cr1Sheet.Cream);
        s.Centre(20.0, 0, End, "ALLEGED CONTRIBUTORY FACTORS", 7.6, bold: true);
        s.Centre(20.6, 0, End, "(Please indicate all Contributory Factors with and X in the box and encircle the box of the ONE Major Contributory Factor)", 7.2, bold: true);

        string[] heads = ["HUMAN FACTORS", "VEHICLE FACTORS", "ROAD & ENVIRONMENTAL FACTORS"];
        for (var c = 0; c < FactorColumns.Length; c++)
        {
            var (cat, col, items) = FactorColumns[c];
            var c1 = c == 2 ? End : FactorColumns[c + 1].Col - 0.8;
            s.Rect(Cr1Sheet.X(col - 0.6), Cr1Sheet.Y(R(22.3)) + 0.2, Cr1Sheet.X(c1) - Cr1Sheet.X(col - 0.6), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
            s.Centre(22.3, col - 0.6, c1, heads[c], 7.4, bold: true);

            for (var i = 0; i < items.Length; i++)
            {
                var (code, label) = items[i];
                var row = R(23.5 + i * 1.015);
                var hit = chosen.FirstOrDefault(f => f.Category == cat && string.Equals(f.FactorCode, code, StringComparison.OrdinalIgnoreCase));
                s.Tick(row, col, hit is not null);
                if (hit?.IsMajorFactor == true) Encircle(s, row, col);
                s.Label(row, col + 1.3, label, 6.6);
                if (label == "Other:")
                    s.WriteIn(row, col + 3.2, c1 - 0.2, hit?.OtherSpecify);
            }
        }
    }

    /// <summary>The ONE major factor: its box is encircled, as the form asks.</summary>
    private static void Encircle(Cr1Sheet s, double row, double col)
    {
        const double Pt = 72.0 / 25.4;
        var cx = Cr1Sheet.X(col) + Cr1Sheet.CellW / 2;
        var cy = Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2;
        s.G.DrawEllipse(new XPen(Cr1Sheet.Fill, 0.35 * Pt), (cx - 3.0) * Pt, (cy - 2.6) * Pt, 6.0 * Pt, 5.2 * Pt);
    }

    // ───────────── Independent witnesses (rows 38.7–45.8) ─────────────
    private static void Witnesses(Cr1Sheet s, CrashWitness? left, CrashWitness? right)
    {
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(R(38.7)) + 0.2, Cr1Sheet.X(End) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(38.7, 0, End, "INDEPENDENT WITNESS / WITNESSES", 7.6, bold: true);
        s.Rect(Cr1Sheet.X(19.6), Cr1Sheet.Y(R(39.8)), Cr1Sheet.X(30.9) - Cr1Sheet.X(19.6), Cr1Sheet.Y(R(45.8)) + Cr1Sheet.RowH - Cr1Sheet.Y(R(39.8)), Cr1Sheet.LabelBg);
        s.Centre(39.8, 19.6, 30.9, "Surname & initials", 7.0);
        s.Centre(40.8, 19.6, 30.9, "ID type / ID number", 7.0);
        s.Centre(42.4, 19.6, 30.9, "Work / Contact", 7.0);
        s.Centre(43.2, 19.6, 30.9, "address", 7.0);
        s.Centre(45.3, 19.6, 30.9, "Cell phone / other number", 7.0);

        Witness(s, 0, 13.4, left);
        Witness(s, 31.0, 44.4, right);
    }

    private static void Witness(Cr1Sheet s, double L, double codeCol, CrashWitness? w)
    {
        // "VAN WYK P" → surname "VAN WYK", initials "P" (a last word of up to three letters counts as initials)
        var full = (w?.SurnameAndInitials ?? "").Trim();
        var cut = full.LastIndexOf(' ');
        var hasInitials = cut > 0 && full.Length - cut - 1 <= 3;
        var surname = hasInitials ? full[..cut] : full;
        var initials = hasInitials ? full[(cut + 1)..] : null;
        s.Blocks(R(39.8), L, 16, surname);
        s.Glyph(R(39.8), L + 16, "/");
        s.Blocks(R(39.8), L + 17, 2, initials);

        s.Blocks(R(40.8), L, 2, Cr1Page3.IdTypeCode(w?.IdType));
        s.Glyph(R(40.8), L + 2, "/");
        s.Blocks(R(40.8), L + 3, 16, w?.IdNumber);

        var addr = (w?.WorkOrContactAddress ?? "").Split('\n', 2);
        s.Blocks(R(41.85), L, 19, addr.ElementAtOrDefault(0));
        s.Blocks(R(42.9), L, 19, addr.ElementAtOrDefault(1)?.Replace('\n', ' '));
        s.Label(R(43.8), codeCol, "Code", 6.4);
        s.Blocks(R(43.8), L + 15, 4, w?.PostalCode);

        Phone(s, R(44.8), L, w?.CellOrOtherPhone, null);
        Phone(s, R(45.8), L, w?.OtherPhone, w?.OtherPhoneType);
    }

    private static void Phone(Cr1Sheet s, double row, double L, string? number, string? type)
    {
        var digits = new string((number ?? "").Where(char.IsDigit).ToArray());
        s.Glyph(row, L + 0, "(");
        s.Blocks(row, L + 1, 3, digits.Length > 3 ? digits[..3] : digits);
        s.Glyph(row, L + 4, ")");
        s.Blocks(row, L + 5, 10, digits.Length > 3 ? digits[3..] : null);
        s.Glyph(row, L + 15, "H", 6.8);
        s.Tick(row, L + 16, type == "H");
        s.Glyph(row, L + 17, "W", 6.8);
        s.Tick(row, L + 18, type == "W");
    }

    // ───────────── For official use (rows 46.8–58.2) ─────────────
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);

    private static void Official(Cr1Sheet s, CrashReport? report, XImage? inspectedSignature, XImage? completedSignature)
    {
        var rev = report?.OfficialReview;
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(R(46.8)) + 0.2, Cr1Sheet.X(End) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(46.8, 0, End, "FOR OFFICIAL USE - TO BE COMPLETED BY A LAW ENFORCEMENT OFFICIAL", 7.6, bold: true);
        s.Rect(Cr1Sheet.X(25.0), Cr1Sheet.Y(R(47.9)), Cr1Sheet.X(25.3) - Cr1Sheet.X(25.0), Cr1Sheet.Y(R(58.2)) + Cr1Sheet.RowH - Cr1Sheet.Y(R(47.9)), Cr1Sheet.Frame);

        // Left: office where the crash occurred, inspected by
        s.Label(R(47.9), 0.1, "Office in which area the crash occurred", 7.2, bold: true);
        Line(s, 48.9, "Occurrence Book no.", 6.0, 17.0, rev?.OccurredObNumber);
        Line(s, 49.9, "Accident Register no.", 6.0, 17.0, rev?.OccurredAccidentRegisterNo);
        Line(s, 51.0, "SAPS CAS no.", 6.0, 17.0, rev?.OccurredSapsCasNo);
        s.Centre(52.2, 0, 6.4, "Name of Department (Met/Mun", 6.4);
        s.Centre(52.7, 0, 6.4, "Pol/ Traffic/ SAPS)", 6.4);
        s.Blocks(R(52.45), 6.4, 18, rev?.OccurredDepartmentName);

        s.Label(R(54.1), 0.1, "INSPECTED BY:", 7.2, bold: true);
        s.Label(R(54.1), 4.9, "Initials", 6.6);
        s.Blocks(R(54.1), 7.0, 3, rev?.InspectedByInitials);
        s.Label(R(54.1), 9.6, "Rank", 6.6);
        s.Blocks(R(54.1), 11.4, 5, rev?.InspectedByRank);
        Line(s, 55.1, "Surname", 6.0, 10.6, rev?.InspectedBySurname);
        Line(s, 56.1, "Service Number", 6.0, 10.6, rev?.InspectedByServiceNumber);
        Line(s, 57.2, "Capturing Number", 6.0, 10.6, report?.Location?.CapturingNumber);
        Line(s, 58.2, "Comments", 6.0, 18.5, rev?.InspectedComments);

        // Date stamp and inspector signature boxes
        Box(s, 17.0, 47.6, 24.4, 50.5, "Date Stamp");
        if (rev?.OfficialDateStampUtc is { } stamp)
            s.Centre(49.4, 17.0, 24.4, stamp.ToOffset(Sast).ToString("dd/MM/yyyy"), 9, bold: true);
        Box(s, 17.0, 53.6, 24.4, 56.6, "Signature");
        SignatureIn(s, inspectedSignature, 17.0, 53.6, 24.4, 56.6);
        s.Centre(57.2, 17.0, 24.4, "(Copied from page 1)", 6.2);

        // Right: office where reported / completed by
        s.Label(R(47.9), 25.6, "Office where crash was reported/ form is completed", 7.2, bold: true);
        s.Label(R(48.9), 25.6, "Name of Department (Met/Mun Pol/ Traffic/ SAPS)", 6.4);
        s.Blocks(R(49.9), 25.6, 18, rev?.ReportedDepartmentName);
        Line(s, 50.9, "Occurrence Book no.", 31.0, 18.5, rev?.ReportedObNumber, 25.6);

        s.Rect(Cr1Sheet.X(25.3), Cr1Sheet.Y(R(52.0)) + 0.2, Cr1Sheet.X(35.0) - Cr1Sheet.X(25.3), Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Label(R(52.0), 25.6, "COMPLETED BY", 7.2, bold: true);
        s.Label(R(52.0), 31.6, "Driver, official, etc.", 6.4);
        s.Blocks(R(52.0), 36.2, 14, rev?.CompletedByRole);
        s.Label(R(52.9), 25.6, "Initials", 6.6);
        s.Blocks(R(52.9), 29.0, 4, rev?.CompletedByInitials);
        s.Label(R(52.9), 33.6, "Rank", 6.6);
        s.Blocks(R(52.9), 35.6, 8, rev?.CompletedByRank);
        Line(s, 54.1, "Surname", 31.0, 19.5, rev?.CompletedBySurname, 25.6);
        Line(s, 55.1, "Service number", 31.0, 12.5, rev?.CompletedByServiceNumber, 25.6);

        var done = rev?.CompletedAtUtc?.ToOffset(Sast);
        s.Label(R(56.1), 25.6, "Date", 6.6);
        s.Blocks(R(56.1), 29.0, 2, done?.ToString("dd"));
        s.Glyph(R(56.1), 31.0, "/");
        s.Blocks(R(56.1), 32.0, 2, done?.ToString("MM"));
        s.Glyph(R(56.1), 34.0, "/");
        s.Blocks(R(56.1), 35.0, 4, done?.ToString("yyyy"));
        s.Label(R(56.1), 41.4, "Time", 6.6);
        s.Blocks(R(56.1), 44.0, 2, done?.ToString("HH"));
        s.Glyph(R(56.1), 46.0, ":");
        s.Blocks(R(56.1), 47.0, 2, done?.ToString("mm"));

        s.Label(R(57.2), 25.6, "Signature", 6.6);
        s.Rect(Cr1Sheet.X(29.0), Cr1Sheet.Y(R(57.2)) + 0.3, Cr1Sheet.X(44.0) - Cr1Sheet.X(29.0), Cr1Sheet.RowH * 1.8, XColors.White);
        SignatureIn(s, completedSignature, 29.0, R(57.2), 44.0, R(57.2) + 1.9);
    }

    private static void Line(Cr1Sheet s, double centre, string label, double col, double cells, string? value, double labelCol = 0.1)
    {
        s.Label(R(centre), labelCol, label, 6.6);
        s.Blocks(R(centre), col, (int)cells, value);
    }

    private static void Box(Cr1Sheet s, double c0, double r0, double c1, double r1, string caption)
    {
        double x = Cr1Sheet.X(c0), y = Cr1Sheet.Y(r0), w = Cr1Sheet.X(c1) - x, h = Cr1Sheet.Y(r1) - y;
        s.Rect(x, y, w, h, Cr1Sheet.Frame);
        s.Rect(x + 0.4, y + 0.4, w - 0.8, h - 0.8, XColors.White);
        s.Text(x + 1.0, y + 2.0, caption, 6.4);
    }

    private static void SignatureIn(Cr1Sheet s, XImage? image, double c0, double r0, double c1, double r1)
    {
        if (image is null) return;
        const double Pt = 72.0 / 25.4;
        double bx = Cr1Sheet.X(c0) + 0.8, by = Cr1Sheet.Y(r0) + 2.6, bw = Cr1Sheet.X(c1) - Cr1Sheet.X(c0) - 1.6, bh = Cr1Sheet.Y(r1) - Cr1Sheet.Y(r0) - 3.2;
        var scale = Math.Min(bw / image.PixelWidth, bh / image.PixelHeight);
        double w = image.PixelWidth * scale, h = image.PixelHeight * scale;
        s.G.DrawImage(image, (bx + (bw - w) / 2) * Pt, (by + (bh - h) / 2) * Pt, w * Pt, h * Pt);
    }
}
