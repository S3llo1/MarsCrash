using MarsCrash.Domain.Common;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Domain.Auth;

public sealed class OtpVerification : EntityBase<Guid>
{
    private OtpVerification() { }
    public OtpVerification(Guid id, Guid userId, OtpChannel channel, OtpPurpose purpose, string otpHash, DateTimeOffset expiresAtUtc)
    {
        Id = id; UserId = userId; Channel = channel; Purpose = purpose;
        OtpHash = otpHash; ExpiresAtUtc = expiresAtUtc;
    }

    public Guid UserId { get; private set; }
    public OtpChannel Channel { get; private set; }
    public OtpPurpose Purpose { get; private set; }
    public string OtpHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public int AttemptCount { get; private set; }
    public bool IsUsed { get; private set; }

    public void RegisterFailedAttempt() => AttemptCount++;
    public void MarkUsed() => IsUsed = true;
}

public sealed class RefreshToken : EntityBase<Guid>
{
    private RefreshToken() { }
    public RefreshToken(Guid id, Guid userId, string tokenHash, DateTimeOffset expiresAtUtc)
    {
        Id = id; UserId = userId; TokenHash = tokenHash; ExpiresAtUtc = expiresAtUtc;
    }

    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public bool IsActive => RevokedAtUtc is null && DateTimeOffset.UtcNow < ExpiresAtUtc;
    public void Revoke() => RevokedAtUtc = DateTimeOffset.UtcNow;
}