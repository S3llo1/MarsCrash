using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;

namespace MarsCrash.Application.Auth;

/// <summary>
/// Registration, activation and two-step sign-in. Implemented in Api (it needs ASP.NET Identity's UserManager),
/// the same way as <see cref="Admin.IUserAdminService"/>.
/// </summary>
public interface IAuthService
{
    Task<ServiceResult<MessageResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct);

    /// <summary>Activates a new account with its registration one-time PIN and signs the user in.</summary>
    Task<ServiceResult<AuthTokensResponse>> VerifyRegistrationAsync(VerifyOtpRequest request, CancellationToken ct);

    /// <summary>Step 1: checks the ID number / email and password, then sends a one-time PIN. No tokens yet.</summary>
    Task<ServiceResult<LoginChallengeResponse>> LoginAsync(LoginRequest request, CancellationToken ct);

    /// <summary>Step 2: checks the one-time PIN for the challenge and issues the session.</summary>
    Task<ServiceResult<AuthTokensResponse>> VerifyLoginAsync(LoginVerifyRequest request, CancellationToken ct);

    /// <summary>Sends a fresh one-time PIN for an open challenge; the previous PIN stops working.</summary>
    Task<ServiceResult<LoginChallengeResponse>> ResendLoginOtpAsync(LoginResendRequest request, CancellationToken ct);

    Task<ServiceResult<AuthTokensResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct);

    /// <summary>Ends the session on the server: the refresh token stops working. Always succeeds (reveals nothing).</summary>
    Task<ServiceResult<MessageResponse>> LogoutAsync(RefreshRequest request, CancellationToken ct);

    /// <summary>Sends a password-reset PIN when the account exists; the answer is the same either way.</summary>
    Task<ServiceResult<PasswordResetChallengeResponse>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);

    /// <summary>Checks the PIN, sets the new password, unlocks the account and signs out every device.</summary>
    Task<ServiceResult<MessageResponse>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);

    MeResponse Me();
}
