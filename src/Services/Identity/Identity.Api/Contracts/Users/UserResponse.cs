namespace Identity.Api.Contracts.Users;

public sealed record UserResponse(Guid Id, string Username, string Role, bool IsActive);
