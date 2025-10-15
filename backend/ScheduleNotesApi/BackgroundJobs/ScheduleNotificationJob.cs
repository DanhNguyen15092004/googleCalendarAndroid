using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Services;

namespace ScheduleNotesApi.BackgroundJobs;

public class ScheduleNotificationJob
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<ScheduleNotificationJob> _logger;

    public ScheduleNotificationJob(
        ApplicationDbContext context,
        INotificationService notificationService,
        ILogger<ScheduleNotificationJob> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task CheckAndSendNotificationsAsync()
    {
        var now = DateTime.UtcNow;
        var windowEnd = now.AddSeconds(30); 

        _logger.LogInformation("Checking schedules from {Now} to {WindowEnd}", now, windowEnd);

        var upcomingSchedules = await _context.Schedules
            .Include(s => s.Subject)
            .Include(s => s.User)
                .ThenInclude(u => u!.UserPreferences)
            .Where(s => s.StartDate <= now.Date &&
                       s.EndDate >= now.Date &&
                       s.StartTime >= now &&
                       s.StartTime <= now.AddMinutes(120))
            .ToListAsync();

        _logger.LogInformation("Found {Count} upcoming schedules", upcomingSchedules.Count);

        foreach (var schedule in upcomingSchedules)
        {
            try
            {
                var preferences = schedule.User?.UserPreferences;

                if (preferences == null || !preferences.NotificationEnabled)
                    continue;

                // Calculate when to send notification
                var triggerTime = schedule.StartTime.AddMinutes(-preferences.NotificationTimeBefore);

                // Check if it's time to send (within current window)
                if (triggerTime >= now && triggerTime <= windowEnd)
                {
                    _logger.LogInformation(
                        "Sending notification for schedule {ScheduleId} to user {UserId}",
                        schedule.ScheduleId,
                        schedule.UserId);

                    await _notificationService.CreateAndSendScheduleNotificationAsync(
                        schedule.ScheduleId,
                        schedule.UserId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing schedule: {ScheduleId}", schedule.ScheduleId);
            }
        }

        _logger.LogInformation("Notification check completed");
    }
}
