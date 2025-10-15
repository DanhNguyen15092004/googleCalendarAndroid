namespace ScheduleNotesApi.Services;

public interface INotificationService
{
    Task<NotificationResponseDto?> GetByIdAsync(Guid notificationId, Guid userId);
    Task<NotificationListResponseDto> GetUserNotificationsAsync(
        Guid userId,
        int page,
        int pageSize,
        string? status = null);
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId);
    Task CreateAndSendScheduleNotificationAsync(Guid scheduleId, Guid userId);
}
