using Microsoft.Extensions.Configuration;

namespace Registry.Contracts.Security;

public sealed class JwtOptions
{
    public const string SectionName = "JwtSetting";
    public const int MinKeyLength = 32;

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiresInMinutes { get; set; } = 15;

    public static JwtOptions From(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<JwtOptions>() ?? new JwtOptions();

        if (options.Key.Length < MinKeyLength)
        {
            throw new InvalidOperationException(
                $"JwtSetting:Key не задан или короче {MinKeyLength} символов. " +
                "Передайте ключ через переменную окружения JwtSetting__Key или user-secrets.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
        {
            throw new InvalidOperationException("JwtSetting:Issuer и JwtSetting:Audience должны быть заданы.");
        }

        if (options.ExpiresInMinutes <= 0)
        {
            throw new InvalidOperationException("JwtSetting:ExpiresInMinutes должен быть больше нуля.");
        }

        return options;
    }
}
