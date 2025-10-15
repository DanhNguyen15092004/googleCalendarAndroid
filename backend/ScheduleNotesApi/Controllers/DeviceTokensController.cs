using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleNotesApi.Services;
using System.Security.Claims;

namespace ScheduleNotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DeviceTokensController : ControllerBase
{
    private readonly IDeviceTokenService _deviceTokenService;
    private readonly ILogger<DeviceTokensController> _logger;

    public DeviceTokensController(
        IDeviceTokenService deviceTokenService,
        ILogger<DeviceTokensController> logger)
    {
        _deviceTokenService = deviceTokenService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceTokenDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _deviceTokenService.RegisterTokenAsync(dto, userId);

            return Ok(new
            {
                success = true,
                data = result,
                message = "Device token registered successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering device token");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while registering device token" }
            });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _deviceTokenService.DeactivateTokenAsync(id, userId);

            if (!result)
            {
                return NotFound(new
                {
                    success = false,
                    errors = new[] { "Device token not found" }
                });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deactivating device token");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while deactivating device token" }
            });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user ID");
        }
        return userId;
    }
}
