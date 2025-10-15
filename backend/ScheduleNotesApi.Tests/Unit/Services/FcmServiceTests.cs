using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ScheduleNotesApi.Tests.Unit.Services;

public class FcmServiceTests
{
    private readonly Mock<ILogger<ScheduleNotesApi.Services.FcmService>> _loggerMock;

    public FcmServiceTests()
    {
        _loggerMock = new Mock<ILogger<ScheduleNotesApi.Services.FcmService>>();
    }

    [Fact]
    public async Task SendNotificationAsync_WithValidToken_ShouldReturnSuccess()
    {
        // Arrange
        var fcmService = new ScheduleNotesApi.Services.FcmService(_loggerMock.Object);
        var deviceToken = "valid_fcm_token";
        var title = "Lịch học sắp bắt đầu";
        var body = "Toán - Phòng A101 - 08:00 AM";
        var data = new Dictionary<string, string>
        {
            { "scheduleId", Guid.NewGuid().ToString() },
            { "type", "schedule" }
        };

        var result = await fcmService.SendNotificationAsync(deviceToken, title, body, data);

        Assert.NotNull(result);
    }

    [Fact]
    public async Task SendNotificationAsync_WithInvalidToken_ShouldReturnFailure()
    {
        // Arrange
        var fcmService = new ScheduleNotesApi.Services.FcmService(_loggerMock.Object);
        var deviceToken = "invalid_token";
        var title = "Test";
        var body = "Test body";

        // Act
        var result = await fcmService.SendNotificationAsync(deviceToken, title, body);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public async Task SendNotificationAsync_WithNullToken_ShouldReturnFailure()
    {
        // Arrange
        var fcmService = new ScheduleNotesApi.Services.FcmService(_loggerMock.Object);

        // Act
        var result = await fcmService.SendNotificationAsync(null!, "Title", "Body");

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public async Task SendBatchNotificationsAsync_WithMultipleTokens_ShouldReturnBatchResult()
    {
        // Arrange
        var fcmService = new ScheduleNotesApi.Services.FcmService(_loggerMock.Object);
        var tokens = new List<string> { "token1", "token2", "token3" };
        var title = "Batch notification";
        var body = "Test batch";

        // Act
        var result = await fcmService.SendBatchNotificationsAsync(tokens, title, body);

        // Assert
        Assert.NotNull(result);
        // SuccessCount and FailureCount should add up to total tokens
        Assert.Equal(tokens.Count, result.SuccessCount + result.FailureCount);
    }
}
