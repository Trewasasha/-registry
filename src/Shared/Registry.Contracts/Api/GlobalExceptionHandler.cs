using System.Data.Common;
using System.Net.Sockets;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Registry.Contracts.Api;

/// <summary>
/// Единый обработчик необработанных исключений. Клиенту не раскрываются технические детали
/// (ТЗ, п. 4.2.8), недоступность БД и зависимых сервисов превращается в 503 (ТЗ, п. 4.1.1.2).
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Клиент оборвал запрос — отвечать некому.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = 499;
            return true;
        }

        int status;
        ApiResponse<object> body;

        switch (exception)
        {
            case ApiException api:
                logger.LogWarning("Ошибка API {Code} ({Status}) при {Method} {Path}: {Message}",
                    api.Code, api.StatusCode, httpContext.Request.Method, httpContext.Request.Path, api.Message);
                status = api.StatusCode;
                body = ApiResponse<object>.Fail(api.Code, api.Message, api.Field);
                break;

            case BadHttpRequestException bad:
                status = bad.StatusCode;
                body = ApiResponse<object>.Fail(ErrorCodes.InvalidRequest, "Некорректный запрос.");
                break;

            case var ex when IsTransientDependencyFailure(ex):
                logger.LogError(exception, "Недоступна зависимость при {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
                status = StatusCodes.Status503ServiceUnavailable;
                body = ApiResponse<object>.Fail(ErrorCodes.ServiceUnavailable,
                    "Сервис временно недоступен. Повторите операцию позже.");
                break;

            default:
                logger.LogError(exception, "Необработанное исключение при {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
                status = StatusCodes.Status500InternalServerError;
                body = ApiResponse<object>.Fail(ErrorCodes.InternalError, "Внутренняя ошибка сервиса.");
                break;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }

    private static bool IsTransientDependencyFailure(Exception exception)
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is DbException { IsTransient: true } or SocketException or TimeoutException or HttpRequestException)
            {
                return true;
            }
        }

        return false;
    }
}
