using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Contracts.Users;

public sealed record CreateUserRequest
{
    [Required(ErrorMessage = "Логин обязателен.")]
    [RegularExpression(@"^[A-Za-z0-9._-]{3,50}$",
        ErrorMessage = "Логин: 3–50 символов, допустимы латинские буквы, цифры, '.', '_' и '-'.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен быть от 8 до 100 символов.")]
    public string Password { get; init; } = string.Empty;

    /// <summary>Имя роли. Если не указана — «RegistryEmployee».</summary>
    [MaxLength(100, ErrorMessage = "Название роли не должно быть длиннее 100 символов.")]
    public string? Role { get; init; }
}
