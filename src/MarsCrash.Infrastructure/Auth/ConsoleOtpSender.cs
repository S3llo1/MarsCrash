using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MarsCrash.Infrastructure.Auth;

public sealed class ConsoleOtpSender(ILogger<ConsoleOtpSender> logger) : IOtpSender
{
    public Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default)
    {
        logger.LogWarning(
            "=== [DEV OTP DISPATCH] Channel: {Channel} | Purpose: {Purpose} | To: {Destination} | CODE: {OtpCode} ===",
            channel, purpose, destination, otpCode);
        return Task.CompletedTask;
    }
}