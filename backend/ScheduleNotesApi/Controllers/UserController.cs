// Controllers/UsersController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleNotesApi.Services;
using System.Security.Claims;

namespace ScheduleNotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Yêu cầu JWT token hợp lệ
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserResponseDto>> GetCurrentUser()
    {
        var userId = GetUserIdFromClaims();
        var userDto = await _userService.GetUserProfileAsync(userId);
        return Ok(userDto);
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserResponseDto>> UpdateCurrentUser(UpdateUserProfileDto dto)
    {
        var userId = GetUserIdFromClaims();
        var updatedUser = await _userService.UpdateProfileAsync(userId, dto);
        return Ok(updatedUser);
    }

    private Guid GetUserIdFromClaims()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
            throw new UnauthorizedAccessException("Invalid user identity.");

        return userId;
    }
}