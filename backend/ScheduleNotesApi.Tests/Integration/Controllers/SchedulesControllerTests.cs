using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Tests.Integration;

namespace ScheduleNotesApi.Tests.Integration.Controllers;

public class SchedulesControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SchedulesControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        // Set up authentication headers if needed
        _client.DefaultRequestHeaders.Add("Authorization", "Bearer test-token");
    }

    [Fact]
    public async Task CreateSchedule_WithWeeklyRecurring_ShouldReturnCreated()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject for Schedule",
            SubjectCode = "TSFS101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange
        var createDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Weekly Math Class",
            Location = "Room A101",
            RoomNumber = "A101",
            StartTime = new DateTime(2025, 9, 1, 8, 0, 0),
            EndTime = new DateTime(2025, 9, 1, 10, 0, 0),
            StartDate = new DateTime(2025, 9, 1),
            EndDate = new DateTime(2025, 12, 31),
            IsRecurring = true,
            RecurrenceRule = "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20251231T235959Z"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/schedules", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ScheduleResponseDto>();
        Assert.NotNull(result);
        Assert.Equal("Weekly Math Class", result.Title);
        Assert.True(result.IsRecurring);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20251231T235959Z", result.RecurrenceRule);
        Assert.Equal(subject.SubjectId, result.SubjectId);
    }

    [Fact]
    public async Task CreateSchedule_WithDailyRecurring_ShouldReturnCreated()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "English Subject",
            SubjectCode = "ENG101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange
        var createDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Daily English Class",
            Location = "Room B201",
            RoomNumber = "B201",
            StartTime = new DateTime(2025, 10, 1, 14, 0, 0),
            EndTime = new DateTime(2025, 10, 1, 16, 0, 0),
            StartDate = new DateTime(2025, 10, 1),
            EndDate = new DateTime(2025, 11, 30),
            IsRecurring = true,
            RecurrenceRule = "FREQ=DAILY;BYDAY=MO,TU,WE,TH,FR;UNTIL=20251130T235959Z"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/schedules", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ScheduleResponseDto>();
        Assert.NotNull(result);
        Assert.True(result.IsRecurring);
        Assert.Contains("FREQ=DAILY", result.RecurrenceRule);
        Assert.Contains("BYDAY=MO,TU,WE,TH,FR", result.RecurrenceRule);
    }

    [Fact]
    public async Task CreateSchedule_WithMonthlyRecurring_ShouldReturnCreated()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Seminar Subject",
            SubjectCode = "SEM401"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange
        var createDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "event",
            Title = "Monthly Seminar",
            Location = "Auditorium",
            StartTime = new DateTime(2025, 10, 15, 9, 0, 0),
            EndTime = new DateTime(2025, 10, 15, 11, 0, 0),
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2026, 3, 15),
            IsRecurring = true,
            RecurrenceRule = "FREQ=MONTHLY;BYMONTHDAY=15;UNTIL=20260315T235959Z"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/schedules", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ScheduleResponseDto>();
        Assert.NotNull(result);
        Assert.True(result.IsRecurring);
        Assert.Contains("FREQ=MONTHLY", result.RecurrenceRule);
        Assert.Contains("BYMONTHDAY=15", result.RecurrenceRule);
    }

    [Fact]
    public async Task CreateSchedule_WithNonRecurring_ShouldReturnCreated()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Exam Subject",
            SubjectCode = "EXAM101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange
        var createDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "exam",
            Title = "Final Exam",
            Location = "Exam Hall A",
            RoomNumber = "EH-A",
            StartTime = new DateTime(2025, 12, 20, 8, 0, 0),
            EndTime = new DateTime(2025, 12, 20, 10, 0, 0),
            StartDate = new DateTime(2025, 12, 20),
            EndDate = new DateTime(2025, 12, 20),
            IsRecurring = false
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/schedules", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ScheduleResponseDto>();
        Assert.NotNull(result);
        Assert.False(result.IsRecurring);
        Assert.Null(result.RecurrenceRule);
        Assert.Equal("exam", result.ScheduleType);
    }

    [Fact]
    public async Task GetSchedules_ShouldReturnSchedules_WhenAuthenticated()
    {
        // Act
        var response = await _client.GetAsync("/api/schedules");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<ScheduleResponseDto>>();
        Assert.NotNull(result);
    }

    [Fact]
    public async Task GetSchedule_ShouldReturnSchedule_WhenExists()
    {
        // First create subject and schedule
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Get Test Subject",
            SubjectCode = "GTS101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            Title = "Get Test Schedule",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(7)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var createdSchedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Act
        var response = await _client.GetAsync($"/api/schedules/{createdSchedule!.ScheduleId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ScheduleResponseDto>();
        Assert.NotNull(result);
        Assert.Equal(createdSchedule.ScheduleId, result.ScheduleId);
        Assert.Equal("Get Test Schedule", result.Title);
    }

    [Fact]
    public async Task UpdateSchedule_ShouldReturnNoContent_WhenValidData()
    {
        // First create subject and schedule
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Update Test Subject",
            SubjectCode = "UTS101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            Title = "Update Test Schedule",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(7)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var createdSchedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Arrange update
        var updateDto = new UpdateScheduleDto
        {
            ScheduleType = "regular",
            Title = "Updated Schedule Title",
            Location = "Updated Location",
            StartTime = DateTime.UtcNow.AddHours(2),
            EndTime = DateTime.UtcNow.AddHours(3),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(14),
            IsRecurring = false
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/schedules/{createdSchedule!.ScheduleId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteSchedule_ShouldReturnNoContent_WhenExists()
    {
        // First create subject and schedule
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Delete Test Subject",
            SubjectCode = "DTS101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            Title = "Delete Test Schedule",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(7)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var createdSchedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Act
        var response = await _client.DeleteAsync($"/api/schedules/{createdSchedule!.ScheduleId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task CreateSchedule_ShouldReturnBadRequest_WhenInvalidRrule()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Invalid RRULE Subject",
            SubjectCode = "IRR101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange with invalid RRULE
        var createDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            Title = "Invalid RRULE Schedule",
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(2),
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(7),
            IsRecurring = true,
            RecurrenceRule = "INVALID_RULE" // Invalid - doesn't start with FREQ=
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/schedules", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}