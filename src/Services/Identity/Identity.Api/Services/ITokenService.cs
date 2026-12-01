using Identity.Api.Data;

namespace Identity.Api.Services;

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenService
{
    /// <summary>Генерирует JWT. У пользователя должна быть загружена роль.</summary>
    AccessToken GenerateToken(User user);
}
