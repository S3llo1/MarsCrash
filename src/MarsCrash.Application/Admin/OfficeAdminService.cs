using System.Text.RegularExpressions;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Lookups;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using Microsoft.Extensions.Caching.Memory;

namespace MarsCrash.Application.Admin;

public interface IOfficeAdminService
{
    Task<PagedResponse<AdminOfficeResponse>> ListAsync(AdminOfficeQuery query, CancellationToken ct);
    Task<ServiceResult<AdminOfficeResponse>> CreateAsync(SaveOfficeRequest request, CancellationToken ct);
    Task<ServiceResult<AdminOfficeResponse>> UpdateAsync(Guid id, SaveOfficeRequest request, CancellationToken ct);
    Task<ServiceResult<AdminOfficeResponse>> SetActiveAsync(Guid id, bool active, CancellationToken ct);
}

/// <summary>
/// Keeps the SAPS / metro-police office list current without a release. National admins manage every province;
/// other admins only the province they are assigned to. Offices are deactivated, never deleted.
/// </summary>
public sealed class OfficeAdminService(
    ICurrentUserContext user,
    IRepository<AuthorityOffice, Guid> offices,
    IReadRepository<District, Guid> districts,
    IUnitOfWork uow,
    IMemoryCache cache) : IOfficeAdminService
{
    private const int MaxPageSize = 100;

    private bool IsNational => user.IsInRole(Roles.NationalAdmin);
    private bool MayManage(int provinceId) => IsNational || user.ProvinceId == provinceId;

    public async Task<PagedResponse<AdminOfficeResponse>> ListAsync(AdminOfficeQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, MaxPageSize);
        IEnumerable<AuthorityOffice> list = await offices.ListAsync(new AllOfficesWithDistrictSpec(), ct);

        if (!IsNational && user.ProvinceId is int own) list = list.Where(o => o.District?.ProvinceId == own);
        if (q.ProvinceId is int p) list = list.Where(o => o.District?.ProvinceId == p);
        if (!q.IncludeInactive) list = list.Where(o => o.IsActive);
        if (Enum.TryParse<OfficeType>(q.Type, true, out var type)) list = list.Where(o => o.OfficeType == type);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            list = list.Where(o => o.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.StationCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (o.District?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = list.OrderBy(o => o.District?.ProvinceId).ThenBy(o => o.Name).ToList();
        return new PagedResponse<AdminOfficeResponse>(
            [.. ordered.Skip((page - 1) * size).Take(size).Select(ToResponse)], page, size, ordered.Count);
    }

    public async Task<ServiceResult<AdminOfficeResponse>> CreateAsync(SaveOfficeRequest req, CancellationToken ct)
    {
        var district = await districts.GetByIdAsync(req.DistrictId, ct);
        if (district is null) return ServiceResult<AdminOfficeResponse>.Invalid("Choose the municipality the office is in.");
        if (!MayManage(district.ProvinceId)) return ServiceResult<AdminOfficeResponse>.Forbidden("You can only manage offices in your own province.");
        if (!Enum.TryParse<OfficeType>(req.OfficeType, true, out var type)) return ServiceResult<AdminOfficeResponse>.Invalid("Office type must be Saps or Mmt.");

        var all = await offices.ListAsync(new AllOfficesWithDistrictSpec(), ct);
        var code = string.IsNullOrWhiteSpace(req.StationCode) ? NewCode(type, district.Code, req.Name, all) : req.StationCode.Trim().ToUpperInvariant();
        if (all.Any(o => string.Equals(o.StationCode, code, StringComparison.OrdinalIgnoreCase)))
            return ServiceResult<AdminOfficeResponse>.Conflict($"Station code {code} is already in use.");

        var office = new AuthorityOffice(Guid.NewGuid(), district.Id, type, code, req.Name.Trim(), req.Latitude, req.Longitude);
        await offices.AddAsync(office, ct);
        await uow.SaveChangesAsync(ct);
        LookupService.InvalidateOffices(cache);
        return ServiceResult<AdminOfficeResponse>.Created(ToResponse(office, district));
    }

    public async Task<ServiceResult<AdminOfficeResponse>> UpdateAsync(Guid id, SaveOfficeRequest req, CancellationToken ct)
    {
        var office = await offices.FirstOrDefaultAsync(new OfficeByIdSpec(id), ct);
        if (office is null) return ServiceResult<AdminOfficeResponse>.NotFound("Office not found.");
        var district = await districts.GetByIdAsync(req.DistrictId, ct);
        if (district is null) return ServiceResult<AdminOfficeResponse>.Invalid("Choose the municipality the office is in.");
        if (!MayManage(office.District!.ProvinceId) || !MayManage(district.ProvinceId))
            return ServiceResult<AdminOfficeResponse>.Forbidden("You can only manage offices in your own province.");
        if (!Enum.TryParse<OfficeType>(req.OfficeType, true, out var type)) return ServiceResult<AdminOfficeResponse>.Invalid("Office type must be Saps or Mmt.");

        office.Update(district.Id, type, req.Name.Trim(), req.Latitude, req.Longitude);
        offices.Update(office);
        await uow.SaveChangesAsync(ct);
        LookupService.InvalidateOffices(cache);
        return ServiceResult<AdminOfficeResponse>.Ok(ToResponse(office, district));
    }

    public async Task<ServiceResult<AdminOfficeResponse>> SetActiveAsync(Guid id, bool active, CancellationToken ct)
    {
        var office = await offices.FirstOrDefaultAsync(new OfficeByIdSpec(id), ct);
        if (office is null) return ServiceResult<AdminOfficeResponse>.NotFound("Office not found.");
        if (!MayManage(office.District!.ProvinceId)) return ServiceResult<AdminOfficeResponse>.Forbidden("You can only manage offices in your own province.");

        office.SetActive(active);
        offices.Update(office);
        await uow.SaveChangesAsync(ct);
        LookupService.InvalidateOffices(cache);
        return ServiceResult<AdminOfficeResponse>.Ok(ToResponse(office));
    }

    private static AdminOfficeResponse ToResponse(AuthorityOffice o) => ToResponse(o, o.District!);

    private static AdminOfficeResponse ToResponse(AuthorityOffice o, District d) => new(
        o.Id, o.StationCode, o.Name, o.OfficeType.ToString(), o.IsActive, d.Id, d.Name, d.ProvinceId, o.Latitude, o.Longitude);

    /// <summary>SAPS-GP-SANDTON style codes, unique.</summary>
    private static string NewCode(OfficeType type, string districtCode, string name, IEnumerable<AuthorityOffice> existing)
    {
        var prov = districtCode.Split('-')[0];
        var slug = Regex.Replace(Regex.Replace(name.ToUpperInvariant(), @"\b(SAPS|POLICE STATION|POLICE|STATION)\b", ""), "[^A-Z0-9]+", "-").Trim('-');
        var stem = $"{(type == OfficeType.Saps ? "SAPS" : "MMT")}-{prov}-{(slug.Length > 18 ? slug[..18] : slug)}".TrimEnd('-');
        var taken = existing.Select(o => o.StationCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var code = stem;
        for (var i = 2; taken.Contains(code); i++) code = $"{stem}-{i}";
        return code;
    }

    private sealed class AllOfficesWithDistrictSpec : BaseSpecification<AuthorityOffice>
    {
        public AllOfficesWithDistrictSpec() => AddInclude(o => o.District!);
    }

    private sealed class OfficeByIdSpec : BaseSpecification<AuthorityOffice>
    {
        public OfficeByIdSpec(Guid id)
        {
            Where(o => o.Id == id);
            AddInclude(o => o.District!);
            EnableTracking();
        }
    }
}
