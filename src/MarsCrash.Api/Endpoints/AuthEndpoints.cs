using System.Security.Cryptography;
using System.Text;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Auth;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Api.Endpoints;

public sealed record RegisterRequest(
    string IdNumber,
    string CellNumber,
    string Email,
    string? Password,
    string FirstName,
    string LastName,
    string Initials,
    OtpChannel PreferredChannel = OtpChannel.Email);

public sealed record VerifyOtpRequest(string Identifier, string OtpCode, string? NewPassword);
public sealed record LoginRequest(string Identifier, string Password); // Identifier = ID Number OR Email
public sealed record RefreshRequest(string RefreshToken);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication & POPIA OTP");

        // 1. REGISTER (Inactive by default + POPIA anti-enumeration)
        group.MapPost("/register", async (
            RegisterRequest req,
            UserManager<ApplicationUser> userManager,
            IRepository<OtpVerification, Guid> otpRepo,
            IUnitOfWork uow,
            IOtpSender otpSender,
            CancellationToken ct) =>
        {
            var idNum = req.IdNumber.Trim();
            var cell = req.CellNumber.Trim();
            var email = req.Email.Trim().ToLowerInvariant();

            // Check if ID, Email, or Cell already exists
            var existing = await userManager.Users.FirstOrDefaultAsync(
                u => u.IdNumber == idNum || u.Email == email || u.CellNumber == cell, ct);

            if (existing is not null)
            {
                // POPIA RULE: Never reveal which field existed! Send OTP ONLY to existing user's verified contact.
                var otp = GenerateSixDigitOtp();
                var target = req.PreferredChannel == OtpChannel.Sms ? existing.CellNumber : existing.Email!;
                await otpRepo.AddAsync(new OtpVerification(
                    Guid.NewGuid(), existing.Id, req.PreferredChannel, OtpPurpose.PopiaAccountRecovery,
                    Sha256(otp), DateTimeOffset.UtcNow.AddMinutes(10)), ct);
                await uow.SaveChangesAsync(ct);

                await otpSender.SendOtpAsync(req.PreferredChannel, target, otp, OtpPurpose.PopiaAccountRecovery, ct);
                return Results.Accepted(value: new { message = "If your details require verification, an OTP has been sent to the registered contact." });
            }

            var newUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                IdNumber = idNum,
                CellNumber = cell,
                FirstName = req.FirstName.Trim(),
                LastName = req.LastName.Trim(),
                Initials = req.Initials.Trim().ToUpperInvariant(),
                IsActivated = false
            };

            IdentityResult createResult = string.IsNullOrWhiteSpace(req.Password)
                ? await userManager.CreateAsync(newUser)
                : await userManager.CreateAsync(newUser, req.Password);

            if (!createResult.Succeeded)
                return Results.ValidationProblem(createResult.Errors.ToDictionary(e => e.Code, e => new[] { e.Description }));

            await userManager.AddToRoleAsync(newUser, Roles.Citizen);

            var code = GenerateSixDigitOtp();
            var dest = req.PreferredChannel == OtpChannel.Sms ? cell : email;
            await otpRepo.AddAsync(new OtpVerification(
                Guid.NewGuid(), newUser.Id, req.PreferredChannel, OtpPurpose.RegistrationActivation,
                Sha256(code), DateTimeOffset.UtcNow.AddMinutes(10)), ct);
            await uow.SaveChangesAsync(ct);

            await otpSender.SendOtpAsync(req.PreferredChannel, dest, code, OtpPurpose.RegistrationActivation, ct);
            return Results.Accepted(value: new { message = "Account created in pending state. Enter the OTP sent to activate your login." });
        });

        // 2. VERIFY OTP -> Activate Account (+ Set Password if skipped) -> Issue JWT
        group.MapPost("/verify-otp", async (
            VerifyOtpRequest req,
            UserManager<ApplicationUser> userManager,
            IRepository<OtpVerification, Guid> otpRepo,
            IRepository<RefreshToken, Guid> refreshRepo,
            IReadRepository<UserOfficeAssignment, Guid> officeRepo,
            IUnitOfWork uow,
            IJwtTokenService jwtService,
            CancellationToken ct) =>
        {
            var identifier = req.Identifier.Trim();
            var user = await userManager.Users.FirstOrDefaultAsync(
                u => u.IdNumber == identifier || u.Email == identifier.ToLowerInvariant(), ct);

            if (user is null) return Results.BadRequest(new { error = "Invalid verification request." });

            var otps = await otpRepo.ListAsync(new ActiveOtpForUserSpec(user.Id), ct);
            var latestOtp = otps.FirstOrDefault();

            if (latestOtp is null || latestOtp.ExpiresAtUtc < DateTimeOffset.UtcNow || latestOtp.AttemptCount >= 5)
                return Results.BadRequest(new { error = "OTP expired or exceeded attempts. Please request a new one." });

            if (latestOtp.OtpHash != Sha256(req.OtpCode.Trim()))
            {
                latestOtp.RegisterFailedAttempt();
                otpRepo.Update(latestOtp);
                await uow.SaveChangesAsync(ct);
                return Results.BadRequest(new { error = "Incorrect OTP code." });
            }

            // If user registered without a password ("Maybe Password"), require/set it now
            if (!await userManager.HasPasswordAsync(user))
            {
                if (string.IsNullOrWhiteSpace(req.NewPassword))
                    return Results.BadRequest(new { code = "PasswordRequired", error = "Please supply a password to complete activation." });

                var pwdRes = await userManager.AddPasswordAsync(user, req.NewPassword);
                if (!pwdRes.Succeeded)
                    return Results.ValidationProblem(pwdRes.Errors.ToDictionary(e => e.Code, e => new[] { e.Description }));
            }

            latestOtp.MarkUsed();
            otpRepo.Update(latestOtp);

            user.IsActivated = true;
            user.EmailConfirmed = true;
            user.PhoneNumberConfirmed = true;
            await userManager.UpdateAsync(user);

            return Results.Ok(await IssueTokensAsync(user, userManager, officeRepo, refreshRepo, uow, jwtService, ct));
        });

        group.MapPost("/login", async (
            LoginRequest req,
            UserManager<ApplicationUser> userManager,
            IRepository<RefreshToken, Guid> refreshRepo,
            IReadRepository<UserOfficeAssignment, Guid> officeRepo,
            IUnitOfWork uow,
            IJwtTokenService jwtService,
            CancellationToken ct) =>
        {
            var identifier = req.Identifier.Trim();
            var user = await userManager.Users.FirstOrDefaultAsync(
                u => u.IdNumber == identifier || u.Email == identifier.ToLowerInvariant(), ct);

            if (user is null) return Results.Unauthorized();

            // FIX: failed attempts now count towards Identity lockout (was unlimited guessing).
            if (await userManager.IsLockedOutAsync(user))
                return Results.Json(
                    new { code = "AccountLocked", error = "Too many failed attempts. Try again later." },
                    statusCode: StatusCodes.Status423Locked);

            if (!await userManager.CheckPasswordAsync(user, req.Password))
            {
                await userManager.AccessFailedAsync(user);
                return Results.Unauthorized();
            }
            await userManager.ResetAccessFailedCountAsync(user);

            if (!user.IsActivated)
                return Results.Json(
                    new { code = "AccountPendingActivation", error = "Account is inactive. Please verify your OTP first." },
                    statusCode: StatusCodes.Status403Forbidden);

            return Results.Ok(await IssueTokensAsync(user, userManager, officeRepo, refreshRepo, uow, jwtService, ct));
        });

        group.MapPost("/refresh", async (
            RefreshRequest req,
            UserManager<ApplicationUser> userManager,
            IRepository<RefreshToken, Guid> refreshRepo,
            IReadRepository<UserOfficeAssignment, Guid> officeRepo,
            IUnitOfWork uow,
            IJwtTokenService jwtService,
            CancellationToken ct) =>
        {
            var hash = Sha256(req.RefreshToken);
            var existing = await refreshRepo.FirstOrDefaultAsync(new RefreshTokenByHashSpec(hash), ct);
            if (existing is null || !existing.IsActive)
                return Results.Unauthorized();

            var user = await userManager.FindByIdAsync(existing.UserId.ToString());
            if (user is null || !user.IsActivated)
                return Results.Unauthorized();

            existing.Revoke();
            refreshRepo.Update(existing);

            return Results.Ok(await IssueTokensAsync(user, userManager, officeRepo, refreshRepo, uow, jwtService, ct));
        });

        group.MapGet("/me", (ICurrentUserContext current) =>
        {
            return Results.Ok(new
            {
                userId = current.UserId,
                idNumber = current.IdNumber,
                scopeLevel = current.ScopeLevel?.ToString(),
                provinceId = current.ProvinceId,
                districtId = current.DistrictId,
                authorityOfficeId = current.AuthorityOfficeId
            });
        }).RequireAuthorization();
    }

    private static async Task<object> IssueTokensAsync(
        ApplicationUser user,
        UserManager<ApplicationUser> userManager,
        IReadRepository<UserOfficeAssignment, Guid> officeRepo,
        IRepository<RefreshToken, Guid> refreshRepo,
        IUnitOfWork uow,
        IJwtTokenService jwtService,
        CancellationToken ct)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var assignment = await officeRepo.FirstOrDefaultAsync(new OfficeByUserSpec(user.Id), ct);

        var (accessToken, expiresAt) = jwtService.CreateAccessToken(
            user.Id, user.Email!, user.IdNumber, roles,
            assignment?.ScopeLevel, assignment?.ProvinceId, assignment?.DistrictId, assignment?.AuthorityOfficeId);

        var rawRefresh = jwtService.GenerateRefreshToken();
        await refreshRepo.AddAsync(new RefreshToken(
            Guid.NewGuid(), user.Id, Sha256(rawRefresh), DateTimeOffset.UtcNow.AddDays(14)), ct);
        await uow.SaveChangesAsync(ct);

        return new
        {
            accessToken,
            expiresAtUtc = expiresAt,
            refreshToken = rawRefresh,
            user = new { user.Id, user.IdNumber, user.Email, user.FirstName, user.LastName, user.Initials, roles }
        };
    }

    private static string GenerateSixDigitOtp() => RandomNumberGenerator.GetInt32(100000, 999999).ToString();
    private static string Sha256(string input) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    private sealed class ActiveOtpForUserSpec : BaseSpecification<OtpVerification>
    {
        public ActiveOtpForUserSpec(Guid userId)
        {
            Where(o => o.UserId == userId && !o.IsUsed);
            ApplyOrderByDescending(o => o.CreatedAtUtc);
            EnableTracking();
        }
    }

    private sealed class RefreshTokenByHashSpec : BaseSpecification<RefreshToken>
    {
        public RefreshTokenByHashSpec(string hash)
        {
            Where(r => r.TokenHash == hash);
            EnableTracking();
        }
    }

    private sealed class OfficeByUserSpec : BaseSpecification<UserOfficeAssignment>
    {
        public OfficeByUserSpec(Guid userId) => Where(a => a.UserId == userId);
    }
}