namespace MarsCrash.Application.Common;

public enum ResultStatus { Ok, Created, Accepted, NotFound, Forbidden, Unauthorized, Conflict, Invalid, Locked, TooManyRequests }

/// <param name="Code">Machine-readable reason the client can branch on (e.g. "AccountPendingActivation", "OtpExpired").</param>
public sealed record ServiceResult<T>(
    ResultStatus Status,
    T? Value = default,
    string? Error = null,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    string? Code = null)
{
    public bool IsSuccess => Status is ResultStatus.Ok or ResultStatus.Created or ResultStatus.Accepted;

    public static ServiceResult<T> Ok(T value) => new(ResultStatus.Ok, value);
    public static ServiceResult<T> Created(T value) => new(ResultStatus.Created, value);
    public static ServiceResult<T> Accepted(T value) => new(ResultStatus.Accepted, value);
    public static ServiceResult<T> NotFound(string? error = null) => new(ResultStatus.NotFound, Error: error);
    public static ServiceResult<T> Forbidden(string? error = null, string? code = null) => new(ResultStatus.Forbidden, Error: error, Code: code);
    public static ServiceResult<T> Unauthorized(string? error = null, string? code = null) => new(ResultStatus.Unauthorized, Error: error, Code: code);
    public static ServiceResult<T> Conflict(string error) => new(ResultStatus.Conflict, Error: error);
    public static ServiceResult<T> Invalid(string error, string? code = null) => new(ResultStatus.Invalid, Error: error, Code: code);
    public static ServiceResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(ResultStatus.Invalid, Error: "One or more validation errors occurred.", Errors: errors);
    public static ServiceResult<T> Locked(string error, string? code = null) => new(ResultStatus.Locked, Error: error, Code: code);
    public static ServiceResult<T> TooManyRequests(string error, string? code = null) => new(ResultStatus.TooManyRequests, Error: error, Code: code);

    public ServiceResult<TOther> As<TOther>() => new(Status, default, Error, Errors, Code);
}
