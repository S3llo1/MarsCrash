using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Persistence.Seed;

public static class MarsCrashSeeder
{
    public static async Task SeedAsync(MarsCrashDbContext db, RoleManager<IdentityRole<Guid>> roleManager, CancellationToken ct = default)
    {
        // 1. Seed Roles
        string[] roles = ["Citizen", "Officer", "DistrictAdmin", "NationalAdmin"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        // 2. Seed System Settings (3-day default expiry)
        if (!await db.SystemSettings.AnyAsync(ct))
        {
            db.SystemSettings.AddRange(
                new SystemSetting("DraftExpiryDays", "3", "Number of days unsubmitted CR1 drafts remain active before expiring."),
                new SystemSetting("OtpExpiryMinutes", "10", "OTP validity window in minutes."),
                new SystemSetting("MaxUploadMb", "15", "Maximum upload file size in megabytes.")
            );
            await db.SaveChangesAsync(ct);
        }

        // 3. Seed 9 Provinces (CR1 Page 1 Codes 1..9) & Sample Districts/Offices
        if (!await db.Provinces.AnyAsync(ct))
        {
            db.Provinces.AddRange(
                new Province(1, "EC", "Eastern Cape"),
                new Province(2, "FS", "Free State"),
                new Province(3, "GP", "Gauteng"),
                new Province(4, "KZN", "KwaZulu-Natal"),
                new Province(5, "MP", "Mpumalanga"),
                new Province(6, "NW", "North West"),
                new Province(7, "NC", "Northern Cape"),
                new Province(8, "LM", "Limpopo"),
                new Province(9, "WC", "Western Cape")
            );

            var tshwaneId = Guid.Parse("10000000-0000-0000-0000-000000000001");
            var jhbId = Guid.Parse("10000000-0000-0000-0000-000000000002");
            var cptId = Guid.Parse("10000000-0000-0000-0000-000000000003");

            db.Districts.AddRange(
                new District(tshwaneId, 3, "GP-TSH", "City of Tshwane Metro"),
                new District(jhbId, 3, "GP-JHB", "City of Johannesburg Metro"),
                new District(cptId, 9, "WC-CPT", "City of Cape Town Metro")
            );

            db.AuthorityOffices.AddRange(
                new AuthorityOffice(Guid.Parse("20000000-0000-0000-0000-000000000001"), tshwaneId, OfficeType.Saps, "SAPS-GP-SUN", "Sunnyside SAPS", -25.7525, 28.2044),
                new AuthorityOffice(Guid.Parse("20000000-0000-0000-0000-000000000002"), jhbId, OfficeType.Saps, "SAPS-GP-MID", "Midrand SAPS", -25.9992, 28.1263),
                new AuthorityOffice(Guid.Parse("20000000-0000-0000-0000-000000000003"), jhbId, OfficeType.Mmt, "MMT-GP-JHB", "Johannesburg Metro Police (MMT)", -26.2041, 28.0473),
                new AuthorityOffice(Guid.Parse("20000000-0000-0000-0000-000000000004"), cptId, OfficeType.Saps, "SAPS-WC-CPT", "Cape Town Central SAPS", -33.9249, 18.4241)
            );
            await db.SaveChangesAsync(ct);
        }

        // 3b. National SAPS / metro-police office list (versioned reference file, upserted by code on every start)
        await ReferenceData.AuthorityOfficeImporter.ImportAsync(db, ct);

        // 4. Seed Core CR1 Lookup Codes (DRY across API, Angular & Flutter)
        if (!await db.LookupCodes.AnyAsync(ct))
        {
            db.LookupCodes.AddRange(
                // Vehicle Types (CR1 Page 2)
                new LookupCode("VehicleType", "01", "Motor car or station wagon", 1),
                new LookupCode("VehicleType", "02", "Sports Utility Vehicle (SUV)", 2),
                new LookupCode("VehicleType", "03", "Combi / minibus", 3),
                new LookupCode("VehicleType", "07", "Light delivery vehicle", 7),
                new LookupCode("VehicleType", "10", "Truck: articulated", 10),
                new LookupCode("VehicleType", "12", "Motorcycle 125cc and under", 12),
                new LookupCode("VehicleType", "98", "Other (Specify)", 98),

                // Crash Types (CR1 Page 2)
                new LookupCode("CrashType", "1", "Head / rear end", 1),
                new LookupCode("CrashType", "2", "Head on", 2),
                new LookupCode("CrashType", "3", "Sideswipe: opposite directions", 3),
                new LookupCode("CrashType", "4", "Sideswipe: same direction", 4),
                new LookupCode("CrashType", "6", "Overturned", 6),
                new LookupCode("CrashType", "8", "Crash with pedestrian", 8),
                new LookupCode("CrashType", "11", "Crash with fixed object", 11),

                // Injury Severity (CR1 Page 1 & 3)
                new LookupCode("InjurySeverity", "1", "Fatal", 1),
                new LookupCode("InjurySeverity", "2", "Serious", 2),
                new LookupCode("InjurySeverity", "3", "Slight", 3),
                new LookupCode("InjurySeverity", "4", "No injury", 4),

                // Licence Codes (CR1 Page 1)
                new LookupCode("LicenceCode", "A1", "A1", 1),
                new LookupCode("LicenceCode", "A", "A", 2),
                new LookupCode("LicenceCode", "B", "B", 3),
                new LookupCode("LicenceCode", "EB", "EB", 4),
                new LookupCode("LicenceCode", "C1", "C1", 5),
                new LookupCode("LicenceCode", "C", "C", 6),
                new LookupCode("LicenceCode", "EC1", "EC1", 7),
                new LookupCode("LicenceCode", "EC", "EC", 8)
            );
            await db.SaveChangesAsync(ct);
        }
    }
}