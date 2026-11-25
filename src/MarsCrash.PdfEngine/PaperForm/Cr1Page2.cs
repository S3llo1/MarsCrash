using MarsCrash.Domain.CrashReports;
using PdfSharp.Drawing;

namespace MarsCrash.PdfEngine.PaperForm;

/// <summary>
/// CR1 page 2: vehicle type, light, weather, obstructions, overtaking and road grade (left panel);
/// traffic control, road signs and markings, manoeuvre, position and damage (middle panel);
/// crash type, road classification, junction, layout and surface, and the sketch (right panel);
/// then the brief description. Same grid as page 1; three panels at columns 0–16.6, 16.9–34.6 and 34.9–51.
/// Per-vehicle answers are given by writing the vehicle's letter in its block: slot 0 = first vehicle on this sheet, slot 1 = second.
/// </summary>
internal static class Cr1Page2
{
    private const double LeftEnd = 16.62, MidStart = 16.9, MidEnd = 34.62, RightStart = 34.9, End = 51;

    /// <returns>Description text that did not fit, for a continuation page; null when it all fitted.</returns>
    public static string? Draw(Cr1Sheet s, CrashReport report, IReadOnlyList<CrashVehicle?> slots, Func<string, XImage?> picto, XImage? sketch)
    {
        var env = report.Environment;
        s.Body(61);
        s.Bar(-1, 0, 50);
        s.Text(Cr1Sheet.X(25.5), Cr1Sheet.Y(-1) + Cr1Sheet.RowH / 2,
            "Please fill in all fields as neatly and as accurately as possible. This information is used to analyse crash data towards implementing measures to Save Lives on South African Roads",
            6.7, bold: true, align: XStringAlignment.Center);

        // Panel dividers
        foreach (var c in new[] { LeftEnd, MidEnd })
            s.Rect(Cr1Sheet.X(c), Cr1Sheet.Y(0), Cr1Sheet.X(c + 0.28) - Cr1Sheet.X(c), Cr1Sheet.Y(55) - Cr1Sheet.Y(0), Cr1Sheet.Frame);

        VehicleType(s, slots);
        LeftConditions(s, env);
        RoadGrade(s, slots);
        TrafficControl(s, env);
        Manoeuvre(s, slots);
        PositionAndDamage(s, slots);
        CrashType(s, env);
        RoadAndJunction(s, env);
        Surface(s, env);
        Sketch(s, sketch);
        var overflow = Description(s, env?.BriefDescription);

        foreach (var (name, c0, r0, c1, r1) in Cr1Page2Pictograms.All)
            s.Image(picto(name), c0, r0, c1, r1);

        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(61.35) + 0.25, Cr1Sheet.X(51) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.5, Cr1Sheet.Cream);
        s.Centre(61.85, 0, 51, "PAGE 2", 7.4, bold: true);
        return overflow;
    }

    // ───────────── Left panel ─────────────
    private static readonly (int Row, string Code, string Label)[] VehicleTypes =
    [
        (3, "01", "Motor car or station wagon"), (4, "02", "Sports Utility Vehicle (SUV)"), (5, "03", "Combi / minibus"),
        (6, "04", "Midibus"), (7, "05", "Bus"), (8, "06", "Bus-train / Articulated Bus"),
        (11, "07", "Light delivery vehicle"), (12, "08", "Panel van"), (13, "09", "GVM>3500kg (greater than)"),
        (14, "10", "Truck: articulated"), (15, "11", "Truck: articulated multiple"),
        (18, "12", "125cc and under"), (19, "13", "Above 125cc"), (20, "14", "Tri-cycle (three wheeler)"), (21, "15", "Quad-cycle (four wheeler)"),
        (24, "16", "Bicycle"), (25, "17", "Mobile equipment: (driven)"), (26, "18", "Caravan/trailer"), (27, "19", "Tractor"),
        (28, "20", "Animal-drawn vehicle"), (29, "21", "New Energy Vehicles (electric/ hybrid etc)"),
    ];

    private static void VehicleType(Cr1Sheet s, IReadOnlyList<CrashVehicle?> slots)
    {
        s.Heading(0, 0, LeftEnd, "VEHICLE TYPE", size: 7.4, bar: false);
        GroupHeader(s, 1, "PASSENGER VEHICLE", small: true);
        GroupHeader(s, 9, "GOODS VEHICLE");
        GroupHeader(s, 16, "MOTORCYCLE");
        GroupHeader(s, 22, "OTHER VEHICLES");

        foreach (var (row, code, label) in VehicleTypes)
        {
            s.Label(row, 0.05, code, 7.6);
            s.Label(row, 1.0, label, label.Length > 30 ? 6.0 : label.Length > 22 ? 6.5 : 6.9);
            for (var i = 0; i < 2; i++)
                s.BlockAt(row, 12.9 + i * 2, 0.95, Same(slots.ElementAtOrDefault(i)?.VehicleTypeCode, code) ? slots[i]!.VehicleLetter : null);
        }

        // Write-ins: "Specify Type" (for 21) and "98 Other"
        var newEnergy = slots.FirstOrDefault(v => Same(v?.VehicleTypeCode, "21"));
        var other = slots.FirstOrDefault(v => Same(v?.VehicleTypeCode, "98"));
        s.Label(30, 0.05, "Specify Type", 7.2);
        s.WriteIn(30, 3.05, 16.4, newEnergy is null ? null : $"{newEnergy.VehicleLetter}: {newEnergy.VehicleTypeOther}");
        s.Label(31, 0.05, "98", 7.6);
        s.Label(31, 1.0, "Other", 7.2);
        s.WriteIn(31, 3.9, 16.4, other is null ? null : $"{other.VehicleLetter}: {other.VehicleTypeOther}");
        s.Cue(31, 2.95);
    }

    private static void GroupHeader(Cr1Sheet s, int row, string title, bool small = false)
    {
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(row) + 0.2, Cr1Sheet.X(LeftEnd) - Cr1Sheet.X(0), 2 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(row + 1.0, 0, 7.0, title, 7.4, bold: true);
        var size = small ? 6.9 : 7.6;
        s.Centre(row + 0.62, 6.9, 16.4, small ? "Indicate the vehicle reference letter" : "Indicate the vehicle reference", size);
        s.Centre(row + 1.38, 6.9, 16.4, small ? "(A, B, C, etc.) in the blocks." : "letter (A, B, C, etc.) in the blocks.", size);
    }

    private static void LeftConditions(Cr1Sheet s, CrashEnvironment? env)
    {
        // Light condition
        s.Heading(32, 0, LeftEnd, "LIGHT CONDITION", "(Mark only ONE)", 7.4, 7.4);
        var light = env?.LightConditionCode;
        Opt(s, 33, 0, "1", "Daylight (N/A)", light); Opt(s, 33, 8, "2", "Night + Street lights", light);
        Opt(s, 34, 0, "3", "Night + NO street lights", light); Opt(s, 34, 8, "4", "Sunset", light);
        Opt(s, 35, 0, "5", "Sunrise", light); Opt(s, 35, 8, "99", "Unknown", light);

        // Weather (mark all that apply)
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(36) + 0.2, Cr1Sheet.X(LeftEnd) - Cr1Sheet.X(0), 3 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(37.3, 0, LeftEnd, "WEATHER CONDITIONS & VISIBILITY", 7.4, bold: true);
        s.Centre(38.1, 0, LeftEnd, "(Mark ALL applicable)", 7.4, bold: true);
        var weather = env?.WeatherConditions.Select(w => w.WeatherCode).ToList() ?? [];
        bool W(string c) => weather.Any(w => Same(w, c));
        s.Option(39, 0, "1", "Clear", W("1")); s.Option(39, 5, "2", "Mist / Fog", W("2")); s.Option(39, 11, "3", "Rain", W("3"));
        s.Option(40, 0, "4", "Overcast", W("4")); s.Option(40, 5, "5", "Sleet / Hail", W("5")); s.Option(40, 11, "6", "Snow", W("6"));
        s.Option(41, 0, "7", "Dust", W("7")); s.Option(41, 5, "8", "Smog / Smoke", W("8")); s.Option(41, 11, "99", "Unknown", W("99"));
        s.Option(42, 0, "98", "Other", W("98"));
        s.WriteIn(42, 5.0, 16.4, env?.WeatherOther);
        s.Cue(42, 4.0);

        // Obstructions
        s.Heading(43, 0, LeftEnd, "OBSTRUCTIONS", "(Mark ONLY One)", 7.4, 7.4);
        var obs = env?.ObstructionCode;
        Opt(s, 44, 0, "1", "Crash site", obs); Opt(s, 44, 6, "2", "Roadworks", obs); Opt(s, 44, 11, "3", "Roadblock", obs);
        Opt(s, 45, 0, "4", "None", obs); Opt(s, 45, 6, "98", "Other", obs);
        s.WriteIn(45, 10.0, 16.4, env?.ObstructionOther);
        s.Cue(45, 10.1);

        // Overtaking control
        s.Heading(46, 0, LeftEnd, "OVERTAKING CONTROL", "(Mark ONLY One)", 7.4, 7.4);
        var ov = env?.OvertakingControlCode;
        Opt(s, 47, 0, "1", "Barrier line", ov); Opt(s, 47, 6, "2", "Road sign", ov); Opt(s, 47, 11, "3", "None", ov);
    }

    private static void RoadGrade(Cr1Sheet s, IReadOnlyList<CrashVehicle?> slots)
    {
        s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(49) + 0.2, Cr1Sheet.X(LeftEnd) - Cr1Sheet.X(0), 2 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(49.3, 0, LeftEnd, "ROAD SEGMENT GRADE FLAT OR SLOPED", 7.4, bold: true);
        s.Centre(50.05, 0, LeftEnd, "Indicate the vehicle reference letter (A, B, C, etc.) in the blocks", 6.4, bold: true);

        void Grade(int row, double codeCol, string code, double blocksCol, string label, double labelCol, double size = 7.2)
        {
            s.Text(Cr1Sheet.X(codeCol), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, code, 7.6, align: XStringAlignment.Center);
            for (var i = 0; i < 2; i++)
                s.BlockAt(row, blocksCol + i * 1.05, 0.9, Same(slots.ElementAtOrDefault(i)?.RoadSegmentGradeCode, code) ? slots[i]!.VehicleLetter : null);
            s.Label(row, labelCol, label, size);
        }

        Grade(51, 0.4, "1", 1.0, "Flat", 3.0);
        Grade(51, 6.5, "2", 7.0, "Uphill", 9.1);
        Grade(51, 11.6, "3", 12.0, "Downhill", 14.1, 6.4);
        Grade(53, 0.4, "4", 1.0, "Steep uphill", 3.05);
        Grade(53, 9.5, "5", 10.05, "Steep downhill", 12.1);
    }

    // ───────────── Middle panel ─────────────
    private static void TrafficControl(Cr1Sheet s, CrashEnvironment? env)
    {
        s.Heading(0, MidStart, MidEnd, "TRAFFIC CONTROL TYPE", "(Mark ONE only)", 7.5, 7.5, barRows: 1.6);
        var tc = env?.TrafficControlTypeCode;
        const double L = 17.2, R = 26.2;
        Opt(s, 2, L, "1", "Traffic signal (TS)", tc); Opt(s, 2, R, "2", "Stop sign", tc);
        Opt(s, 3, L, "3", "", tc); s.Lines(3.42, L + 2.12, "Yield / Give Way Sign or\nmarkings", 6.2, 0.33); Opt(s, 3, R, "4", "Officer", tc);
        Opt(s, 4, L, "5", "Uncontrolled Junction", tc, 6.8); Opt(s, 4, R, "6", "Boom", tc);
        Opt(s, 5, L, "7", "Pedestrian Crossing", tc, 6.9); Opt(s, 5, R, "8", "Barrier line", tc);
        Opt(s, 6, L, "9", "Officer & traffic signal", tc, 6.8); Opt(s, 6, R, "10", "", tc); s.Lines(6.42, R + 2.12, "Not at junction, crossing or\nbarrier line", 6.4, 0.33);
        Opt(s, 7, L, "11", "All TS's out of order", tc, 6.9);
        Opt(s, 8, L, "12", "", tc); s.Lines(8.42, L + 2.12, "Some TS's out of\norder (specify)", 6.4, 0.33); Opt(s, 8, R, "13", "Flashing TS's", tc);
        s.WriteIn(9, 24.6, 33.6, env?.TrafficControlSpecify);

        s.Heading(10, MidStart, MidEnd, "ROAD SIGNS CONDITION", size: 7.5);
        var rs = env?.RoadSignsConditionCode;
        Opt(s, 11, L, "1", "Visible", rs); Opt(s, 11, 21.1, "2", "Not visible", rs); Opt(s, 11, R, "3", "Damaged", rs);
        Opt(s, 12, L, "4", "Road signs missing", rs); Opt(s, 12, R, "88", "N/A", rs);
        Opt(s, 13, L, "98", "Other", rs);
        s.WriteIn(13, 21.3, 33.6, env?.RoadSignsOther);
        s.Cue(13, 21.4);

        s.Heading(14, MidStart, MidEnd, "ROAD MARKING VISIBILITY", "(Mark ONLY One)", 7.5, 7.5);
        var rm = env?.RoadMarkingVisibilityCode;
        Opt(s, 15, L, "1", "Good", rm); Opt(s, 15, 25.3, "2", "Visible", rm);
        Opt(s, 16, L, "3", "Not visible", rm); Opt(s, 16, 25.3, "88", "Not applicable", rm);
    }

    private static readonly (int Row, string Left, string Right, double LeftSize, double RightSize)[] Manoeuvres =
    [
        (19, "Turning right", "Turning left", 7.2, 7.2), (20, "U-turn", "Enter traffic flow", 7.2, 7.2),
        (21, "Merging", "Diverging", 7.2, 7.2), (22, "Overtaking: pass to right", "Overtaking: pass to left", 5.6, 5.6),
        (23, "Travelling straight", "Reversing", 7.2, 7.2), (24, "Sudden start", "Sudden stop", 7.2, 7.2),
        (25, "Busy parking", "Changing lane", 7.2, 7.2), (26, "Swerving", "Slowing down", 7.2, 7.2),
        (27, "Avoiding object", "Stationary", 7.2, 7.2), (28, "Parking / parked", "", 7.2, 7.2),
    ];

    private static void Manoeuvre(Cr1Sheet s, IReadOnlyList<CrashVehicle?> slots)
    {
        s.Rect(Cr1Sheet.X(MidStart), Cr1Sheet.Y(17) + 0.2, Cr1Sheet.X(MidEnd) - Cr1Sheet.X(MidStart), 2 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(17.4, MidStart, MidEnd, "VEHICLE MANOEUVRE / WHAT DRIVER WAS DOING", 7.5, bold: true);
        s.Centre(18.15, MidStart, MidEnd, "Indicate the vehicle reference letter (A, B, C, etc.) in the blocks", 6.4, bold: true);

        for (var i = 0; i < Manoeuvres.Length; i++)
        {
            var (row, left, right, ls, rsz) = Manoeuvres[i];
            var leftCode = (i * 2 + 1).ToString();
            var rightCode = row == 28 ? "99" : (i * 2 + 2).ToString();

            s.Label(row, 17.4, left, Math.Min(ls, 6.9));
            s.Text(Cr1Sheet.X(22.75), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, leftCode, 7.2, align: XStringAlignment.Center);
            LetterSlots(s, row, 23.3, slots, v => v.ManoeuvreCode, leftCode);
            LetterSlots(s, row, 26.3, slots, v => v.ManoeuvreCode, rightCode);
            s.Text(Cr1Sheet.X(28.75), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, rightCode, 7.2, align: XStringAlignment.Center);
            if (right.Length > 0) s.LabelRight(row, 34.2, right, Math.Min(rsz, 6.9));
        }

        s.Label(28, 29.35, "Other", 7.2);
        var other = slots.FirstOrDefault(v => Same(v?.ManoeuvreCode, "99"));
        s.WriteIn(28, 31.3, 34.25, other is null ? null : $"{other.VehicleLetter}: {other.ManoeuvreOther}");
        s.Cue(28, 31.4);
    }

    private static readonly (int Row, string Left, string Right)[] Positions =
    [
        (31, "Correct road lane", "Wrong road lane"), (32, "Wrong side of road", "Road shoulder"), (33, "On-road parking bay", "Off-road parking bay"),
    ];

    private static readonly (int Row, string Left, string Right)[] Damage =
    [
        (36, "Right front", "Right mid-front"), (37, "Right mid-back", "Back right"), (38, "Back centre", "Back left"),
        (39, "Left mid-back", "Left mid-front"), (40, "Left front", "Front centre"), (41, "Bonnet", "Roof"),
        (42, "Boot", "Multiple"), (43, "Caught fire", "Rolled"), (44, "Damage undercarriage", "Damage no detail"),
        (45, "No damage", "Windscreen/windows"), (46, "Wheel/Rim", ""),
    ];

    private static void PositionAndDamage(Cr1Sheet s, IReadOnlyList<CrashVehicle?> slots)
    {
        s.Rect(Cr1Sheet.X(MidStart), Cr1Sheet.Y(29) + 0.2, Cr1Sheet.X(MidEnd) - Cr1Sheet.X(MidStart), 2 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(29.45, MidStart, MidEnd, "POSITION OF VEHICLE BEFORE CRASH", 7.5, bold: true);
        s.Centre(30.15, MidStart, MidEnd, "Indicate the vehicle reference letter (A, B, C, etc.) in the blocks", 6.4, bold: true);
        for (var i = 0; i < Positions.Length; i++)
        {
            var (row, left, right) = Positions[i];
            PairRow(s, row, left, (i * 2 + 1).ToString(), right, (i * 2 + 2).ToString(), slots, v => v.PositionBeforeCrashCode);
        }

        s.Rect(Cr1Sheet.X(MidStart), Cr1Sheet.Y(34) + 0.2, Cr1Sheet.X(MidEnd) - Cr1Sheet.X(MidStart), 2 * Cr1Sheet.RowH - 0.4, Cr1Sheet.Cream);
        s.Centre(34.4, MidStart, MidEnd, "VEHICLE DAMAGE", 7.5, bold: true);
        s.Centre(35.05, MidStart, MidEnd, "(More than ONE of the options below may be selected for each vehicle,", 6.6, bold: true);
        s.Centre(35.6, MidStart, MidEnd, "if applicable.)", 6.6, bold: true);

        for (var i = 0; i < Damage.Length; i++)
        {
            var (row, left, right) = Damage[i];
            var lc = (i * 2 + 1).ToString();
            var rc = (i * 2 + 2).ToString();
            DamageItem(s, row, left, lc, 22.25, 22.8, 23.3, slots, left.Length > 18 ? 6.2 : 7.2);
            if (right.Length > 0) DamageItem(s, row, right, rc, 31.25, 31.8, 32.3, slots, 7.2);
        }
        s.WriteIn(46, 26.3, 34.25, null);
        s.Cue(46, 26.4);
    }

    private static void PairRow(Cr1Sheet s, int row, string left, string lc, string right, string rc, IReadOnlyList<CrashVehicle?> slots, Func<CrashVehicle, string?> code)
    {
        s.LabelRight(row, 22.25, left);
        s.Text(Cr1Sheet.X(22.8), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, lc, 7.2, align: XStringAlignment.Center);
        LetterSlots(s, row, 23.3, slots, code, lc);
        s.LabelRight(row, 31.25, right);
        s.Text(Cr1Sheet.X(31.8), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, rc, 7.2, align: XStringAlignment.Center);
        LetterSlots(s, row, 32.3, slots, code, rc);
    }

    private static void DamageItem(Cr1Sheet s, int row, string label, string code, double labelEnd, double codeCol, double blocksCol, IReadOnlyList<CrashVehicle?> slots, double size)
    {
        s.LabelRight(row, labelEnd, label, size);
        s.Text(Cr1Sheet.X(codeCol), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, code, 7.2, align: XStringAlignment.Center);
        for (var i = 0; i < 2; i++)
        {
            var v = slots.ElementAtOrDefault(i);
            var hit = v is not null && v.DamageZones.Any(z => Same(z.DamageZoneCode, code));
            s.BlockAt(row, blocksCol + i, 0.95, hit ? v!.VehicleLetter : null);
        }
    }

    private static void LetterSlots(Cr1Sheet s, int row, double col, IReadOnlyList<CrashVehicle?> slots, Func<CrashVehicle, string?> code, string value)
    {
        for (var i = 0; i < 2; i++)
        {
            var v = slots.ElementAtOrDefault(i);
            s.BlockAt(row, col + i, 0.95, v is not null && Same(code(v), value) ? v.VehicleLetter : null);
        }
    }

    // ───────────── Right panel ─────────────
    private const double RL = 35.9, RR = 44.0;

    private static void CrashType(Cr1Sheet s, CrashEnvironment? env)
    {
        s.Heading(0, RightStart, End, "CRASH TYPE", size: 7.5, barRows: 1.6);
        var ct = env?.CrashTypeCode;
        Opt(s, 2, RL, "1", "", ct); s.Lines(2.8, RL + 2.12, "Head /\nrear end", 7.4, 0.68);
        Opt(s, 2, RR - 0.1, "2", "", ct); s.Lines(2.4, RR + 2.0, "Head on", 6.6, 0.6);
        Opt(s, 4, RL, "3", "", ct); s.Lines(5.1, RL + 2.12, "Sideswipe:\nopposite\ndirections", 7.4, 0.66);
        Opt(s, 4, RR - 0.1, "4", "", ct); s.Lines(5.0, RR + 2.0, "Sideswipe:\nsame\ndirection", 6.6, 0.56);
        Opt(s, 6, RL, "5", "", ct); s.Lines(7.0, RL + 2.12, "Approach at angle\n- both travelling\nstraight", 5.8, 0.5);
        Opt(s, 6, RR - 0.1, "6", "", ct); s.Lines(6.4, RR + 2.0, "Overturned", 6.8, 0.6);
        Opt(s, 8, RL, "7", "", ct); s.Lines(8.75, RL + 2.12, "Single vehicle\nLeft road", 7.0, 0.58);
        Opt(s, 8, RR - 0.1, "8", "", ct); s.Lines(8.75, RR + 2.0, "Crash with\npedestrian", 7.0, 0.55);
        Opt(s, 10, RL, "9", "", ct); s.Lines(10.45, RL + 2.12, "Crash with\nbicyclist", 6.6, 0.4);
        Opt(s, 10, RR - 0.1, "10", "", ct); s.Lines(10.45, RR + 2.0, "Crash with\ntrain", 6.6, 0.4);
        s.Centre(11.5, 37.5, 49.2, "Specify type of fixed object or Animal if applicable", 7.2);
        Opt(s, 12, RL, "11", "Crash with fixed object", ct, 6.1);
        s.WriteIn(12, 45.0, End, ct is "11" ? env?.CrashTypeSpecify : null);
        Opt(s, 13, RL, "12", "Crash with animal", ct, 6.6);
        s.WriteIn(13, 45.0, End, ct is "12" ? env?.CrashTypeSpecify : null);

        s.Label(14, 36.9, "Was this a Hit & Run crash?", 6.8);
        var hr = env?.IsHitAndRun;
        s.Text(Cr1Sheet.X(43.5), Cr1Sheet.Y(14) + Cr1Sheet.RowH / 2, "1", 6.8, align: XStringAlignment.Center);
        s.Tick(14, 44.1, hr == true);
        s.Label(14, 45.15, "Yes", 6.8);
        s.Text(Cr1Sheet.X(47.5), Cr1Sheet.Y(14) + Cr1Sheet.RowH / 2, "2", 6.8, align: XStringAlignment.Center);
        s.Tick(14, 48.1, env is not null && hr == false);
        s.Label(14, 49.15, "No", 6.8);
    }

    private static void RoadAndJunction(Cr1Sheet s, CrashEnvironment? env)
    {
        s.Heading(15, RightStart, End, "ROAD FUNCTIONAL CLASSIFICATION", size: 7.5);
        var rf = env?.RoadFunctionalClassCode;
        Opt(s, 16, RL, "1", "Freeway / Motorway", rf, 6.8); Opt(s, 16, RR, "6", "Urban 1-way", rf, 6.8);
        Opt(s, 17, RL, "2", "On/Off ramp", rf, 6.8); Opt(s, 17, RR, "7", "Urban 2-way", rf, 6.8);
        Opt(s, 18, RL, "3", "Dual carriageway", rf, 6.8); Opt(s, 18, RR, "8", "Outside build-up area", rf, 6.2);
        Opt(s, 19, RL, "4", "", rf); s.Lines(19.45, RL + 2.12, "Single carriageway\n(two way - no median)", 6.2, 0.4); Opt(s, 19, RR, "9", "Restricted road", rf, 6.6);
        Opt(s, 20, RL, "5", "On-road parking / rank", rf, 6.8); Opt(s, 20, RR, "10", "Off-road parking / rank", rf, 6.2);
        Opt(s, 21, RL, "98", "Other", rf, 7.0); Opt(s, 21, RR, "99", "Unknown", rf, 6.8);
        s.WriteIn(21, 40.9, 43.95, env?.RoadFunctionalOther);
        s.Cue(21, 40.95);

        s.Heading(22, RightStart, End, "JUNCTION TYPE", size: 7.5);
        var jt = env?.JunctionTypeCode;
        Opt(s, 23, RL, "1", "Cross roads", jt); Opt(s, 23, RR, "7", "", jt); s.Lines(23.45, RR + 2.12, "Not a junction\nor crossing", 6.2, 0.38);
        Opt(s, 24, RL, "2", "T-Junction", jt); Opt(s, 24, RR, "8", "", jt); s.Lines(24.45, RR + 2.12, "On ramp/\nslipway", 6.2, 0.38);
        Opt(s, 25, RL, "3", "Staggered junction", jt, 6.1); Opt(s, 25, RR, "9", "", jt); s.Lines(25.45, RR + 2.12, "Off-ramp/\nslipway", 6.2, 0.38);
        Opt(s, 26, RL, "4", "Y-junction", jt); Opt(s, 26, RR, "10", "", jt); s.Lines(26.45, RR + 2.12, "Pedestrian\nCrossing", 6.2, 0.38);
        Opt(s, 27, RL, "5", "Circle", jt); Opt(s, 27, RR, "11", "", jt); s.Lines(27.45, RR + 2.12, "Property driveway/\naccess", 6.2, 0.38);
        Opt(s, 28, RL, "6", "Level Crossing", jt); Opt(s, 28, RR, "98", "Other", jt);
        s.WriteIn(28, 47.6, End, null);
    }

    private static void Surface(Cr1Sheet s, CrashEnvironment? env)
    {
        s.Heading(29, RightStart, End, "LAYOUT OF ROAD", "(Mark only ONE)", 7.5, 6.0);
        var lr = env?.RoadLayoutCode;
        Opt(s, 30, RL, "1", "Straight", lr); Opt(s, 30, 41.0, "2", "Slight Bend", lr); Opt(s, 30, 46.1, "3", "Sharp Bend", lr);

        s.Heading(32, RightStart, End, "ROAD SURFACE TYPE", "(Mark ONLY One)", 7.5, 6.0);
        var st = env?.RoadSurfaceTypeCode;
        Opt(s, 33, RL, "1", "Tarmac", st); Opt(s, 33, 41.0, "2", "Concrete", st); Opt(s, 33, 46.1, "3", "Gravel / Dirt", st);
        Opt(s, 34, RL, "4", "Block pave", st); Opt(s, 34, 41.0, "98", "Other", st);
        s.WriteIn(34, 45.2, End, null);

        s.Heading(35, RightStart, End, "QUALITY OF ROAD SURFACE", "(Mark ONLY One)", 7.5, 6.0);
        var q = env?.RoadSurfaceQualityCode;
        Opt(s, 36, RL, "1", "Good", q); Opt(s, 36, 41.0, "2", "Bumpy", q); Opt(s, 36, 46.1, "3", "Pothole /s", q);
        Opt(s, 37, RL, "4", "Cracks", q); Opt(s, 37, 41.0, "5", "Corrugated", q); Opt(s, 37, 46.1, "98", "Other", q);

        s.Heading(38, RightStart, End, "ROAD SURFACE CONDITION", size: 7.5);
        var sc = env?.RoadSurfaceConditionCode;
        Opt(s, 39, RL, "1", "Dry", sc); Opt(s, 39, 40.0, "2", "Wet", sc); Opt(s, 39, 43.8, "3", "Damp", sc); Opt(s, 39, 48.1, "4", "Ice", sc);
        Opt(s, 40, RL, "5", "Snow", sc); Opt(s, 40, 40.0, "6", "Frost", sc); Opt(s, 40, 43.8, "7", "Slippery", sc);
        Opt(s, 41, RL, "8", "Flooding", sc); Opt(s, 41, 40.0, "9", "Loose gravel", sc);
    }

    private static void Sketch(Cr1Sheet s, XImage? sketch)
    {
        const double c0 = 35.9;
        s.Rect(Cr1Sheet.X(c0), Cr1Sheet.Y(42), Cr1Sheet.X(End) - Cr1Sheet.X(c0), Cr1Sheet.Y(52) - Cr1Sheet.Y(42), XColors.White);
        s.Text(Cr1Sheet.X(c0) + 0.5, Cr1Sheet.Y(42) + 1.6, "ACCIDENT SKETCH:", 5.8, bold: true);
        if (sketch is not null)
        {
            // Fit inside the box, below the caption, keeping the aspect ratio
            const double Pt = 72.0 / 25.4;
            double bx = Cr1Sheet.X(c0) + 1, by = Cr1Sheet.Y(42) + 3, bw = Cr1Sheet.X(End) - Cr1Sheet.X(c0) - 2, bh = Cr1Sheet.Y(52) - Cr1Sheet.Y(42) - 4;
            var scale = Math.Min(bw / sketch.PixelWidth, bh / sketch.PixelHeight);
            double w = sketch.PixelWidth * scale, h = sketch.PixelHeight * scale;
            s.G.DrawImage(sketch, (bx + (bw - w) / 2) * Pt, (by + (bh - h) / 2) * Pt, w * Pt, h * Pt);
        }

        s.Rect(Cr1Sheet.X(c0), Cr1Sheet.Y(52), Cr1Sheet.X(End) - Cr1Sheet.X(c0), Cr1Sheet.Y(55) - Cr1Sheet.Y(52), Cr1Sheet.LabelBg);
        string[] caption =
        [
            "Show Direction North with arrow.",
            "Show direction, position and reference number of each vehicle,",
            "pedestrian, alleged point of impact, tyre marks, fixed point(s),",
            "and other object(s) involved. Measurements are optional.",
            "Add additional page if required.",
        ];
        for (var i = 0; i < caption.Length; i++)
            s.Centre(52.35 + i * 0.58, c0, End, caption[i], 7.0);
    }

    private static string? Description(Cr1Sheet s, string? text)
    {
        s.Text(Cr1Sheet.X(0.1), Cr1Sheet.Y(55.3) + Cr1Sheet.RowH / 2, "BRIEF DESCRIPTION OF CRASH:", 7.8, bold: true);
        s.Text(Cr1Sheet.X(12.0), Cr1Sheet.Y(55.3) + Cr1Sheet.RowH / 2, "It is alleged that", 7.4);
        // The description block sits 0.3 row lower than the grid on the paper; its five full lines follow the first.
        s.Rect(Cr1Sheet.X(15.9), Cr1Sheet.Y(55.3) + 0.3, Cr1Sheet.X(End) - Cr1Sheet.X(15.9), Cr1Sheet.RowH - 0.6, XColors.White);
        for (var r = 56.3; r <= 60.4; r++)
            s.Rect(Cr1Sheet.X(0), Cr1Sheet.Y(r) + 0.3, Cr1Sheet.X(End) - Cr1Sheet.X(0), Cr1Sheet.RowH - 0.6, XColors.White);
        s.Text(Cr1Sheet.X(End) - 0.6, Cr1Sheet.Y(60.3) + Cr1Sheet.RowH / 2, "Add additional page if required", 6.8, align: XStringAlignment.Far, color: XColor.FromArgb(0x44, 0x44, 0x44));

        if (string.IsNullOrWhiteSpace(text)) return null;

        // Wrap the description over the first line (after "It is alleged that") and the five full lines
        var words = text.Trim().Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<(double Row, double Col, double Width)> { (55.3, 16.0, Cr1Sheet.X(End) - Cr1Sheet.X(16.0) - 1) };
        for (var r = 56.3; r <= 59.4; r++) lines.Add((r, 0.2, Cr1Sheet.X(End) - Cr1Sheet.X(0.2) - 1));
        lines.Add((60.3, 0.2, Cr1Sheet.X(38) - Cr1Sheet.X(0.2)));

        const double size = 7.6;
        var wi = 0;
        foreach (var (row, col, width) in lines)
        {
            var current = "";
            while (wi < words.Length)
            {
                var next = current.Length == 0 ? words[wi] : current + " " + words[wi];
                if (s.TextWidth(next, size) > width && current.Length > 0) break;
                current = next; wi++;
            }
            if (current.Length > 0) s.Text(Cr1Sheet.X(col), Cr1Sheet.Y(row) + Cr1Sheet.RowH / 2, current, size, color: Cr1Sheet.Fill);
        }
        if (wi < words.Length)
        {
            s.Text(Cr1Sheet.X(38), Cr1Sheet.Y(60.3) + Cr1Sheet.RowH / 2, "(continued on additional page)", 6.4, color: Cr1Sheet.Fill);
            return string.Join(" ", words.Skip(wi));
        }
        return null;
    }

    // ───────────── Helpers ─────────────
    private static void Opt(Cr1Sheet s, int row, double col, string code, string label, string? selected, double size = 7.2) =>
        s.Option(row, col, code, label, Same(selected, code), size);

    /// <summary>Codes compare as numbers, so "01" and "1" are the same answer.</summary>
    private static bool Same(string? a, string? b) =>
        a is not null && b is not null &&
        (int.TryParse(a.Trim(), out var x) && int.TryParse(b.Trim(), out var y) ? x == y : string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase));
}
