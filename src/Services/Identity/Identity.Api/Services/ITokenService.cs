using Identity.Api.Data;

namespace Identity.Api.Services;

public interface ITokenService
{
    string GenerateToken(User user);
}