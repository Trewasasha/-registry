namespace Identity.Api.Contracts.Auth;

public record RegisterRequest(
    string Username,
    string Password
    );