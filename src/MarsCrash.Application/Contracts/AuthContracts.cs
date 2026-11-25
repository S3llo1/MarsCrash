using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Contracts;

// ───────────── Requests ─────────────

public sealed record RegisterRequest(
    string IdNumber,
    string CellNumber,
    string Email,
    string? Password,
    string FirstName,
    string LastName,
    string Initials,
    OtpChannel PreferredChannel = OtpChannel.Email);

/// <summary>Activates a new account (registration OTP).</summary>
public sealed record VerifyOtpRequest(string Identifier, string OtpCode, string? NewPassword);

/// <summary>Step 1 of sign-in. Identifier = 13-digit SA ID number or email. <paramref name="Channel"/> picks where the one-time PIN goes.</summary>
public sealed record LoginRequest(string Identifier, string Password, OtpChannel? Channel = null);

/// <summary>Step 2 of sign-in: the one-time PIN for the challenge issued in step 1.</summary>
public sealed record LoginVerifyRequest(Guid ChallengeId, string OtpCode);

/// <summary>Sends a new one-time PIN for an open sign-in challenge (optionally to the other channel).</summary>
public sealed record LoginResendRequest(Guid ChallengeId, OtpChannel? Channel = null);

public sealed record RefreshRequest(string RefreshToken);

/// <summary>Step 1 of a password reset: ID number or email. The answer never says whether an account exists.</summary>
public sealed record ForgotPasswordRequest(string Identifier, OtpChannel? Channel = null);

/// <summary>Always returned (also for unknown accounts), so the form cannot be used to find out who is registered.</summary>
public sealed record PasswordResetChallengeResponse(Guid ChallengeId, string Message, DateTimeOffset ExpiresAtUtc, int ResendAfterSeconds);

/// <summary>Step 2: the PIN from the email and the new password. Every signed-in device is signed out.</summary>
public sealed record ResetPasswordRequest(Guid ChallengeId, string OtpCode, string NewPassword);

// ───────────── Responses ─────────────

public sealed record MessageResponse(string Message);

/// <summary>
/// Credentials were correct; a one-time PIN was sent. The client switches to the PIN step.
/// <paramref name="Destination"/> is masked (e.g. "s•••@gmail.com", "•••• •• 567").
/// </summary>
public sealed record LoginChallengeResponse(
    string Status,
    Guid ChallengeId,
    OtpChannel Channel,
    string Destination,
    DateTimeOffset ExpiresAtUtc,
    int ResendAfterSeconds,
    bool CanUseSms);

public sealed record AuthUserResponse(
    Guid Id,
    string IdNumber,
    string? Email,
    string FirstName,
    string LastName,
    string Initials,
    IReadOnlyList<string> Roles);

public sealed record AuthTokensResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    AuthUserResponse User);

public sealed record MeResponse(
    Guid? UserId,
    string? IdNumber,
    string? ScopeLevel,
    int? ProvinceId,
    Guid? DistrictId,
    Guid? AuthorityOfficeId);

// ───────────── Lookups and jurisdictions ─────────────

public sealed record ProvinceResponse(int Id, string Code, string Name);
public sealed record LookupCodeResponse(string Code, string Label);
public sealed record LookupsResponse(IReadOnlyList<ProvinceResponse> Provinces, IReadOnlyDictionary<string, IReadOnlyList<LookupCodeResponse>> Categories);
public sealed record DistrictResponse(Guid Id, string Code, string Name);
public sealed record OfficeResponse(Guid Id, string StationCode, string Name, string OfficeType, double? Latitude, double? Longitude);
public sealed record NearestOfficeResponse(Guid Id, string StationCode, string Name, string OfficeType, Guid DistrictId, int? ProvinceId, double DistanceKm);

// ───────────── Jurisdiction matching (CR1 Rule 6) ─────────────

/// <summary>An authority office suggested for a crash point.</summary>
public sealed record OfficeMatchResponse(
    Guid Id, string StationCode, string Name, string OfficeType,
    Guid DistrictId, string? DistrictName, int? ProvinceId, double? DistanceKm);

/// <param name="Method">"Precinct" (inside the station's precinct boundary), "Nearest" (closest SAPS station within 60 km), "TooFar" (closest is further: confirm manually), "OutsideSouthAfrica" or "None".</param>
/// <param name="Metro">Metro police / traffic office for the same municipality as the station, when there is one.</param>
public sealed record JurisdictionMatchResponse(
    OfficeMatchResponse? Station, string Method, OfficeMatchResponse? Metro, IReadOnlyList<NearestOfficeResponse> Nearby);

/// <summary>Every active office, compact, for offline use on the phone. <paramref name="Version"/> changes when the list changes.</summary>
public sealed record OfficeDirectoryResponse(string Version, IReadOnlyList<OfficeDirectoryItem> Offices);

public sealed record OfficeDirectoryItem(Guid Id, string Code, string Name, string Type, Guid DistrictId, int ProvinceId, double? Lat, double? Lng, string? DistrictName = null);
