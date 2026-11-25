using MarsCrash.Api.Common;
using MarsCrash.Application.Auth;
using MarsCrash.Application.Contracts;

namespace MarsCrash.Api.Endpoints;

/// <summary>
/// Routing only: the rules live in <see cref="IAuthService"/>.
/// Sign-in is two steps: POST /login (password) returns a one-time-PIN challenge, POST /login/verify returns the session.
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication & POPIA OTP");

        group.MapPost("/register", async (RegisterRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.RegisterAsync(req, ct)).ToHttpResult())
            .Validate<RegisterRequest>()
            .Produces<MessageResponse>(StatusCodes.Status202Accepted);

        // Activates a new account with its registration PIN.
        group.MapPost("/verify-otp", async (VerifyOtpRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.VerifyRegistrationAsync(req, ct)).ToHttpResult())
            .Validate<VerifyOtpRequest>()
            .Produces<AuthTokensResponse>();

        // Step 1: password. Never returns tokens; a correct password sends a one-time PIN.
        group.MapPost("/login", async (LoginRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.LoginAsync(req, ct)).ToHttpResult())
            .Validate<LoginRequest>()
            .Produces<LoginChallengeResponse>();

        // Step 2: the one-time PIN.
        group.MapPost("/login/verify", async (LoginVerifyRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.VerifyLoginAsync(req, ct)).ToHttpResult())
            .Validate<LoginVerifyRequest>()
            .Produces<AuthTokensResponse>();

        group.MapPost("/login/resend", async (LoginResendRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.ResendLoginOtpAsync(req, ct)).ToHttpResult())
            .Validate<LoginResendRequest>()
            .Produces<LoginChallengeResponse>();

        group.MapPost("/refresh", async (RefreshRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.RefreshAsync(req, ct)).ToHttpResult())
            .Validate<RefreshRequest>()
            .Produces<AuthTokensResponse>();

        // Forgot password: PIN by email, then a new password. Same answer whether or not the account exists.
        group.MapPost("/password/forgot", async (ForgotPasswordRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.ForgotPasswordAsync(req, ct)).ToHttpResult())
            .Validate<ForgotPasswordRequest>()
            .Produces<PasswordResetChallengeResponse>();

        group.MapPost("/password/reset", async (ResetPasswordRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.ResetPasswordAsync(req, ct)).ToHttpResult())
            .Validate<ResetPasswordRequest>()
            .Produces<MessageResponse>();

        // Anonymous on purpose: the refresh token is the credential, and the access token may already have expired.
        group.MapPost("/logout", async (RefreshRequest req, IAuthService auth, CancellationToken ct) =>
                (await auth.LogoutAsync(req, ct)).ToHttpResult())
            .Validate<RefreshRequest>()
            .Produces<MessageResponse>();

        group.MapGet("/me", (IAuthService auth) => Results.Ok(auth.Me()))
            .RequireAuthorization()
            .Produces<MeResponse>();
    }
}
