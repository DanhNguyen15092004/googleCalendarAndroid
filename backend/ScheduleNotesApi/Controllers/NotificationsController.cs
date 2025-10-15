using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleNotesApi.Services;
using System.Security.Claims;

namespace ScheduleNotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null)
    {
        try
        {
            if (pageSize > 100) pageSize = 100; // Max page size

            var userId = GetCurrentUserId();
            var result = await _notificationService.GetUserNotificationsAsync(userId, page, pageSize, status);

            return Ok(new
            {
                success = true,
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notifications");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while getting notifications" }
            });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetNotification(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _notificationService.GetByIdAsync(id, userId);

            if (result == null)
            {
                return NotFound(new
                {
                    success = false,
                    errors = new[] { "Notification not found" }
                });
            }

            return Ok(new
            {
                success = true,
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notification");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while getting notification" }
            });
        }
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _notificationService.MarkAsReadAsync(id, userId);

            if (!result)
            {
                return NotFound(new
                {
                    success = false,
                    errors = new[] { "Notification not found" }
                });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    notificationId = id,
                    isRead = true,
                    readAt = DateTime.UtcNow
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification as read");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while marking notification as read" }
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
