using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Contracts.Auth;

public sealed record LoginRequest
{
    [Required(ErrorMessage = "Логин обязателен.")]
    [MaxLength(50, ErrorMessage = "Логин не должен быть длиннее 50 символов.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен.")]
    [MaxLength(100, ErrorMessage = "Пароль не должен быть длиннее 100 символов.")]
    public string Password { get; init; } = string.Empty;
}
