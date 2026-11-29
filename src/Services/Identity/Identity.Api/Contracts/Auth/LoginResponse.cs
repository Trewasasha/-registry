using Identity.Api.Data;
using Identity.Api.Services;

namespace Identity.Api.Contracts.Auth;

public record LoginResponse(
    string AccessToken,
    // string RefreshToken, Потом его реализую
    string Role
    );