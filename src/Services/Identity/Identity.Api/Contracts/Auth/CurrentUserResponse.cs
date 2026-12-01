namespace Identity.Api.Contracts.Auth;

public sealed record CurrentUserResponse(Guid Id, string Username, string Role);
