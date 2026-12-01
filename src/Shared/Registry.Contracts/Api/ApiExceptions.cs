namespace Registry.Contracts.Api;

/// <summary>Бизнес-ошибка, которую глобальный обработчик превращает в ответ ApiResponse.</summary>
public abstract class ApiException(int statusCode, string code, string message, string? field = null)
    : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
    public string? Field { get; } = field;
}

public sealed class BadRequestException(string code, string message, string? field = null)
    : ApiException(400, code, message, field);

public sealed class UnauthorizedException(string code, string message)
    : ApiException(401, code, message);

public sealed class NotFoundException(string code, string message)
    : ApiException(404, code, message);

public sealed class ConflictException(string code, string message, string? field = null)
    : ApiException(409, code, message, field);

public sealed class ServiceUnavailableException(string message)
    : ApiException(503, ErrorCodes.ServiceUnavailable, message);
