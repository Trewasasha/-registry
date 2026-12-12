using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Appointment.Api.IntegrationTests.Infrastructure;

/// <summary>
/// JWT для тестов. Ключ и параметры совпадают с appsettings.json сервиса.
/// </summary>
public static class TestTokens
{
    public const string Key = "integration-tests-secret-key-0123456789-abcdef";

    public static string Admin(Guid? userId = null)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "RegistryIdentityService",
            audience: "RegistryApiClient",
            claims:
            [
                new Claim("sub", (userId ?? Guid.NewGuid()).ToString()),
                // Значение должно входить в роли, которые проверяет [Authorize].
                new Claim("role", "Administrator"),
                new Claim("unique_name", "integration-test")
            ],
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}