using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ScheduleNotesApi.Controllers;

[ApiController]
[Route("api/user-preferences")]
[Authorize]
public class UserPreferencesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserPreferencesController> _logger;

    public UserPreferencesController(
        ApplicationDbContext context,
        ILogger<UserPreferencesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpPatch("notification")]
    public async Task<IActionResult> UpdateNotificationPreferences(
        [FromBody] UpdateNotificationPreferencesDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var preferences = await _context.UserPreferences
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (preferences == null)
            {
                // Create new preferences if not exists
                preferences = new Data.Entities.UserPreferences
                {
                    UserId = userId,
                    NotificationEnabled = dto.NotificationEnabled,
                    NotificationTimeBefore = dto.NotificationTimeBefore
                };
                _context.UserPreferences.Add(preferences);
            }
            else
            {
                preferences.NotificationEnabled = dto.NotificationEnabled;
                preferences.NotificationTimeBefore = dto.NotificationTimeBefore;
                preferences.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    preferenceId = preferences.PreferenceId,
                    userId = preferences.UserId,
                    notificationEnabled = preferences.NotificationEnabled,
                    notificationTimeBefore = preferences.NotificationTimeBefore,
                    theme = preferences.Theme,
                    language = preferences.Language,
                    calendarView = preferences.CalendarView,
                    updatedAt = preferences.UpdatedAt
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating notification preferences");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while updating preferences" }
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetPreferences()
    {
        try
        {
            var userId = GetCurrentUserId();
            var preferences = await _context.UserPreferences
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (preferences == null)
            {
                return NotFound(new
                {
                    success = false,
                    errors = new[] { "Preferences not found" }
                });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    preferenceId = preferences.PreferenceId,
                    userId = preferences.UserId,
                    notificationEnabled = preferences.NotificationEnabled,
                    notificationTimeBefore = preferences.NotificationTimeBefore,
                    theme = preferences.Theme,
                    language = preferences.Language,
                    calendarView = preferences.CalendarView,
                    createdAt = preferences.CreatedAt,
                    updatedAt = preferences.UpdatedAt
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting preferences");
            return StatusCode(500, new
            {
                success = false,
                errors = new[] { "An error occurred while getting preferences" }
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

public class UpdateNotificationPreferencesDto
{
    [Required]
    public bool NotificationEnabled { get; set; }

    [Range(1, 120, ErrorMessage = "Notification time before must be between 1 and 120 minutes")]
    public int NotificationTimeBefore { get; set; } = 15;
}
