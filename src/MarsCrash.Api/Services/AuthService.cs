using System.Security.Cryptography;
using System.Text;
using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Auth;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Auth;
using MarsCrash.Domain.Enums;
using MarsCrash.Domain.Organization;
using MarsCrash.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarsCrash.Api.Services;

/// <summary>
/// Registration, activation and two-step sign-in (password, then a one-time PIN).
/// Lives in Api because it needs UserManager, like <see cref="UserAdminService"/>.
/// </summary>
public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    IRepository<OtpVerification, Guid> otps,
    IRepository<RefreshToken, Guid> refreshTokens,
    IReadRepository<UserOfficeAssignment, Guid> offices,
    IOtpSender otpSender,
    IJwtTokenService jwt,
    ICurrentUserContext current,
    IUnitOfWork uow) : IAuthService
{
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(14);
    private const int MaxOtpAttempts = 5;

    // ───────────── Register / activate ─────────────

    public async Task<ServiceResult<MessageResponse>> RegisterAsync(RegisterRequest req, CancellationToken ct)
    {
        var idNumber = req.IdNumber.Trim();
        var cell = req.CellNumber.Trim();
        var email = req.Email.Trim().ToLowerInvariant();

        var existing = await userManager.Users.FirstOrDefaultAsync(
            u => u.IdNumber == idNumber || u.Email == email || u.CellNumber == cell, ct);

        if (existing is not null)
        {
            // POPIA: never reveal which detail already exists; the OTP goes only to the existing user's own contact.
            await SendOtpAsync(existing, ChooseChannel(existing, req.PreferredChannel), OtpPurpose.PopiaAccountRecovery, ct);
            return ServiceResult<MessageResponse>.Accepted(new("If your details require verification, an OTP has been sent to the registered contact."));
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            IdNumber = idNumber,
            CellNumber = cell,
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName.Trim(),
            Initials = req.Initials.Trim().ToUpperInvariant(),
            IsActivated = false,
        };

        var created = string.IsNullOrWhiteSpace(req.Password)
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, req.Password);
        if (!created.Succeeded) return ServiceResult<MessageResponse>.Invalid(IdentityErrors(created));

        await userManager.AddToRoleAsync(user, Roles.Citizen);
        await SendOtpAsync(user, ChooseChannel(user, req.PreferredChannel), OtpPurpose.RegistrationActivation, ct);
        return ServiceResult<MessageResponse>.Accepted(new("Account created in pending state. Enter the OTP sent to activate your login."));
    }

    public async Task<ServiceResult<AuthTokensResponse>> VerifyRegistrationAsync(VerifyOtpRequest req, CancellationToken ct)
    {
        var user = await FindByIdentifierAsync(req.Identifier, ct);
        if (user is null) return ServiceResult<AuthTokensResponse>.Invalid("Invalid verification request.", "InvalidRequest");

        // Registration or POPIA-recovery PINs only; a sign-in PIN cannot activate an account.
        var otp = (await otps.ListAsync(new ActiveOtpForUserSpec(user.Id), ct))
            .FirstOrDefault(o => o.Purpose is OtpPurpose.RegistrationActivation or OtpPurpose.PopiaAccountRecovery);

        var check = await CheckOtpAsync(otp, req.OtpCode, ct);
        if (check is not null) return check;

        // Registered without a password ("maybe password"): it must be set now.
        if (!await userManager.HasPasswordAsync(user))
        {
            if (string.IsNullOrWhiteSpace(req.NewPassword))
                return ServiceResult<AuthTokensResponse>.Invalid("Please supply a password to complete activation.", "PasswordRequired");

            var added = await userManager.AddPasswordAsync(user, req.NewPassword);
            if (!added.Succeeded) return ServiceResult<AuthTokensResponse>.Invalid(IdentityErrors(added));
        }

        otp!.MarkUsed();
        otps.Update(otp);
        user.IsActivated = true;
        user.EmailConfirmed = true;
        user.PhoneNumberConfirmed = true;
        await userManager.UpdateAsync(user);

        return ServiceResult<AuthTokensResponse>.Ok(await IssueTokensAsync(user, ct));
    }

    // ───────────── Two-step sign-in ─────────────

    public async Task<ServiceResult<LoginChallengeResponse>> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await FindByIdentifierAsync(req.Identifier, ct);
        if (user is null) return BadCredentials<LoginChallengeResponse>();

        if (await userManager.IsLockedOutAsync(user))
            return ServiceResult<LoginChallengeResponse>.Locked("Too many failed attempts. Try again later.", "AccountLocked");

        // Failed passwords count towards Identity lockout.
        if (!await userManager.CheckPasswordAsync(user, req.Password))
        {
            await userManager.AccessFailedAsync(user);
            return BadCredentials<LoginChallengeResponse>();
        }
        await userManager.ResetAccessFailedCountAsync(user);

        if (!user.IsActivated)
            return ServiceResult<LoginChallengeResponse>.Forbidden("Account is inactive. Please verify your OTP first.", "AccountPendingActivation");

        // Correct password is only the first factor: a one-time PIN must follow before any token is issued.
        var channel = ChooseChannel(user, req.Channel);
        var challenge = await SendOtpAsync(user, channel, OtpPurpose.LoginVerification, ct);
        return ServiceResult<LoginChallengeResponse>.Ok(Challenge(challenge, user));
    }

    public async Task<ServiceResult<AuthTokensResponse>> VerifyLoginAsync(LoginVerifyRequest req, CancellationToken ct)
    {
        var otp = await otps.FirstOrDefaultAsync(new LoginChallengeSpec(req.ChallengeId), ct);
        var check = await CheckOtpAsync(otp, req.OtpCode, ct);
        if (check is not null) return check;

        var user = await userManager.FindByIdAsync(otp!.UserId.ToString());
        if (user is null || !user.IsActivated || await userManager.IsLockedOutAsync(user))
            return ServiceResult<AuthTokensResponse>.Unauthorized("Sign-in could not be completed. Please start again.", "ChallengeInvalid");

        otp.MarkUsed();
        otps.Update(otp);
        return ServiceResult<AuthTokensResponse>.Ok(await IssueTokensAsync(user, ct));
    }

    public async Task<ServiceResult<LoginChallengeResponse>> ResendLoginOtpAsync(LoginResendRequest req, CancellationToken ct)
    {
        var current = await otps.FirstOrDefaultAsync(new LoginChallengeSpec(req.ChallengeId), ct);
        if (current is null || current.IsUsed || current.ExpiresAtUtc < DateTimeOffset.UtcNow)
            return ServiceResult<LoginChallengeResponse>.Unauthorized("This sign-in has expired. Please enter your password again.", "ChallengeExpired");

        var wait = current.CreatedAtUtc + ResendCooldown - DateTimeOffset.UtcNow;
        if (wait > TimeSpan.Zero)
            return ServiceResult<LoginChallengeResponse>.TooManyRequests($"Please wait {Math.Ceiling(wait.TotalSeconds)} seconds before asking for a new PIN.", "ResendTooSoon");

        var user = await userManager.FindByIdAsync(current.UserId.ToString());
        if (user is null || !user.IsActivated)
            return ServiceResult<LoginChallengeResponse>.Unauthorized("Sign-in could not be completed. Please start again.", "ChallengeInvalid");

        // The old PIN stops working the moment a new one is sent.
        current.MarkUsed();
        otps.Update(current);
        var next = await SendOtpAsync(user, ChooseChannel(user, req.Channel ?? current.Channel), OtpPurpose.LoginVerification, ct);
        return ServiceResult<LoginChallengeResponse>.Ok(Challenge(next, user));
    }

    // ───────────── Session ─────────────

    public async Task<ServiceResult<AuthTokensResponse>> RefreshAsync(RefreshRequest req, CancellationToken ct)
    {
        var existing = await refreshTokens.FirstOrDefaultAsync(new RefreshTokenByHashSpec(Sha256(req.RefreshToken)), ct);
        if (existing is null || !existing.IsActive) return ServiceResult<AuthTokensResponse>.Unauthorized();

        var user = await userManager.FindByIdAsync(existing.UserId.ToString());
        if (user is null || !user.IsActivated) return ServiceResult<AuthTokensResponse>.Unauthorized();

        existing.Revoke();
        refreshTokens.Update(existing);
        return ServiceResult<AuthTokensResponse>.Ok(await IssueTokensAsync(user, ct));
    }

    public async Task<ServiceResult<MessageResponse>> LogoutAsync(RefreshRequest req, CancellationToken ct)
    {
        var existing = await refreshTokens.FirstOrDefaultAsync(new RefreshTokenByHashSpec(Sha256(req.RefreshToken)), ct);
        if (existing is { IsActive: true })
        {
            existing.Revoke();
            refreshTokens.Update(existing);
            await uow.SaveChangesAsync(ct);
        }
        return ServiceResult<MessageResponse>.Ok(new("Signed out."));
    }

    // ───────────── Forgot / reset password ─────────────

    private const string ResetSentMessage =
        "If an account matches, a PIN has been sent to its registered email address. It is valid for 10 minutes.";

    public async Task<ServiceResult<PasswordResetChallengeResponse>> ForgotPasswordAsync(ForgotPasswordRequest req, CancellationToken ct)
    {
        var user = await FindByIdentifierAsync(req.Identifier, ct);
        var expires = DateTimeOffset.UtcNow.Add(OtpLifetime);
        var cooldown = (int)ResendCooldown.TotalSeconds;

        // Unknown or never activated: the same answer, with a challenge that can never succeed.
        if (user is null || !user.IsActivated)
            return ServiceResult<PasswordResetChallengeResponse>.Ok(new(Guid.NewGuid(), ResetSentMessage, expires, cooldown));

        // One PIN per cooldown: asking again quickly returns the open challenge instead of sending more mail.
        var open = await otps.FirstOrDefaultAsync(new LatestOtpSpec(user.Id, OtpPurpose.PasswordReset), ct);
        if (open is { IsUsed: false } && open.CreatedAtUtc + ResendCooldown > DateTimeOffset.UtcNow && open.ExpiresAtUtc > DateTimeOffset.UtcNow)
            return ServiceResult<PasswordResetChallengeResponse>.Ok(new(open.Id, ResetSentMessage, open.ExpiresAtUtc, cooldown));
        if (open is { IsUsed: false })
        {
            open.MarkUsed(); // the previous PIN stops working when a new one is sent
            otps.Update(open);
        }

        var otp = await SendOtpAsync(user, ChooseChannel(user, req.Channel), OtpPurpose.PasswordReset, ct);
        return ServiceResult<PasswordResetChallengeResponse>.Ok(new(otp.Id, ResetSentMessage, otp.ExpiresAtUtc, cooldown));
    }

    public async Task<ServiceResult<MessageResponse>> ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        var otp = await otps.FirstOrDefaultAsync(new ChallengeSpec(req.ChallengeId, OtpPurpose.PasswordReset), ct);
        var check = await CheckOtpAsync(otp, req.OtpCode, ct);
        if (check is not null) return ServiceResult<MessageResponse>.Invalid(check.Error ?? "This PIN is not valid.", check.Code);

        var user = await userManager.FindByIdAsync(otp!.UserId.ToString());
        if (user is null || !user.IsActivated)
            return ServiceResult<MessageResponse>.Invalid("This PIN has expired. Request a new one.", "OtpExpired");

        // Check the new password against the account's rules before touching the old one.
        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, req.NewPassword);
            if (!result.Succeeded)
                return ServiceResult<MessageResponse>.Invalid(string.Join(" ", result.Errors.Select(e => e.Description)), "PasswordRejected");
        }

        if (await userManager.HasPasswordAsync(user))
        {
            var removed = await userManager.RemovePasswordAsync(user);
            if (!removed.Succeeded) return ServiceResult<MessageResponse>.Invalid(string.Join(" ", removed.Errors.Select(e => e.Description)));
        }
        var added = await userManager.AddPasswordAsync(user, req.NewPassword);
        if (!added.Succeeded) return ServiceResult<MessageResponse>.Invalid(string.Join(" ", added.Errors.Select(e => e.Description)), "PasswordRejected");

        // The owner proved control of the account: unlock it, and sign out every device (a thief loses access).
        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);
        otp.MarkUsed();
        otps.Update(otp);
        foreach (var token in await refreshTokens.ListAsync(new ActiveRefreshTokensSpec(user.Id), ct))
        {
            token.Revoke();
            refreshTokens.Update(token);
        }
        await uow.SaveChangesAsync(ct);
        return ServiceResult<MessageResponse>.Ok(new("Your password has been changed. Sign in with the new password."));
    }

    public MeResponse Me() => new(
        current.UserId, current.IdNumber, current.ScopeLevel?.ToString(),
        current.ProvinceId, current.DistrictId, current.AuthorityOfficeId);

    // ───────────── Helpers ─────────────

    private Task<ApplicationUser?> FindByIdentifierAsync(string identifier, CancellationToken ct)
    {
        var value = identifier.Trim();
        var email = value.ToLowerInvariant();
        return userManager.Users.FirstOrDefaultAsync(u => u.IdNumber == value || u.Email == email, ct);
    }

    /// <summary>Returns null when the PIN is valid; otherwise the failure to return. Wrong PINs count towards the attempt limit.</summary>
    private async Task<ServiceResult<AuthTokensResponse>?> CheckOtpAsync(OtpVerification? otp, string code, CancellationToken ct)
    {
        if (otp is null || otp.IsUsed || otp.ExpiresAtUtc < DateTimeOffset.UtcNow)
            return ServiceResult<AuthTokensResponse>.Invalid("This PIN has expired. Request a new one.", "OtpExpired");
        if (otp.AttemptCount >= MaxOtpAttempts)
            return ServiceResult<AuthTokensResponse>.Invalid("Too many incorrect PINs. Request a new one.", "OtpAttemptsExceeded");

        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(otp.OtpHash), Encoding.ASCII.GetBytes(Sha256(code.Trim()))))
        {
            otp.RegisterFailedAttempt();
            otps.Update(otp);
            await uow.SaveChangesAsync(ct);
            var left = MaxOtpAttempts - otp.AttemptCount;
            return left > 0
                ? ServiceResult<AuthTokensResponse>.Invalid($"Incorrect PIN. {left} attempt{(left == 1 ? "" : "s")} left.", "OtpIncorrect")
                : ServiceResult<AuthTokensResponse>.Invalid("Too many incorrect PINs. Request a new one.", "OtpAttemptsExceeded");
        }
        return null;
    }

    private async Task<OtpVerification> SendOtpAsync(ApplicationUser user, OtpChannel channel, OtpPurpose purpose, CancellationToken ct)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var otp = new OtpVerification(Guid.NewGuid(), user.Id, channel, purpose, Sha256(code), DateTimeOffset.UtcNow.Add(OtpLifetime));
        await otps.AddAsync(otp, ct);
        await uow.SaveChangesAsync(ct);

        var destination = channel == OtpChannel.Sms ? user.CellNumber : user.Email!;
        await otpSender.SendOtpAsync(channel, destination, code, purpose, ct);
        return otp;
    }

    /// <summary>SMS only when asked for, the user has a cell number and this server can send SMS; otherwise email.</summary>
    private OtpChannel ChooseChannel(ApplicationUser user, OtpChannel? requested) =>
        requested == OtpChannel.Sms && CanUseSms(user) ? OtpChannel.Sms : OtpChannel.Email;

    private bool CanUseSms(ApplicationUser user) => !string.IsNullOrWhiteSpace(user.CellNumber) && otpSender.Supports(OtpChannel.Sms);

    private LoginChallengeResponse Challenge(OtpVerification otp, ApplicationUser user) => new(
        "OtpRequired", otp.Id, otp.Channel,
        otp.Channel == OtpChannel.Sms ? MaskCell(user.CellNumber) : MaskEmail(user.Email ?? ""),
        otp.ExpiresAtUtc, (int)ResendCooldown.TotalSeconds,
        CanUseSms: CanUseSms(user));

    private async Task<AuthTokensResponse> IssueTokensAsync(ApplicationUser user, CancellationToken ct)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var assignment = await offices.FirstOrDefaultAsync(new OfficeByUserSpec(user.Id), ct);

        var (accessToken, expiresAt) = jwt.CreateAccessToken(
            user.Id, user.Email!, user.IdNumber, roles,
            assignment?.ScopeLevel, assignment?.ProvinceId, assignment?.DistrictId, assignment?.AuthorityOfficeId);

        var rawRefresh = jwt.GenerateRefreshToken();
        await refreshTokens.AddAsync(new RefreshToken(Guid.NewGuid(), user.Id, Sha256(rawRefresh), DateTimeOffset.UtcNow.Add(RefreshLifetime)), ct);
        await uow.SaveChangesAsync(ct);

        return new AuthTokensResponse(accessToken, expiresAt, rawRefresh,
            new AuthUserResponse(user.Id, user.IdNumber, user.Email, user.FirstName, user.LastName, user.Initials, roles));
    }

    private static ServiceResult<T> BadCredentials<T>() =>
        ServiceResult<T>.Unauthorized("Incorrect ID number, email or password.", "InvalidCredentials");

    private static Dictionary<string, string[]> IdentityErrors(IdentityResult result) =>
        result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

    internal static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return "your email";
        return $"{email[0]}•••{email[(at - 1)..at]}{email[at..]}";
    }

    internal static string MaskCell(string cell)
    {
        var digits = new string(cell.Where(char.IsDigit).ToArray());
        return digits.Length >= 3 ? $"••• ••• {digits[^3..]}" : "your cell phone";
    }

    private static string Sha256(string input) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    // ───────────── Specifications ─────────────

    private sealed class ActiveOtpForUserSpec : BaseSpecification<OtpVerification>
    {
        public ActiveOtpForUserSpec(Guid userId)
        {
            Where(o => o.UserId == userId && !o.IsUsed);
            ApplyOrderByDescending(o => o.CreatedAtUtc);
            EnableTracking();
        }
    }

    private sealed class LoginChallengeSpec : BaseSpecification<OtpVerification>
    {
        public LoginChallengeSpec(Guid challengeId)
        {
            Where(o => o.Id == challengeId && o.Purpose == OtpPurpose.LoginVerification);
            EnableTracking();
        }
    }

    private sealed class ChallengeSpec : BaseSpecification<OtpVerification>
    {
        public ChallengeSpec(Guid challengeId, OtpPurpose purpose)
        {
            Where(o => o.Id == challengeId && o.Purpose == purpose);
            EnableTracking();
        }
    }

    private sealed class LatestOtpSpec : BaseSpecification<OtpVerification>
    {
        public LatestOtpSpec(Guid userId, OtpPurpose purpose)
        {
            Where(o => o.UserId == userId && o.Purpose == purpose);
            ApplyOrderByDescending(o => o.CreatedAtUtc);
            EnableTracking();
        }
    }

    private sealed class ActiveRefreshTokensSpec : BaseSpecification<RefreshToken>
    {
        public ActiveRefreshTokensSpec(Guid userId)
        {
            Where(r => r.UserId == userId && r.RevokedAtUtc == null && r.ExpiresAtUtc > DateTimeOffset.UtcNow);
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
