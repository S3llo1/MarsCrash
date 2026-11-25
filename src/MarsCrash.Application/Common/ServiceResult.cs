namespace MarsCrash.Application.Common;

public enum ResultStatus { Ok, Created, NotFound, Forbidden, Unauthorized, Conflict, Invalid }

public sealed record ServiceResult<T>(
    ResultStatus Status,
    T? Value = default,
    string? Error = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public bool IsSuccess => Status is ResultStatus.Ok or ResultStatus.Created;

    public static ServiceResult<T> Ok(T value) => new(ResultStatus.Ok, value);
    public static ServiceResult<T> Created(T value) => new(ResultStatus.Created, value);
    public static ServiceResult<T> NotFound(string? error = null) => new(ResultStatus.NotFound, Error: error);
    public static ServiceResult<T> Forbidden(string? error = null) => new(ResultStatus.Forbidden, Error: error);
    public static ServiceResult<T> Unauthorized() => new(ResultStatus.Unauthorized);
    public static ServiceResult<T> Conflict(string error) => new(ResultStatus.Conflict, Error: error);
    public static ServiceResult<T> Invalid(string error) => new(ResultStatus.Invalid, Error: error);
    public static ServiceResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(ResultStatus.Invalid, Error: "One or more validation errors occurred.", Errors: errors);

    public ServiceResult<TOther> As<TOther>() => new(Status, default, Error, Errors);
}
