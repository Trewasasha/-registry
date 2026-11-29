using Identity.Api.Contracts.Auth;

namespace Identity.Api.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    
    Task<LoginResponse> RegisterAsync(RegisterRequest request);
}