using MarsCrash.Application.Common;

namespace MarsCrash.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this ServiceResult<T> result, Func<T, string>? createdAt = null) => result.Status switch
    {
        ResultStatus.Ok => Results.Ok(result.Value),
        ResultStatus.Created => createdAt is null ? Results.Ok(result.Value) : Results.Created(createdAt(result.Value!), result.Value),
        ResultStatus.NotFound => Results.Problem(result.Error, statusCode: StatusCodes.Status404NotFound),
        ResultStatus.Forbidden => Results.Problem(result.Error ?? "You do not have access to this report.", statusCode: StatusCodes.Status403Forbidden),
        ResultStatus.Unauthorized => Results.Unauthorized(),
        ResultStatus.Conflict => Results.Problem(result.Error, statusCode: StatusCodes.Status409Conflict),
        ResultStatus.Invalid when result.Errors is not null => Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors), result.Error),
        ResultStatus.Invalid => Results.Problem(result.Error, statusCode: StatusCodes.Status400BadRequest),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };

    public static string? ClientIp(this HttpContext http) => http.Connection.RemoteIpAddress?.ToString();
}
