using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Api.Services;

public sealed class HttpCurrentUserContext(IHttpContextAccessor accessor) : ICurrentUserContext
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public Guid? UserId => Guid.TryParse(
        User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.FindFirstValue(JwtRegisteredClaimNames.Sub),
        out var id) ? id : null;

    public string? IdNumber => User?.FindFirstValue("id_number");

    public UserScopeLevel? ScopeLevel => Enum.TryParse<UserScopeLevel>(User?.FindFirstValue("scope_level"), out var s) ? s : null;
    public int? ProvinceId => int.TryParse(User?.FindFirstValue("province_id"), out var p) ? p : null;
    public Guid? DistrictId => Guid.TryParse(User?.FindFirstValue("district_id"), out var d) ? d : null;
    public Guid? AuthorityOfficeId => Guid.TryParse(User?.FindFirstValue("office_id"), out var o) ? o : null;

    public bool IsInRole(string role) => User?.IsInRole(role) == true;
}