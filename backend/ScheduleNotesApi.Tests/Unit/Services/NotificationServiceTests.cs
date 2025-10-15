using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.Services;
using Xunit;

namespace ScheduleNotesApi.Tests.Unit.Services;

public class NotificationServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<IFcmService> _fcmServiceMock;
    private readonly Mock<ILogger<NotificationService>> _loggerMock;
    private readonly NotificationService _service;

    public NotificationServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _fcmServiceMock = new Mock<IFcmService>();
        _loggerMock = new Mock<ILogger<NotificationService>>();
        _service = new NotificationService(_context, _fcmServiceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_WithDisabledNotifications_ShouldSkip()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            Username = "testuser",
            PasswordHash = "hashed"
        };
        var preferences = new UserPreferences
        {
            UserId = user.UserId,
            NotificationEnabled = false, // Disabled
            NotificationTimeBefore = 15
        };
        user.UserPreferences = preferences;

        var subject = new Subject
        {
            UserId = user.UserId,
            SubjectName = "Toán"
        };

        var schedule = new Schedule
        {
            UserId = user.UserId,
            SubjectId = subject.SubjectId,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Toán",
            Location = "A101",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddMonths(3)
        };

        _context.Users.Add(user);
        _context.UserPreferences.Add(preferences);
        _context.Subjects.Add(subject);
        _context.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Act
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert - FCM should NOT be called
        _fcmServiceMock.Verify(
            x => x.SendNotificationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_WithNoDeviceTokens_ShouldNotSend()
    {
        // Arrange
        var user = CreateTestUserWithSchedule(out var schedule);
        await _context.SaveChangesAsync();

        // Act - User has no device tokens
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert
        _fcmServiceMock.Verify(
            x => x.SendNotificationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_WithValidToken_ShouldSendSuccessfully()
    {
        // Arrange
        var user = CreateTestUserWithSchedule(out var schedule);
        var deviceToken = new DeviceToken
        {
            UserId = user.UserId,
            Token = "valid_fcm_token",
            Platform = "android",
            IsActive = true
        };
        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        _fcmServiceMock
            .Setup(x => x.SendNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(new FcmResult { Success = true, MessageId = "msg123" });

        // Act
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert
        _fcmServiceMock.Verify(
            x => x.SendNotificationAsync(
                "valid_fcm_token",
                "Lịch học sắp bắt đầu",
                It.Is<string>(s => s.Contains("Toán") && s.Contains("A101")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);

        // Check notification was saved
        var notification = await _context.Notifications.FirstOrDefaultAsync();
        Assert.NotNull(notification);
        Assert.True(notification.IsSent);
        Assert.NotNull(notification.SentAt);
        Assert.Equal("msg123", notification.FcmMessageId);
        Assert.Equal(0, notification.RetryCount);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_WithFailedSend_ShouldRetry3Times()
    {
        // Arrange
        var user = CreateTestUserWithSchedule(out var schedule);
        var deviceToken = new DeviceToken
        {
            UserId = user.UserId,
            Token = "failing_token",
            Platform = "android",
            IsActive = true
        };
        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        // Mock FCM to fail 3 times
        _fcmServiceMock
            .Setup(x => x.SendNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(new FcmResult
            {
                Success = false,
                ErrorMessage = "Network error"
            });

        // Act
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert - Should retry 3 times (total 4 attempts: 1 initial + 3 retries)
        _fcmServiceMock.Verify(
            x => x.SendNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Exactly(4)); // 1 initial + 3 retries

        // Check notification was saved with failure
        var notification = await _context.Notifications.FirstOrDefaultAsync();
        Assert.NotNull(notification);
        Assert.False(notification.IsSent);
        Assert.Null(notification.SentAt);
        Assert.Equal(3, notification.RetryCount);
        Assert.Contains("Network error", notification.ErrorMessage);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_WithInvalidToken_ShouldDeactivateToken()
    {
        // Arrange
        var user = CreateTestUserWithSchedule(out var schedule);
        var deviceToken = new DeviceToken
        {
            UserId = user.UserId,
            Token = "invalid_token",
            Platform = "android",
            IsActive = true
        };
        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        _fcmServiceMock
            .Setup(x => x.SendNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(new FcmResult
            {
                Success = false,
                ErrorMessage = "Invalid token",
                IsTokenInvalid = true
            });

        // Act
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert - Token should be deactivated
        var updatedToken = await _context.DeviceTokens.FindAsync(deviceToken.DeviceTokenId);
        Assert.False(updatedToken!.IsActive);
    }

    [Fact]
    public async Task CreateAndSendScheduleNotificationAsync_AlreadySentToday_ShouldSkip()
    {
        // Arrange
        var user = CreateTestUserWithSchedule(out var schedule);
        var deviceToken = new DeviceToken
        {
            UserId = user.UserId,
            Token = "valid_token",
            Platform = "android",
            IsActive = true
        };

        // Create existing notification for today
        var existingNotification = new Notification
        {
            UserId = user.UserId,
            ScheduleId = schedule.ScheduleId,
            NotificationType = "schedule",
            Title = "Already sent",
            TriggerTime = DateTime.UtcNow,
            IsSent = true
        };

        _context.DeviceTokens.Add(deviceToken);
        _context.Notifications.Add(existingNotification);
        await _context.SaveChangesAsync();

        // Act
        await _service.CreateAndSendScheduleNotificationAsync(schedule.ScheduleId, user.UserId);

        // Assert - Should NOT send again
        _fcmServiceMock.Verify(
            x => x.SendNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task GetUserNotificationsAsync_ShouldReturnPaginatedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            UserId = userId,
            Email = "test@example.com",
            Username = "testuser",
            PasswordHash = "hashed"
        };
        _context.Users.Add(user);

        // Create 25 notifications
        for (int i = 0; i < 25; i++)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                NotificationType = "schedule",
                Title = $"Notification {i}",
                Message = $"Message {i}",
                TriggerTime = DateTime.UtcNow.AddMinutes(i),
                IsSent = i % 2 == 0 // Half sent, half pending
            });
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUserNotificationsAsync(userId, page: 1, pageSize: 10);

        // Assert
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(10, result.Items.Count);
        Assert.Equal(1, result.Page);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task MarkAsReadAsync_WithValidNotification_ShouldMarkAsRead()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            UserId = userId,
            Email = "test@example.com",
            Username = "testuser",
            PasswordHash = "hashed"
        };
        var notification = new Notification
        {
            UserId = userId,
            NotificationType = "schedule",
            Title = "Test",
            TriggerTime = DateTime.UtcNow,
            IsRead = false
        };
        _context.Users.Add(user);
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.MarkAsReadAsync(notification.NotificationId, userId);

        // Assert
        Assert.True(result);
        var updated = await _context.Notifications.FindAsync(notification.NotificationId);
        Assert.True(updated!.IsRead);
        Assert.NotNull(updated.ReadAt);
    }

    private User CreateTestUserWithSchedule(out Schedule schedule)
    {
        var user = new User
        {
            Email = "test@example.com",
            Username = "testuser",
            PasswordHash = "hashed"
        };

        var preferences = new UserPreferences
        {
            UserId = user.UserId,
            NotificationEnabled = true,
            NotificationTimeBefore = 15
        };

        var subject = new Subject
        {
            UserId = user.UserId,
            SubjectName = "Toán",
            SubjectCode = "MATH101"
        };

        schedule = new Schedule
        {
            UserId = user.UserId,
            SubjectId = subject.SubjectId,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Toán",
            Location = "A101",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddMonths(3)
        };

        _context.Users.Add(user);
        _context.UserPreferences.Add(preferences);
        _context.Subjects.Add(subject);
        _context.Schedules.Add(schedule);

        return user;
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
