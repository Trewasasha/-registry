namespace Registry.Contracts.Api;

/// <summary>Описание одной ошибки в ответе API (ТЗ, п. 4.1.1.2).</summary>
public sealed record ErrorDetail(string Code, string Message, string? Field = null);
