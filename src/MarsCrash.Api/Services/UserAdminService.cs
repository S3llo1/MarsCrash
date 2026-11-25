using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Admin;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Api.Services;

/// <summary>
/// Users list and role/jurisdiction assignment. Lives in Api because it needs UserManager.
/// National admins see and manage everyone; other admins only their own area plus users not yet assigned.
/// </summary>
public sealed class UserAdminService(
    ICurrentUserContext currentUser,
    UserManager<ApplicationUser> userManager,
    MarsCrashDbContext db,
    IRepository<UserOfficeAssignment, Guid> assignments,
    IUnitOfWork uow) : IUserAdminService
{
    private const int MaxPageSize = 100;
    private static readonly string[] AdminRoles = Roles.Admins;

    private bool IsNationalAdmin => currentUser.IsInRole(Roles.NationalAdmin);

    // ───────────── List ─────────────

    /// <summary>
    /// FIX: used to return the latest 100 users nationally to any admin, with no search.
    /// Now scoped, searchable, filterable, paged, and each row carries the user's role and office.
    /// </summary>
    public async Task<PagedResponse<AdminUserResponse>> ListAsync(AdminUserQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var now = DateTimeOffset.UtcNow;

        var userRoles = db.Set<IdentityUserRole<Guid>>();
        var roles = db.Set<IdentityRole<Guid>>();
        var allAssignments = db.Set<UserOfficeAssignment>();
        var users = userManager.Users.AsNoTracking();

        if (!IsNationalAdmin)
        {
            var scoped = ScopedAssignments();
            users = users.Where(u => scoped.Any(a => a.UserId == u.Id) || !allAssignments.Any(a => a.UserId == u.Id));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            users = users.Where(u =>
                u.IdNumber.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.LastName != null && u.LastName.Contains(term)));
        }

        users = query.Filter?.Trim().ToLowerInvariant() switch
        {
            "needs-office" => users.Where(u => !allAssignments.Any(a => a.UserId == u.Id)),
            "officers" => users.Where(u => UsersInRoles(Roles.Officer).Contains(u.Id)),
            "admins" => users.Where(u => UsersInRoles(AdminRoles).Contains(u.Id)),
            "locked" => users.Where(u => u.LockoutEnd != null && u.LockoutEnd > now),
            _ => users,
        };

        var total = await users.CountAsync(ct);
        var rows = await users
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(u => new
            {
                u.Id,
                u.IdNumber,
                u.Email,
                u.FirstName,
                u.LastName,
                u.IsActivated,
                Locked = u.LockoutEnd != null && u.LockoutEnd > now,
                Role = (from ur in userRoles
                        join r in roles on ur.RoleId equals r.Id
                        where ur.UserId == u.Id
                        select r.Name).FirstOrDefault(),
                Office = allAssignments.Where(a => a.UserId == u.Id)
                    .Select(a => new { a.ScopeLevel, a.ProvinceId, a.DistrictId, a.AuthorityOfficeId })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new AdminUserResponse(
            r.Id, r.IdNumber, r.Email, r.FirstName, r.LastName, r.IsActivated, r.Locked,
            r.Role, r.Office?.ScopeLevel.ToString(), r.Office?.ProvinceId, r.Office?.DistrictId, r.Office?.AuthorityOfficeId)).ToList();

        return new PagedResponse<AdminUserResponse>(items, page, size, total);
    }

    private IQueryable<Guid> UsersInRoles(params string[] names) =>
        from ur in db.Set<IdentityUserRole<Guid>>()
        join r in db.Set<IdentityRole<Guid>>() on ur.RoleId equals r.Id
        where names.Contains(r.Name!)
        select ur.UserId;

    // ───────────── Assign role + office ─────────────

    public async Task<ServiceResult<OfficeAssignedResponse>> AssignOfficeAsync(Guid userId, AssignUserOfficeRequest req, CancellationToken ct)
    {
        if (currentUser.UserId is null) return ServiceResult<OfficeAssignedResponse>.Unauthorized();

        var invalid = Validate(req);
        if (invalid is not null) return ServiceResult<OfficeAssignedResponse>.Invalid(invalid);

        if (userId == currentUser.UserId)
            return ServiceResult<OfficeAssignedResponse>.Forbidden("You cannot change your own role or office.");

        var notAllowed = CheckGrant(req);
        if (notAllowed is not null) return ServiceResult<OfficeAssignedResponse>.Forbidden(notAllowed);

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return ServiceResult<OfficeAssignedResponse>.NotFound("User not found.");

        var existing = await assignments.ListAsync(new AssignmentsByUserSpec(userId), ct);

        // A non-national admin may not take over someone already assigned outside their area.
        if (!IsNationalAdmin && existing.Count > 0 && !existing.All(InMyArea))
            return ServiceResult<OfficeAssignedResponse>.Forbidden("This user is assigned outside your area.");

        // FIX: roles only ever got added, so a demoted admin kept admin rights. The user now holds exactly the assigned role.
        var currentRoles = await userManager.GetRolesAsync(user);
        var toRemove = currentRoles.Where(r => Roles.Assignable.Contains(r) && r != req.Role).ToList();
        if (toRemove.Count > 0)
        {
            var removed = await userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removed.Succeeded) return ServiceResult<OfficeAssignedResponse>.Invalid(IdentityError(removed));
        }
        if (!currentRoles.Contains(req.Role))
        {
            var added = await userManager.AddToRoleAsync(user, req.Role);
            if (!added.Succeeded) return ServiceResult<OfficeAssignedResponse>.Invalid(IdentityError(added));
        }

        // FIX: every call added another assignment row and login picks one at random. Now it is replaced.
        foreach (var old in existing) assignments.Remove(old);
        await assignments.AddAsync(new UserOfficeAssignment(
            Guid.NewGuid(), userId, req.ScopeLevel, req.ProvinceId, req.DistrictId, req.AuthorityOfficeId), ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<OfficeAssignedResponse>.Ok(new(userId, req.Role, req.ScopeLevel.ToString()));
    }

    // ───────────── Rules ─────────────

    private static string? Validate(AssignUserOfficeRequest req)
    {
        if (!Roles.Assignable.Contains(req.Role)) return $"Unknown role '{req.Role}'.";
        return req.ScopeLevel switch
        {
            UserScopeLevel.Provincial when req.ProvinceId is null => "ProvinceId is required for provincial scope.",
            UserScopeLevel.District when req.DistrictId is null => "DistrictId is required for district scope.",
            UserScopeLevel.Station when req.AuthorityOfficeId is null => "AuthorityOfficeId is required for station scope.",
            _ => null,
        };
    }

    /// <summary>What the signed-in admin may hand out. National admins may grant anything.</summary>
    private string? CheckGrant(AssignUserOfficeRequest req)
    {
        if (IsNationalAdmin) return null;

        if (AdminRoles.Contains(req.Role)) return "Only a national admin can grant admin roles.";
        if (req.ScopeLevel is UserScopeLevel.National) return "Only a national admin can grant national scope.";

        return currentUser.ScopeLevel switch
        {
            UserScopeLevel.Provincial when req.ProvinceId != currentUser.ProvinceId
                => "You can only assign users within your own province.",
            UserScopeLevel.District when req.ScopeLevel == UserScopeLevel.Provincial || req.DistrictId != currentUser.DistrictId
                => "You can only assign users within your own district.",
            UserScopeLevel.Station or null
                => "Your account has no district or province to assign users to.",
            _ => null,
        };
    }

    private bool InMyArea(UserOfficeAssignment a) => currentUser.ScopeLevel switch
    {
        UserScopeLevel.National => true,
        UserScopeLevel.Provincial => a.ProvinceId == currentUser.ProvinceId,
        UserScopeLevel.District => a.DistrictId == currentUser.DistrictId,
        _ => false,
    };

    private IQueryable<UserOfficeAssignment> ScopedAssignments()
    {
        var set = db.Set<UserOfficeAssignment>().AsNoTracking();
        var provinceId = currentUser.ProvinceId;
        var districtId = currentUser.DistrictId;
        return currentUser.ScopeLevel switch
        {
            UserScopeLevel.Provincial => set.Where(a => a.ProvinceId == provinceId),
            UserScopeLevel.District => set.Where(a => a.DistrictId == districtId),
            _ => set.Where(_ => false),
        };
    }

    private static string IdentityError(IdentityResult r) => string.Join(" ", r.Errors.Select(e => e.Description));

    private sealed class AssignmentsByUserSpec : BaseSpecification<UserOfficeAssignment>
    {
        public AssignmentsByUserSpec(Guid userId)
        {
            Where(a => a.UserId == userId);
            EnableTracking();
        }
    }
}
