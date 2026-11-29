using Microsoft.AspNetCore.Diagnostics;
using Patients.Api.DTO;

namespace Patients.Api.Exceptions;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int status;
        ApiResponse<object> body;

        if (exception is ApiException apiException)
        {
            status = apiException.StatusCode;
            body = ApiResponse<object>.Error(apiException.Code, apiException.Message);
        }
        else
        {
            logger.LogError(exception, "Необработанное исключение при {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            status = StatusCodes.Status500InternalServerError;
            body = ApiResponse<object>.Error(ErrorCodes.InternalError, "Внутренняя ошибка сервиса.");
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }
}