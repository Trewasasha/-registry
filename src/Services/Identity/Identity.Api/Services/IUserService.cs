using Identity.Api.Contracts.Users;

namespace Identity.Api.Services;

public interface IUserService
{
    Task<IReadOnlyList<UserResponse>> ListAsync(CancellationToken cancellationToken);
    Task<UserResponse> CreateAsync(CreateUserRequest request, Guid? actorId, CancellationToken cancellationToken);
    Task<UserResponse> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, Guid? actorId, CancellationToken cancellationToken);
    Task<UserResponse> SetActiveAsync(Guid userId, bool isActive, Guid? actorId, CancellationToken cancellationToken);
}
