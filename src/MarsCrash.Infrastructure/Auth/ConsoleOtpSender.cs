using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MarsCrash.Infrastructure.Auth;

/// <summary>Development only: writes the PIN to the log instead of sending it. Never registered outside Development.</summary>
public sealed class ConsoleOtpSender(ILogger<ConsoleOtpSender> logger) : IOtpSender
{
    public bool Supports(OtpChannel channel) => true;

    public Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default)
    {
        logger.LogWarning(
            "=== [DEV OTP DISPATCH] Channel: {Channel} | Purpose: {Purpose} | To: {Destination} | CODE: {OtpCode} ===",
            channel, purpose, destination, otpCode);
        return Task.CompletedTask;
    }
}

/// <summary>Outside Development with no mail server configured: refuses, so PINs never end up in logs.</summary>
public sealed class UnavailableOtpSender : IOtpSender
{
    public bool Supports(OtpChannel channel) => false;

    public Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default) =>
        throw new OtpDeliveryException("PIN delivery is not configured on this server (Email:Smtp).");
}
