using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MarsCrash.Api.Realtime;

/// <summary>What clients receive on <c>ReportChanged</c>: enough to refresh a list; details are fetched as usual.</summary>
/// <param name="ByUserId">Who made the change, so an editor can tell its own saves from someone else's.</param>
public sealed record ReportChangedEvent(Guid Id, string MarsId, string Status, string Change, DateTimeOffset AtUtc, Guid? ByUserId);

/// <summary>
/// /hubs/reports — live report updates. Each connection joins the groups its jurisdiction covers, so a user only
/// hears about reports they are allowed to see (the same rules as the reports list).
/// </summary>
[Authorize]
public sealed class ReportsHub(ICurrentUserContext user) : Hub
{
    public const string Path = "/hubs/reports";
    public const string ReportChanged = "ReportChanged";

    public override async Task OnConnectedAsync()
    {
        foreach (var group in GroupsFor(user))
            await Groups.AddToGroupAsync(Context.ConnectionId, group);
        await base.OnConnectedAsync();
    }

    private static IEnumerable<string> GroupsFor(ICurrentUserContext u)
    {
        if (u.UserId is Guid id) yield return ReportGroups.User(id);
        switch (u.ScopeLevel)
        {
            case UserScopeLevel.National: yield return ReportGroups.National; break;
            case UserScopeLevel.Provincial when u.ProvinceId is int p: yield return ReportGroups.Province(p); break;
            case UserScopeLevel.District when u.DistrictId is Guid d: yield return ReportGroups.District(d); break;
            case UserScopeLevel.Station when u.AuthorityOfficeId is Guid o: yield return ReportGroups.Office(o); break;
        }
    }
}

public static class ReportGroups
{
    public const string National = "national";
    public static string Province(int id) => $"province:{id}";
    public static string District(Guid id) => $"district:{id}";
    public static string Office(Guid id) => $"office:{id}";
    public static string User(Guid id) => $"user:{id}";

    /// <summary>Every group whose members may see this report.</summary>
    public static IEnumerable<string> For(CrashReport r)
    {
        yield return National;
        yield return Province(r.ProvinceId);
        if (r.DistrictId is Guid d) yield return District(d);
        if (r.OccurredAtStationId is Guid occurred) yield return Office(occurred);
        if (r.ReportedAtOfficeId is Guid reported && reported != r.OccurredAtStationId) yield return Office(reported);
        if (r.CreatedByUserId is Guid owner) yield return User(owner);
    }
}

/// <summary>Sends report changes to the hub groups. Never throws: the save already succeeded.</summary>
public sealed class SignalRReportEventPublisher(
    IHubContext<ReportsHub> hub, ICurrentUserContext user, ILogger<SignalRReportEventPublisher> log) : IReportEventPublisher
{
    public async Task PublishAsync(CrashReport report, string change, CancellationToken ct = default)
    {
        try
        {
            var evt = new ReportChangedEvent(report.Id, report.MarsId, report.Status.ToString(), change, DateTimeOffset.UtcNow, user.UserId);
            await hub.Clients.Groups(ReportGroups.For(report).ToList()).SendAsync(ReportsHub.ReportChanged, evt, ct);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Could not publish {Change} for report {ReportId}", change, report.Id);
        }
    }
}
