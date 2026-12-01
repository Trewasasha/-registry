namespace Identity.Api.Data;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;
    
    public Guid RoleId { get; set; }

    public Role Role { get; set; } = null!;
    
    public bool IsActive { get; set; } = true;
    
}