using Microsoft.AspNetCore.Identity;

namespace MarsCrash.Persistence.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string IdNumber { get; set; } = string.Empty;
    public string CellNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public bool IsActivated { get; set; } // False by default until OTP validated
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}