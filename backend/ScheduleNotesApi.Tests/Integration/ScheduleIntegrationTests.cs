using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using Testcontainers.MsSql;
using Xunit;

namespace ScheduleNotesApi.Tests.Integration;

public class ScheduleIntegrationTests : IAsyncLifetime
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
    public async Task Schedule_CreateWeeklyRecurring_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student1@example.com",
            Username = "student1",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Lập Trình C#",
            SubjectCode = "CS301"
        };

        // Weekly recurring: Every Monday and Wednesday from Sept to Dec 2025
        var schedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Lập Trình C# - Lớp A",
            Location = "Phòng B201",
            RoomNumber = "B201",
            StartTime = new DateTime(2025, 9, 1, 8, 0, 0), // 8:00 AM
            EndTime = new DateTime(2025, 9, 1, 10, 0, 0),   // 10:00 AM
            StartDate = new DateTime(2025, 9, 1),
            EndDate = new DateTime(2025, 12, 31),
            IsRecurring = true,
            RecurrenceRule = "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20251231T235959Z" // Every Monday and Wednesday
        };

        // Act
        _context!.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Schedules
            .Include(s => s.Subject)
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Title == "Lập Trình C# - Lớp A");

        Assert.NotNull(saved);
        Assert.True(saved.IsRecurring);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20251231T235959Z", saved.RecurrenceRule);
        Assert.Equal("Lập Trình C#", saved.Subject?.SubjectName);
        Assert.Equal(new DateTime(2025, 9, 1), saved.StartDate);
        Assert.Equal(new DateTime(2025, 12, 31), saved.EndDate);
    }

    [Fact]
    public async Task Schedule_CreateDailyRecurring_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student2@example.com",
            Username = "student2",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Tiếng Anh",
            SubjectCode = "ENG101"
        };

        // Daily recurring: Monday to Friday from Oct to Nov 2025
        var schedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Tiếng Anh Giao Tiếp",
            Location = "Phòng C101",
            RoomNumber = "C101",
            StartTime = new DateTime(2025, 10, 1, 14, 0, 0), // 2:00 PM
            EndTime = new DateTime(2025, 10, 1, 16, 0, 0),   // 4:00 PM
            StartDate = new DateTime(2025, 10, 1),
            EndDate = new DateTime(2025, 11, 30),
            IsRecurring = true,
            RecurrenceRule = "FREQ=DAILY;BYDAY=MO,TU,WE,TH,FR;UNTIL=20251130T235959Z" // Monday to Friday
        };

        // Act
        _context!.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Schedules
            .Include(s => s.Subject)
            .FirstOrDefaultAsync(s => s.Title == "Tiếng Anh Giao Tiếp");

        Assert.NotNull(saved);
        Assert.True(saved.IsRecurring);
        Assert.Contains("FREQ=DAILY", saved.RecurrenceRule);
        Assert.Contains("BYDAY=MO,TU,WE,TH,FR", saved.RecurrenceRule);
        Assert.Equal("Tiếng Anh", saved.Subject?.SubjectName);
    }

    [Fact]
    public async Task Schedule_CreateMonthlyRecurring_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student3@example.com",
            Username = "student3",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Seminar Khoa Học",
            SubjectCode = "SEM401"
        };

        // Monthly recurring: Every 15th of the month from Oct 2025 to Mar 2026
        var schedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "event",
            Title = "Seminar Hàng Tháng",
            Location = "Hội Trường A",
            StartTime = new DateTime(2025, 10, 15, 9, 0, 0), // 9:00 AM
            EndTime = new DateTime(2025, 10, 15, 11, 0, 0),  // 11:00 AM
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2026, 3, 15),
            IsRecurring = true,
            RecurrenceRule = "FREQ=MONTHLY;BYMONTHDAY=15;UNTIL=20260315T235959Z" // 15th of every month
        };

        // Act
        _context!.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Schedules
            .Include(s => s.Subject)
            .FirstOrDefaultAsync(s => s.Title == "Seminar Hàng Tháng");

        Assert.NotNull(saved);
        Assert.True(saved.IsRecurring);
        Assert.Contains("FREQ=MONTHLY", saved.RecurrenceRule);
        Assert.Contains("BYMONTHDAY=15", saved.RecurrenceRule);
        Assert.Equal("Seminar Khoa Học", saved.Subject?.SubjectName);
    }

    [Fact]
    public async Task Schedule_CreateNonRecurring_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student5@example.com",
            Username = "student5",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Thi Cuối Kỳ",
            SubjectCode = "EXAM101"
        };

        // One-time exam schedule
        var schedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "exam",
            Title = "Thi Cuối Kỳ - Toán",
            Location = "Phòng Thi A",
            RoomNumber = "A001",
            StartTime = new DateTime(2025, 12, 20, 8, 0, 0), // 8:00 AM
            EndTime = new DateTime(2025, 12, 20, 10, 0, 0),  // 10:00 AM
            StartDate = new DateTime(2025, 12, 20),
            EndDate = new DateTime(2025, 12, 20),
            IsRecurring = false,
            RecurrenceRule = null
        };

        // Act
        _context!.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Schedules
            .Include(s => s.Subject)
            .FirstOrDefaultAsync(s => s.Title == "Thi Cuối Kỳ - Toán");

        Assert.NotNull(saved);
        Assert.False(saved.IsRecurring);
        Assert.Null(saved.RecurrenceRule);
        Assert.Equal("Thi Cuối Kỳ - Toán", saved.Title);
        Assert.Equal("exam", saved.ScheduleType);
    }
}