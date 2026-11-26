using FluentValidation;

namespace MarsCrash.Application.Validation;

/// <summary>Shared rules for South African identifiers and CR1 values.</summary>
public static class ValidationRules
{
    /// <summary>13-digit SA ID number with a valid Luhn check digit.</summary>
    public static bool IsSaIdNumber(string? value)
    {
        if (value is null || value.Length != 13 || !value.All(char.IsAsciiDigit)) return false;
        var sum = 0;
        for (var i = 0; i < 13; i++)
        {
            var d = value[12 - i] - '0';
            if (i % 2 == 1) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
        }
        return sum % 10 == 0;
    }

    /// <summary>SA cell number: 0XXXXXXXXX or +27XXXXXXXXX (spaces and dashes ignored).</summary>
    public static bool IsSaCellNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var v = new string(value.Where(c => c != ' ' && c != '-').ToArray());
        if (v.StartsWith("+27")) v = "0" + v[3..];
        return v.Length == 10 && v[0] == '0' && v.All(char.IsAsciiDigit);
    }

    public static bool IsOtpCode(string? value) => value is { Length: 6 } && value.All(char.IsAsciiDigit);

    public static bool IsSaIdType(string? idType) =>
        idType?.Trim().ToUpperInvariant() is "SA ID" or "ID" or "RSA ID";

    /// <summary>Optional free text no longer than <paramref name="max"/>.</summary>
    public static IRuleBuilderOptions<T, string?> OptionalText<T>(this IRuleBuilder<T, string?> rule, int max) =>
        rule.MaximumLength(max).WithMessage($"Must be {max} characters or fewer.");

    /// <summary>Optional numeric CR1 code, e.g. "1", "98", "99".</summary>
    public static IRuleBuilderOptions<T, string?> OptionalCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(v => string.IsNullOrWhiteSpace(v) || (v.Trim().Length <= 3 && v.Trim().All(char.IsAsciiDigit)))
            .WithMessage("Must be a CR1 option code (digits only).");

    /// <summary>Today's date in South Africa (UTC+2), so late-evening crashes are not "in the future".</summary>
    public static DateOnly TodaySast => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(2)).DateTime);
}
