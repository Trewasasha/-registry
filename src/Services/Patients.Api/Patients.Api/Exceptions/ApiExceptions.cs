namespace Patients.Api.Exceptions;

public abstract class ApiException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public class BadRequestException(string code, string message)
    : ApiException(StatusCodes.Status400BadRequest, code, message);

public class NotFoundException(string code, string message)
    : ApiException(StatusCodes.Status404NotFound, code, message);

public class ConflictException(string code, string message)
    : ApiException(StatusCodes.Status409Conflict, code, message);