using System.Threading.RateLimiting;
using Identity.Api.Data;
using Identity.Api.Helpers;
using Identity.Api.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Registry.Contracts.Api;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddIdentityDb();

builder.Services.AddSingleton<PasswordHelper>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddRegistryApi();
builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddRegistryDbHealthCheck<IdentityDbContext>();

// За API Gateway клиентский IP приходит в X-Forwarded-For (внутренняя docker-сеть закрыта от внешнего доступа).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Защита от подбора пароля: не более 10 попыток входа в минуту с одного адреса.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail(ErrorCodes.TooManyRequests, "Слишком много попыток. Повторите позже."),
            cancellationToken);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();

app.MigrateDb();
app.SeedDb();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
