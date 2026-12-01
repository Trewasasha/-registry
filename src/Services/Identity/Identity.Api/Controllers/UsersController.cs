using Identity.Api.Contracts.Users;
using Identity.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Identity.Api.Controllers;

/// <summary>Управление учётными записями персонала. Доступно только администратору.</summary>
[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = RegistryRoles.Administrator)]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<UserResponse>>.Ok(await userService.ListAsync(cancellationToken)));

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.CreateAsync(request, User.GetUserId(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<UserResponse>.Ok(user));
    }

    [HttpPut("{id:guid}/role")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponse>.Ok(await userService.ChangeRoleAsync(id, request, User.GetUserId(), cancellationToken)));

    [HttpPost("{id:guid}/block")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Block(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponse>.Ok(await userService.SetActiveAsync(id, false, User.GetUserId(), cancellationToken)));

    [HttpPost("{id:guid}/unblock")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Unblock(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponse>.Ok(await userService.SetActiveAsync(id, true, User.GetUserId(), cancellationToken)));
}
