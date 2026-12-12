namespace Appointment.Api.Infrastructure;

public static class HttpContextExtensions
{
    private const string BearerPrefix = "Bearer ";

    /// <summary>
    /// Возвращает JWT из заголовка Authorization, чтобы передать его
    /// во внутренние сервисы (Patients, Doctors/Schedule).
    /// </summary>
    public static string GetAccessToken(this HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();

        if (header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase)
            && header.Length > BearerPrefix.Length)
        {
            return header[BearerPrefix.Length..].Trim();
        }

        // Сюда не попадём на эндпоинтах с [Authorize]: без токена
        // запрос отклоняется раньше.
        throw new InvalidOperationException(
            "В запросе отсутствует Bearer-токен.");
    }
}