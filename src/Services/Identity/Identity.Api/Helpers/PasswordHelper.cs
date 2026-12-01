namespace Identity.Api.Helpers;

/// <summary>Хеширование паролей (BCrypt, ТЗ п. 4.1.1.1). Пароль в открытом виде не хранится и не логируется.</summary>
public sealed class PasswordHelper
{
    // Хеш «пустышка»: проверяется при неизвестном логине, чтобы время ответа не выдавало существование учётной записи.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"));

    public string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("Пароль не может быть пустым.", nameof(password));
        }

        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password, string? hashedPassword)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hashedPassword ?? DummyHash) && hashedPassword is not null;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
