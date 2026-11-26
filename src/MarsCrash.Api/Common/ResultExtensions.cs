using MarsCrash.Application.Common;

namespace MarsCrash.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this ServiceResult<T> result, Func<T, string>? createdAt = null) => result.Status switch
    {
        ResultStatus.Ok => Results.Ok(result.Value),
        ResultStatus.Created => createdAt is null ? Results.Ok(result.Value) : Results.Created(createdAt(result.Value!), result.Value),
        ResultStatus.Accepted => Results.Accepted(value: result.Value),
        ResultStatus.NotFound => Problem(result, StatusCodes.Status404NotFound),
        ResultStatus.Forbidden => Problem(result, StatusCodes.Status403Forbidden, "You do not have access to this report."),
        ResultStatus.Unauthorized when result.Error is null && result.Code is null => Results.Unauthorized(),
        ResultStatus.Unauthorized => Problem(result, StatusCodes.Status401Unauthorized),
        ResultStatus.Conflict => Problem(result, StatusCodes.Status409Conflict),
        ResultStatus.Invalid when result.Errors is not null => Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors), result.Error),
        ResultStatus.Invalid => Problem(result, StatusCodes.Status400BadRequest),
        ResultStatus.Locked => Problem(result, StatusCodes.Status423Locked),
        ResultStatus.TooManyRequests => Problem(result, StatusCodes.Status429TooManyRequests),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };

    /// <summary>ProblemDetails with the machine-readable <c>code</c> as an extension, e.g. <c>{ "detail": "...", "code": "OtpExpired" }</c>.</summary>
    private static IResult Problem<T>(ServiceResult<T> result, int status, string? fallback = null) =>
        Results.Problem(
            detail: result.Error ?? fallback,
            statusCode: status,
            extensions: result.Code is null ? null : new Dictionary<string, object?> { ["code"] = result.Code });

    public static string? ClientIp(this HttpContext http) => http.Connection.RemoteIpAddress?.ToString();
}
