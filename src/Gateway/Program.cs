using System.Net;
using Gateway;
using Registry.Contracts.Api;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GatewayOptions>(builder.Configuration.GetSection(GatewayOptions.SectionName));

builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpClient(ProxyMiddleware.ClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        AutomaticDecompression = DecompressionMethods.None
    })
    .ConfigureHttpClient(client => client.Timeout = Timeout.InfiniteTimeSpan); // таймаут задаётся в ProxyMiddleware

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.UseMiddleware<ProxyMiddleware>();

app.MapFallback(async context =>
{
    context.Response.StatusCode = StatusCodes.Status404NotFound;
    await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(ErrorCodes.NotFound, "Ресурс не найден."));
});

app.Run();
