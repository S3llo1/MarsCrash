using FluentValidation;
using MarsCrash.Application.Contracts;

namespace MarsCrash.Application.Validation;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.IdNumber).NotEmpty()
            .Must(v => ValidationRules.IsSaIdNumber(v?.Trim())).WithMessage("Enter a valid 13-digit South African ID number.");
        RuleFor(x => x.CellNumber).NotEmpty()
            .Must(ValidationRules.IsSaCellNumber).WithMessage("Enter a South African cell number, e.g. 0821234567.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Initials).NotEmpty().MaximumLength(5)
            .Matches("^[A-Za-z ]+$").WithMessage("Initials may only contain letters.");
        RuleFor(x => x.Password).MinimumLength(8).MaximumLength(128).When(x => !string.IsNullOrEmpty(x.Password));
        RuleFor(x => x.PreferredChannel).IsInEnum();
    }
}

public sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(256);
        RuleFor(x => x.OtpCode).Must(v => ValidationRules.IsOtpCode(v?.Trim())).WithMessage("Enter the 6-digit PIN.");
        RuleFor(x => x.NewPassword).MinimumLength(8).MaximumLength(128).When(x => !string.IsNullOrEmpty(x.NewPassword));
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().WithMessage("Enter your ID number or email.").MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().WithMessage("Enter your password.").MaximumLength(128);
        RuleFor(x => x.Channel).IsInEnum().When(x => x.Channel is not null);
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty().WithMessage("Enter your ID number or email.").MaximumLength(256);
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.OtpCode).Must(v => ValidationRules.IsOtpCode(v?.Trim())).WithMessage("Enter the 6-digit PIN.");
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Use at least one capital letter.")
            .Matches("[0-9]").WithMessage("Use at least one digit.");
    }
}

public sealed class LoginVerifyRequestValidator : AbstractValidator<LoginVerifyRequest>
{
    public LoginVerifyRequestValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.OtpCode).Must(v => ValidationRules.IsOtpCode(v?.Trim())).WithMessage("Enter the 6-digit PIN.");
    }
}

public sealed class LoginResendRequestValidator : AbstractValidator<LoginResendRequest>
{
    public LoginResendRequestValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.Channel).IsInEnum().When(x => x.Channel is not null);
    }
}

public sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() => RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
}
