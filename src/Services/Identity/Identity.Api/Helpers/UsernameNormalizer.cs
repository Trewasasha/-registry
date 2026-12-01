namespace Identity.Api.Helpers;

public static class UsernameNormalizer
{
    /// <summary>Логины регистронезависимы: «Admin» и «admin» — одна и та же учётная запись.</summary>
    public static string Normalize(string username) => username.Trim().ToLowerInvariant();
}
