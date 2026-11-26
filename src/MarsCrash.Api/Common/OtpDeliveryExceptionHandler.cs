using MarsCrash.Application.Abstractions;
using Microsoft.AspNetCore.Diagnostics;

namespace MarsCrash.Api.Common;

/// <summary>A PIN that could not be sent answers 503 with code <c>otp_delivery_failed</c>, not a bare 500.</summary>
public sealed class OtpDeliveryExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is not OtpDeliveryException e) return false;

        http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "PIN not sent",
                Detail = e.Message,
                Extensions = { ["code"] = "otp_delivery_failed" },
            },
        });
    }
}
