using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;

namespace ScheduleNotesApi.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IFcmService _fcmService;
    private readonly ILogger<NotificationService> _logger;
    private readonly AsyncRetryPolicy<FcmResult> _retryPolicy;

    public NotificationService(
        ApplicationDbContext context,
        IFcmService fcmService,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _fcmService = fcmService;
        _logger = logger;

        _retryPolicy = Policy<FcmResult>
            .HandleResult(r => !r.Success && !r.IsTokenInvalid) // Retry only if not token invalid
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)), // 2s, 4s, 8s
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "FCM send failed. Retry {RetryCount}/3 after {Delay}s. Error: {Error}",
                        retryCount,
                        timespan.TotalSeconds,
                        outcome.Result?.ErrorMessage);
                });
    }

    public async Task<NotificationResponseDto?> GetByIdAsync(Guid notificationId, Guid userId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);

        return notification == null ? null : MapToDto(notification);
    }

    public async Task<NotificationListResponseDto> GetUserNotificationsAsync(
        Guid userId,
        int page,
        int pageSize,
        string? status = null)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId)
            .AsQueryable();

        // Filter by status
        if (!string.IsNullOrEmpty(status))
        {
            switch (status.ToLower())
            {
                case "sent":
                    query = query.Where(n => n.IsSent == true);
                    break;
                case "failed":
                    query = query.Where(n => n.IsSent == false && n.RetryCount >= 3);
                    break;
                case "pending":
                    query = query.Where(n => n.IsSent == false && n.RetryCount < 3);
                    break;
            }
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => MapToDto(n))
            .ToListAsync();

        return new NotificationListResponseDto
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };
    }

    public async Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);

        if (notification == null)
            return false;

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task CreateAndSendScheduleNotificationAsync(Guid scheduleId, Guid userId)
    {
        // Get schedule info with includes
        var schedule = await _context.Schedules
            .Include(s => s.Subject)
            .Include(s => s.User)
                .ThenInclude(u => u.UserPreferences)
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId);

        if (schedule == null)
        {
            _logger.LogWarning("Schedule not found: {ScheduleId}", scheduleId);
            return;
        }

        // Get user preferences
        var preferences = schedule.User?.UserPreferences;

        if (preferences == null || !preferences.NotificationEnabled)
        {
            _logger.LogInformation("Notifications disabled for user: {UserId}", userId);
            return;
        }

        // Calculate trigger time
        var triggerTime = schedule.StartTime.AddMinutes(-preferences.NotificationTimeBefore);

        // Check if already sent today
        var today = DateTime.UtcNow.Date;
        var alreadySent = await _context.Notifications
            .AnyAsync(n => n.ScheduleId == scheduleId &&
                          n.UserId == userId &&
                          n.TriggerTime.Date == today);

        if (alreadySent)
        {
            _logger.LogInformation("Notification already sent for schedule: {ScheduleId}", scheduleId);
            return;
        }

        // Format notification message
        var title = "Lịch học sắp bắt đầu";
        var body = $"{schedule.Subject?.SubjectName} - {schedule.Location} - {schedule.StartTime:HH:mm}";

        // Get user's device tokens
        var deviceTokens = await _context.DeviceTokens
            .Where(dt => dt.UserId == userId && dt.IsActive)
            .ToListAsync();

        if (!deviceTokens.Any())
        {
            _logger.LogWarning("No active device tokens for user: {UserId}", userId);
            return;
        }

        // Send FCM to all devices
        foreach (var deviceToken in deviceTokens)
        {
            var data = new Dictionary<string, string>
            {
                { "scheduleId", scheduleId.ToString() },
                { "type", "schedule" }
            };

            // Use Polly retry policy
            var fcmResult = await _retryPolicy.ExecuteAsync(async () =>
                await _fcmService.SendNotificationAsync(deviceToken.Token, title, body, data));

            // Create notification record
            var notification = new Notification
            {
                UserId = userId,
                ScheduleId = scheduleId,
                NotificationType = "schedule",
                Title = title,
                Message = body,
                TriggerTime = triggerTime,
                IsSent = fcmResult.Success,
                SentAt = fcmResult.Success ? DateTime.UtcNow : null,
                RetryCount = fcmResult.Success ? 0 : 3,
                ErrorMessage = fcmResult.ErrorMessage,
                FcmMessageId = fcmResult.MessageId
            };

            _context.Notifications.Add(notification);

            // Deactivate invalid tokens
            if (fcmResult.IsTokenInvalid)
            {
                deviceToken.IsActive = false;
                _logger.LogWarning("Deactivated invalid token for user: {UserId}", userId);
            }
        }

        await _context.SaveChangesAsync();
    }

    private NotificationResponseDto MapToDto(Notification notification)
    {
        return new NotificationResponseDto
        {
            NotificationId = notification.NotificationId,
            ScheduleId = notification.ScheduleId,
            NotificationType = notification.NotificationType,
            Title = notification.Title,
            Message = notification.Message,
            TriggerTime = notification.TriggerTime,
            IsSent = notification.IsSent,
            SentAt = notification.SentAt,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreatedAt = notification.CreatedAt
        };
    }
}
