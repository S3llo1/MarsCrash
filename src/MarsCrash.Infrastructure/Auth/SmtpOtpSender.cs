using System.Net;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace MarsCrash.Infrastructure.Auth;

/// <summary>
/// Section <c>Email:Smtp</c> (in Azure: <c>Email__Smtp__Host</c> etc.). Works with any SMTP relay:
/// Azure Communication Services (smtp.azurecomm.net:587), Microsoft 365 (smtp.office365.com:587), SendGrid (smtp.sendgrid.net:587).
/// </summary>
public sealed class SmtpOptions
{
    public const string Section = "Email:Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    /// <summary>"StartTls" (587, default), "SslOnConnect" (465) or "None" (local test relay only).</summary>
    public string Security { get; set; } = "StartTls";
    public string? FromAddress { get; set; }
    public string FromName { get; set; } = "MarsCrash";
    public int TimeoutSeconds { get; set; } = 15;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}

/// <summary>Sends PINs by email over SMTP. SMS is not offered by this sender. The PIN is never logged.</summary>
public sealed class SmtpOtpSender(IOptions<SmtpOptions> options, ILogger<SmtpOtpSender> logger) : IOtpSender
{
    private readonly SmtpOptions _o = options.Value;

    public bool Supports(OtpChannel channel) => channel == OtpChannel.Email;

    public async Task SendOtpAsync(OtpChannel channel, string destination, string otpCode, OtpPurpose purpose, CancellationToken ct = default)
    {
        if (channel != OtpChannel.Email) throw new OtpDeliveryException("SMS delivery is not available on this server.");
        if (string.IsNullOrWhiteSpace(destination)) throw new OtpDeliveryException("The account has no email address.");

        var message = Build(destination, otpCode, purpose);
        try
        {
            using var smtp = new SmtpClient { Timeout = _o.TimeoutSeconds * 1000 };
            await smtp.ConnectAsync(_o.Host!, _o.Port, SecurityOption(), ct);
            if (!string.IsNullOrEmpty(_o.Username)) await smtp.AuthenticateAsync(_o.Username, _o.Password ?? string.Empty, ct);
            await smtp.SendAsync(message, ct);
            await smtp.DisconnectAsync(quit: true, ct);
            logger.LogInformation("Sign-in PIN emailed for {Purpose} to {Destination}", purpose, Mask(destination));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Could not email the PIN for {Purpose} to {Destination}", purpose, Mask(destination));
            throw new OtpDeliveryException("The PIN email could not be sent. Try again shortly.", ex);
        }
    }

    private SecureSocketOptions SecurityOption() => _o.Security.ToLowerInvariant() switch
    {
        "none" => SecureSocketOptions.None,
        "sslonconnect" => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.StartTls,
    };

    private MimeMessage Build(string to, string code, OtpPurpose purpose)
    {
        var (subject, intro) = purpose switch
        {
            OtpPurpose.RegistrationActivation => ("Activate your MarsCrash account", "Use this PIN to activate your account:"),
            OtpPurpose.PasswordReset => ("Reset your MarsCrash password", "Use this PIN to reset your password:"),
            OtpPurpose.PopiaAccountRecovery => ("Your MarsCrash account", "Someone tried to register with your details. If it was you, use this PIN to recover your account:"),
            _ => ("Your MarsCrash sign-in PIN", "Use this PIN to finish signing in:"),
        };
        const string footer = "It expires in 10 minutes. If you did not ask for it, ignore this email and nobody can sign in with it. MarsCrash staff will never ask you for this PIN.";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_o.FromName, _o.FromAddress!));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        static string e(string s) => WebUtility.HtmlEncode(s);
        message.Body = new BodyBuilder
        {
            TextBody = $"{intro}\n\n{code}\n\n{footer}\n",
            HtmlBody = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;max-width:480px;color:#1f2937">
                  <p>{e(intro)}</p>
                  <p style="font-size:28px;font-weight:700;letter-spacing:6px;font-family:Consolas,monospace;margin:18px 0">{e(code)}</p>
                  <p style="font-size:13px;color:#6b7280">{e(footer)}</p>
                </div>
                """,
        }.ToMessageBody();
        return message;
    }

    /// <summary>"a***n@example.org": enough to trace a delivery without writing the address to logs.</summary>
    private static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + email[Math.Max(0, at)..] : $"{email[0]}***{email[at - 1]}{email[at..]}";
    }
}
