using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using Testcontainers.MsSql;
using Xunit;

namespace ScheduleNotesApi.Tests.Integration;

public class SubjectIntegrationTests : IAsyncLifetime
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
    public async Task Subject_CreateWithBasicInfo_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "teacher@example.com",
            Username = "teacher",
            PasswordHash = "hashed_password"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Toán Cao Cấp",
            SubjectCode = "MATH201",
            Credits = 4,
            Color = "#FF5733",
            Description = "Môn toán nâng cao cho kỹ sư"
        };

        // Act
        _context!.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Subjects
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.SubjectCode == "MATH201");

        Assert.NotNull(saved);
        Assert.Equal("Toán Cao Cấp", saved.SubjectName);
        Assert.Equal(4, saved.Credits);
        Assert.Equal("#FF5733", saved.Color);
        Assert.Equal("teacher@example.com", saved.User?.Email);
    }

    [Fact]
    public async Task Subject_WithMultipleSchedules_ShouldWork()
    {
        // Arrange
        var user = new User
        {
            Email = "student4@example.com",
            Username = "student4",
            PasswordHash = "hashed"
        };

        var subject = new Subject
        {
            User = user,
            SubjectName = "Vật Lý Đại Cương",
            SubjectCode = "PHY101",
            Credits = 3,
            Color = "#3498DB"
        };

        // Weekly theory class
        var theorySchedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Vật Lý - Lý Thuyết",
            Location = "Phòng D301",
            StartTime = new DateTime(2025, 9, 1, 7, 0, 0),
            EndTime = new DateTime(2025, 9, 1, 9, 0, 0),
            StartDate = new DateTime(2025, 9, 1),
            EndDate = new DateTime(2025, 12, 31),
            IsRecurring = true,
            RecurrenceRule = "FREQ=WEEKLY;BYDAY=TU;UNTIL=20251231T235959Z" // Every Tuesday
        };

        // Weekly lab class
        var labSchedule = new Schedule
        {
            User = user,
            Subject = subject,
            ScheduleType = "regular",
            Title = "Vật Lý - Thực Hành",
            Location = "Phòng Lab 02",
            StartTime = new DateTime(2025, 9, 4, 13, 0, 0),
            EndTime = new DateTime(2025, 9, 4, 16, 0, 0),
            StartDate = new DateTime(2025, 9, 4),
            EndDate = new DateTime(2025, 12, 31),
            IsRecurring = true,
            RecurrenceRule = "FREQ=WEEKLY;BYDAY=FR;UNTIL=20251231T235959Z" // Every Friday
        };

        subject.Schedules.Add(theorySchedule);
        subject.Schedules.Add(labSchedule);

        // Act
        _context!.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Subjects
            .Include(s => s.Schedules)
            .FirstOrDefaultAsync(s => s.SubjectCode == "PHY101");

        Assert.NotNull(saved);
        Assert.Equal(2, saved.Schedules.Count);
        Assert.Contains(saved.Schedules, s => s.Title == "Vật Lý - Lý Thuyết" && s.RecurrenceRule!.Contains("BYDAY=TU"));
        Assert.Contains(saved.Schedules, s => s.Title == "Vật Lý - Thực Hành" && s.RecurrenceRule!.Contains("BYDAY=FR"));
    }
}