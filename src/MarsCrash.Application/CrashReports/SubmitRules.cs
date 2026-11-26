using MarsCrash.Application.Contracts;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.CrashReports;

/// <summary>
/// What still stops a report from being submitted (CR1 Rules 10 and 11). One source for the submit check and
/// for the checklist the screens show beforehand, so the two can never disagree.
/// </summary>
public static class SubmitRules
{
    public static List<SubmitBlockerResponse> Blockers(CrashReport report)
    {
        var list = new List<SubmitBlockerResponse>();

        // Rule 10: pages 1 & 2 (A–D) are always required.
        if (report.Location is null) list.Add(new("A", "Section A (Location)", "Save the crash location and time."));
        if (report.Vehicles.Count == 0) list.Add(new("B", "Section B (Vehicles)", "Add at least one vehicle."));
        if (!report.Persons.Any(p => p.Role == PersonRole.Driver)) list.Add(new("C", "Section C (Driver)", "Add at least one driver."));
        if (report.Environment is null) list.Add(new("D", "Section D (Environment)", "Save the road and weather conditions."));

        // Rule 11: injury, pedestrian or dangerous goods -> contributory factors required.
        var injured = report.Persons.Any(p => p.InjurySeverityCode is "1" or "2" or "3");
        var pedestrian = report.Persons.Any(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist);
        var dangerousGoods = report.Vehicles.Any(v => v.DangerousGoods?.DangerousGoodsCarriedCode == "1");
        if ((injured || pedestrian || dangerousGoods) && report.ContributoryFactors.Count == 0)
        {
            var why = injured ? "someone was injured" : pedestrian ? "a pedestrian or cyclist was involved" : "dangerous goods were carried";
            list.Add(new("F", "Section F (Contributory Factors required by CR1 Rule 11)", $"Add at least one contributory factor: {why}."));
        }
        return list;
    }

    /// <summary>The labels as the submit error has always returned them (MissingSections).</summary>
    public static List<string> MissingSections(CrashReport report) => [.. Blockers(report).Select(b => b.Label)];
}
