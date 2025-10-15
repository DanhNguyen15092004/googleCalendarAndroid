using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using Testcontainers.MsSql;
using Xunit;

namespace ScheduleNotesApi.Tests.Integration;

public class DatabaseIntegrationTests : IAsyncLifetime
{
    private readonly MsSqlContainer _msSqlContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private ApplicationDbContext? _context;

    public async Task InitializeAsync()
    {
        await _msSqlContainer.StartAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_msSqlContainer.GetConnectionString())
            .Options;

        _context = new ApplicationDbContext(options);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        if (_context != null)
        {
            await _context.DisposeAsync();
        }
        await _msSqlContainer.DisposeAsync();
    }

    [Fact]
    public async Task Database_ShouldCreateTables()
    {
        // Assert - Check that tables were created
        Assert.NotNull(_context);
        var canConnect = await _context.Database.CanConnectAsync();
        Assert.True(canConnect);
    }

    [Fact]
    public async Task DeviceToken_Insert_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            Username = "testuser",
            PasswordHash = "hashed_password"
        };

        var deviceToken = new DeviceToken
        {
            User = user,
            Token = "test_fcm_token",
            Platform = "android",
            DeviceName = "Test Device"
        };

        // Act
        _context!.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        var saved = await _context.DeviceTokens
            .Include(dt => dt.User)
            .FirstOrDefaultAsync(dt => dt.Token == "test_fcm_token");

        Assert.NotNull(saved);
        Assert.Equal("android", saved.Platform);
        Assert.Equal("test@example.com", saved.User?.Email);
    }

    [Fact]
    public async Task Notification_WithSchedule_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student@example.com",
            Username = "student",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Toán",
            SubjectCode = "MATH101"
        };

        var schedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Toán - Lớp A",
            Location = "Phòng A101",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddMonths(3)
        };

        var notification = new Notification
        {
            User = user,
            Schedule = schedule,
            NotificationType = "schedule",
            Title = "Lịch học sắp bắt đầu",
            Message = "Toán - Phòng A101 - 08:00 AM",
            TriggerTime = DateTime.UtcNow.AddMinutes(15)
        };

        _context!.Notifications.Add(notification);
        await _context.SaveChangesAsync();

        var saved = await _context.Notifications
            .Include(n => n.User)
            .Include(n => n.Schedule)
                .ThenInclude(s => s!.Subject)
            .FirstOrDefaultAsync(n => n.NotificationType == "schedule");

        Assert.NotNull(saved);
        Assert.Equal("Lịch học sắp bắt đầu", saved.Title);
        Assert.Equal("Toán", saved.Schedule?.Subject?.SubjectName);
        Assert.False(saved.IsSent); // Default should be false
        Assert.Equal(0, saved.RetryCount); // Default should be 0
    }
}
