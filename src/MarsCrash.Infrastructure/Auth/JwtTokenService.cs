using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MarsCrash.Infrastructure.Auth;

public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public (string AccessToken, DateTimeOffset ExpiresAtUtc) CreateAccessToken(
        Guid userId,
        string email,
        string idNumber,
        IReadOnlyList<string> roles,
        UserScopeLevel? scopeLevel,
        int? provinceId,
        Guid? districtId,
        Guid? officeId)
    {
        var key = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is missing.");
        var issuer = configuration["Jwt:Issuer"] ?? "MarsCrash.Api";
        var audience = configuration["Jwt:Audience"] ?? "MarsCrash.Clients";
        var minutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var m) ? m : 30;

        var expires = DateTimeOffset.UtcNow.AddMinutes(minutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new("id_number", idNumber),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        if (scopeLevel.HasValue) claims.Add(new Claim("scope_level", scopeLevel.Value.ToString()));
        if (provinceId.HasValue) claims.Add(new Claim("province_id", provinceId.Value.ToString()));
        if (districtId.HasValue) claims.Add(new Claim("district_id", districtId.Value.ToString()));
        if (officeId.HasValue) claims.Add(new Claim("office_id", officeId.Value.ToString()));

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}