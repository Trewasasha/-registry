using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Registry.Contracts.Hosting;

public static class RegistryHostingExtensions
{
    /// <summary>
    /// Общая настройка REST-сервиса: контроллеры с единым форматом ошибок валидации,
    /// глобальный обработчик исключений.
    /// </summary>
    public static IMvcBuilder AddRegistryApi(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(entry => entry.Value is { Errors.Count: > 0 })
                        .SelectMany(entry => entry.Value!.Errors.Select(error => new ErrorDetail(
                            ErrorCodes.InvalidRequest,
                            string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Некорректное значение." : error.ErrorMessage,
                            string.IsNullOrEmpty(entry.Key) ? null : JsonNamingPolicy.CamelCase.ConvertName(entry.Key))))
                        .ToList();

                    return new BadRequestObjectResult(ApiResponse<object>.Fail(errors));
                };
            });
    }

    /// <summary>JWT-аутентификация. Ответы 401/403 отдаются в формате ApiResponse.</summary>
    public static IServiceCollection AddRegistryJwtAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = JwtOptions.From(configuration);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.UniqueName,
                    RoleClaimType = "role"
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<object>.Fail(ErrorCodes.Unauthorized, "Требуется авторизация."));
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<object>.Fail(ErrorCodes.Forbidden, "Недостаточно прав для выполнения операции."));
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }
}

public static class RegistryHealthExtensions
{
    public static IServiceCollection AddRegistryDbHealthCheck<TContext>(this IServiceCollection services)
        where TContext : Microsoft.EntityFrameworkCore.DbContext
    {
        services.AddHealthChecks().AddCheck<DbHealthCheck<TContext>>("database");
        return services;
    }
}
