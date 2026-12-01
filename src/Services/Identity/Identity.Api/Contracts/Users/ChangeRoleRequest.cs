using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Contracts.Users;

public sealed record ChangeRoleRequest
{
    [Required(ErrorMessage = "Роль обязательна.")]
    [MaxLength(100, ErrorMessage = "Название роли не должно быть длиннее 100 символов.")]
    public string Role { get; init; } = string.Empty;
}
