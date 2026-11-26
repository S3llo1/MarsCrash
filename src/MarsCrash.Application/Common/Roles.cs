namespace MarsCrash.Application.Common;

/// <summary>Role names in one place. Use <see cref="Officials"/> wherever officers and admins share access.</summary>
public static class Roles
{
    public const string Citizen = "Citizen";
    public const string Officer = "Officer";
    public const string DistrictAdmin = "DistrictAdmin";
    public const string NationalAdmin = "NationalAdmin";

    public static readonly string[] Officials = [Officer, DistrictAdmin, NationalAdmin];
    public static readonly string[] Admins = [DistrictAdmin, NationalAdmin];
    public static readonly string[] Assignable = [Citizen, Officer, DistrictAdmin, NationalAdmin];
}
