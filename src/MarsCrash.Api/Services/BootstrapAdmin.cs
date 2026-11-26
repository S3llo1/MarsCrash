using MarsCrash.Application.Common;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Api.Services;

/// <summary>Settings for the first national admin (section <c>BootstrapAdmin</c>; in Azure <c>BootstrapAdmin__Email</c> etc.).</summary>
public sealed class BootstrapAdminOptions
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? IdNumber { get; set; }
    public string? CellNumber { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

/// <summary>
/// Creates the first national admin on a new database, so someone can sign in and set up everyone else.
/// One-time by design: it does nothing once any national admin exists, so leftover settings can never
/// create a second admin or reset a password. Remove the settings (above all the password) after first sign-in.
/// </summary>
public static class BootstrapAdmin
{
    private const int MinPasswordLength = 12;

    public static async Task RunAsync(IServiceProvider services, IConfiguration config, ILogger log, CancellationToken ct = default)
    {
        var o = config.GetSection("BootstrapAdmin").Get<BootstrapAdminOptions>();
        if (string.IsNullOrWhiteSpace(o?.Email)) return; // not configured: the normal case

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<MarsCrashDbContext>();

        if ((await users.GetUsersInRoleAsync(Roles.NationalAdmin)).Count > 0)
        {
            log.LogWarning("BootstrapAdmin settings are still present but a national admin already exists: nothing was changed. Remove the BootstrapAdmin settings.");
            return;
        }

        var email = o.Email.Trim().ToLowerInvariant();
        var user = await users.FindByEmailAsync(email);

        if (user is null)
        {
            var problem = Validate(o);
            if (problem is not null)
            {
                log.LogError("BootstrapAdmin not created: {Problem}", problem);
                return;
            }

            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IdNumber = o.IdNumber!.Trim(),
                CellNumber = o.CellNumber?.Trim() ?? string.Empty,
                PhoneNumber = o.CellNumber?.Trim(),
                FirstName = o.FirstName!.Trim(),
                LastName = o.LastName!.Trim(),
                Initials = o.FirstName!.Trim()[..1].ToUpperInvariant(),
                IsActivated = true, // created by the operator, so no activation PIN is needed
            };
            var created = await users.CreateAsync(user, o.Password!);
            if (!created.Succeeded)
            {
                log.LogError("BootstrapAdmin not created: {Errors}", string.Join(" ", created.Errors.Select(e => e.Description)));
                return;
            }
        }
        else if (!user.IsActivated)
        {
            // An unactivated sign-up with this email was never verified by its owner: do not promote it.
            log.LogError("BootstrapAdmin: an unactivated account already uses {Email}; activate it or choose another email.", email);
            return;
        }
        // An existing, activated account is promoted as it is; its password is left unchanged.

        if (!await users.IsInRoleAsync(user, Roles.NationalAdmin))
        {
            var added = await users.AddToRoleAsync(user, Roles.NationalAdmin);
            if (!added.Succeeded)
            {
                log.LogError("BootstrapAdmin role not granted: {Errors}", string.Join(" ", added.Errors.Select(e => e.Description)));
                return;
            }
        }

        // Exactly one assignment, national scope (the same rule as the admin Users page).
        var existing = await db.UserOfficeAssignments.Where(a => a.UserId == user.Id).ToListAsync(ct);
        db.UserOfficeAssignments.RemoveRange(existing);
        db.UserOfficeAssignments.Add(new UserOfficeAssignment(Guid.NewGuid(), user.Id, UserScopeLevel.National));
        await db.SaveChangesAsync(ct);

        log.LogWarning("BootstrapAdmin: {Email} is now the national admin. Remove the BootstrapAdmin settings now.", email);
    }

    private static string? Validate(BootstrapAdminOptions o)
    {
        if (string.IsNullOrWhiteSpace(o.Password) || o.Password.Length < MinPasswordLength)
            return $"BootstrapAdmin:Password must be at least {MinPasswordLength} characters.";
        if (string.IsNullOrWhiteSpace(o.IdNumber) || o.IdNumber.Trim().Length != 13 || !o.IdNumber.Trim().All(char.IsAsciiDigit))
            return "BootstrapAdmin:IdNumber must be a 13-digit SA ID number (sign-in uses it).";
        if (string.IsNullOrWhiteSpace(o.FirstName) || string.IsNullOrWhiteSpace(o.LastName))
            return "BootstrapAdmin:FirstName and LastName are required.";
        return null;
    }
}
