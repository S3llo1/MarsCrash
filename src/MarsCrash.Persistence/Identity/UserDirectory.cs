using MarsCrash.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Persistence.Identity;

/// <summary>Names from the Identity users table, one query per call.</summary>
public sealed class UserDirectory(MarsCrashDbContext db) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email })
            .ToListAsync(ct);
        return rows.ToDictionary(
            u => u.Id,
            u => $"{u.FirstName} {u.LastName}".Trim() is { Length: > 0 } name ? name : u.Email ?? "Unknown user");
    }
}
