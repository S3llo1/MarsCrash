using MarsCrash.Domain.Common;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Domain.Organization;

public sealed class Province : EntityBase<int>
{
    private Province() { }
    public Province(int id, string code, string name) { Id = id; Code = code; Name = name; }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ICollection<District> Districts { get; private set; } = [];
}

public sealed class District : EntityBase<Guid>
{
    private District() { }
    public District(Guid id, int provinceId, string code, string name)
    {
        Id = id; ProvinceId = provinceId; Code = code; Name = name;
    }

    public int ProvinceId { get; private set; }
    public Province? Province { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ICollection<AuthorityOffice> Offices { get; private set; } = [];

    public void Rename(string name) => Name = name;
}

public sealed class AuthorityOffice : EntityBase<Guid>
{
    private AuthorityOffice() { }
    public AuthorityOffice(Guid id, Guid districtId, OfficeType officeType, string stationCode, string name, 
        double? lat = null, double? lng = null)
    {
        Id = id; DistrictId = districtId; OfficeType = officeType; StationCode = stationCode; Name = name;
        Latitude = lat; Longitude = lng;
    }

    public Guid DistrictId { get; private set; }
    public District? District { get; private set; }
    public OfficeType OfficeType { get; private set; }
    public string StationCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Corrects the office details (admin edit or a reference-data refresh).</summary>
    public void Update(Guid districtId, OfficeType officeType, string name, double? lat, double? lng)
    {
        DistrictId = districtId; OfficeType = officeType; Name = name; Latitude = lat; Longitude = lng;
    }

    /// <summary>Closed or merged stations are deactivated, never deleted: old reports still point at them.</summary>
    public void SetActive(bool active) => IsActive = active;
}

public sealed class UserOfficeAssignment : AuditableEntity<Guid>
{
    private UserOfficeAssignment() { }
    public UserOfficeAssignment(Guid id, Guid userId, UserScopeLevel scopeLevel, int? provinceId = null, 
        Guid? districtId = null, Guid? officeId = null)
    {
        Id = id; UserId = userId; ScopeLevel = scopeLevel;
        ProvinceId = provinceId; DistrictId = districtId; AuthorityOfficeId = officeId;
    }

    public Guid UserId { get; private set; }
    public UserScopeLevel ScopeLevel { get; private set; }
    public int? ProvinceId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public Guid? AuthorityOfficeId { get; private set; }
}

public sealed class LookupCode : EntityBase<int>
{
    private LookupCode() { }
    public LookupCode(string category, string code, string label, int sortOrder)
    {
        Category = category; Code = code; Label = label; SortOrder = sortOrder;
    }

    public string Category { get; private set; } = string.Empty; // e.g. VehicleType, CrashType, DamageZone
    public string Code { get; private set; } = string.Empty;
    public string Label { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}

public sealed class SystemSetting : EntityBase<string>
{
    private SystemSetting() { }
    public SystemSetting(string key, string value, string description) { Id = key; Value = value; Description = description; }

    public string Value { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public void UpdateValue(string value) => Value = value;
}