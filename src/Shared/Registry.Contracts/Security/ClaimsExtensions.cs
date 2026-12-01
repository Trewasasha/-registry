using System.Security.Claims;

namespace Registry.Contracts.Security;

public static class ClaimsExtensions
{
    /// <summary>Идентификатор пользователя из claim «sub» (CreatedBy/UpdatedBy берутся отсюда, а не из тела запроса).</summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) ? id : null;
}
