using System.Diagnostics;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Registry.Contracts.Api;

namespace Gateway;

/// <summary>
/// Маршрутизация запросов клиента к микросервисам (ТЗ, п. 4.1.1.1, подсистема API Gateway).
/// Проверяет JWT на защищённых маршрутах, пробрасывает запрос и ответ без изменений,
/// при недоступности или таймауте сервиса отвечает 503 в формате ApiResponse.
/// </summary>
public sealed class ProxyMiddleware(
    RequestDelegate next,
    IHttpClientFactory httpClientFactory,
    IOptions<GatewayOptions> options,
    ILogger<ProxyMiddleware> logger)
{
    public const string ClientName = "gateway-proxy";

    private static readonly HashSet<string> HopByHopHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade", "Host"
    };

    public async Task InvokeAsync(HttpContext context)
    {
        var settings = options.Value;
        var route = settings.Routes.FirstOrDefault(r =>
            context.Request.Path.StartsWithSegments(r.Prefix, StringComparison.OrdinalIgnoreCase));

        if (route is null)
        {
            await next(context);
            return;
        }

        if (route.RequireAuth)
        {
            var auth = await context.AuthenticateAsync();
            if (!auth.Succeeded)
            {
                await WriteErrorAsync(context, StatusCodes.Status401Unauthorized,
                    ErrorCodes.Unauthorized, "Требуется авторизация.");
                return;
            }

            context.User = auth.Principal!;
        }

        var target = new Uri(route.Destination.TrimEnd('/') + context.Request.Path + context.Request.QueryString);
        using var request = CreateRequest(context, target);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var client = httpClientFactory.CreateClient(ClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);

            context.Response.StatusCode = (int)response.StatusCode;
            CopyHeaders(response.Headers, context.Response);
            CopyHeaders(response.Content.Headers, context.Response);

            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);

            logger.LogInformation("{Method} {Path} -> {Destination} {Status} за {Elapsed} мс",
                context.Request.Method, context.Request.Path, route.Destination,
                (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
                                       && !context.RequestAborted.IsCancellationRequested
                                       && !context.Response.HasStarted)
        {
            logger.LogError(ex, "Сервис {Destination} недоступен или не ответил за {Timeout} с ({Method} {Path})",
                route.Destination, settings.TimeoutSeconds, context.Request.Method, context.Request.Path);

            await WriteErrorAsync(context, StatusCodes.Status503ServiceUnavailable,
                ErrorCodes.ServiceUnavailable, "Сервис временно недоступен. Повторите операцию позже.");
        }
    }

    private static HttpRequestMessage CreateRequest(HttpContext context, Uri target)
    {
        var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), target);

        var hasBody = context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding");
        if (hasBody)
        {
            request.Content = new StreamContent(context.Request.Body);
        }

        foreach (var header in context.Request.Headers)
        {
            if (HopByHopHeaders.Contains(header.Key)
                || header.Key.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
            {
                request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }

        // Шлюз — внешняя граница: клиентский X-Forwarded-For не доверяется, а перезаписывается.
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", context.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", context.Request.Scheme);

        return request;
    }

    private static void CopyHeaders(System.Net.Http.Headers.HttpHeaders source, HttpResponse target)
    {
        foreach (var header in source)
        {
            if (!HopByHopHeaders.Contains(header.Key))
            {
                target.Headers[header.Key] = header.Value.ToArray();
            }
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int status, string code, string message)
    {
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(code, message));
    }
}
