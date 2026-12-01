namespace Registry.Contracts.Api;

/// <summary>Единый формат ответа всех микросервисов: { success, data, errors }.</summary>
public sealed record ApiResponse<T>(bool Success, T? Data, IReadOnlyList<ErrorDetail>? Errors)
{
    public static ApiResponse<T> Ok(T data) => new(true, data, null);

    public static ApiResponse<T> Fail(IReadOnlyList<ErrorDetail> errors) => new(false, default, errors);

    public static ApiResponse<T> Fail(string code, string message, string? field = null) =>
        new(false, default, [new ErrorDetail(code, message, field)]);
}
