using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.Services;
using Xunit;

namespace ScheduleNotesApi.Tests.Unit.Services;

public class DeviceTokenServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<DeviceTokenService>> _loggerMock;
    private readonly DeviceTokenService _service;

    public DeviceTokenServiceTests()
    {
        // Setup in-memory database for unit tests (faster than testcontainers)
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _loggerMock = new Mock<ILogger<DeviceTokenService>>();
        _service = new DeviceTokenService(_context, _loggerMock.Object);
    }

    [Fact]
    public async Task RegisterTokenAsync_WithNewToken_ShouldCreateNew()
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
        await _context.SaveChangesAsync();

        var dto = new RegisterDeviceTokenDto
        {
            DeviceToken = "new_fcm_token_123",
            Platform = "android",
            DeviceName = "Samsung Galaxy S23"
        };

        // Act
        var result = await _service.RegisterTokenAsync(dto, userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.UserId);
        Assert.Equal("new_fcm_token_123", result.DeviceToken);
        Assert.Equal("android", result.Platform);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task RegisterTokenAsync_WithExistingToken_ShouldUpdate()
    {
        // Arrange
        var user1 = new User
        {
            Email = "user1@example.com",
            Username = "user1",
            PasswordHash = "hashed"
        };
        var user2 = new User
        {
            Email = "user2@example.com",
            Username = "user2",
            PasswordHash = "hashed"
        };
        _context.Users.AddRange(user1, user2);

        var existingToken = new DeviceToken
        {
            UserId = user1.UserId,
            Token = "existing_token",
            Platform = "android",
            IsActive = false
        };
        _context.DeviceTokens.Add(existingToken);
        await _context.SaveChangesAsync();

        var dto = new RegisterDeviceTokenDto
        {
            DeviceToken = "existing_token",
            Platform = "ios",
            DeviceName = "iPhone 15"
        };

        // Act - User2 registers same token (e.g., app reinstalled on same device)
        var result = await _service.RegisterTokenAsync(dto, user2.UserId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(user2.UserId, result.UserId); // Should update to new user
        Assert.Equal("ios", result.Platform); // Should update platform
        Assert.True(result.IsActive); // Should reactivate
    }

    [Fact]
    public async Task DeactivateTokenAsync_WithValidToken_ShouldDeactivate()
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
        var deviceToken = new DeviceToken
        {
            UserId = userId,
            Token = "token_to_deactivate",
            Platform = "android",
            IsActive = true
        };
        _context.Users.Add(user);
        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeactivateTokenAsync(deviceToken.DeviceTokenId, userId);

        // Assert
        Assert.True(result);
        var updated = await _context.DeviceTokens.FindAsync(deviceToken.DeviceTokenId);
        Assert.False(updated!.IsActive);
    }

    [Fact]
    public async Task DeactivateTokenAsync_WithWrongUser_ShouldReturnFalse()
    {
        // Arrange
        var user1Id = Guid.NewGuid();
        var user2Id = Guid.NewGuid();
        var user1 = new User
        {
            UserId = user1Id,
            Email = "user1@example.com",
            Username = "user1",
            PasswordHash = "hashed"
        };
        var deviceToken = new DeviceToken
        {
            UserId = user1Id,
            Token = "user1_token",
            Platform = "android"
        };
        _context.Users.Add(user1);
        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        // Act - User2 tries to deactivate User1's token
        var result = await _service.DeactivateTokenAsync(deviceToken.DeviceTokenId, user2Id);

        // Assert
        Assert.False(result); // Should fail - not owned by user2
    }

    [Fact]
    public async Task DeactivateTokenAsync_WithNonExistentToken_ShouldReturnFalse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var nonExistentTokenId = Guid.NewGuid();

        // Act
        var result = await _service.DeactivateTokenAsync(nonExistentTokenId, userId);

        // Assert
        Assert.False(result);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
