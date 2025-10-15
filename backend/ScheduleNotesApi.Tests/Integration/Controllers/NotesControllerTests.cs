using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Tests.Integration;

namespace ScheduleNotesApi.Tests.Integration.Controllers;

public class NotesControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public NotesControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        // Set up authentication headers if needed
        _client.DefaultRequestHeaders.Add("Authorization", "Bearer test-token");
    }

    [Fact]
    public async Task CreateNote_ShouldReturnCreated()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject for Note",
            SubjectCode = "TSFN101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Create a schedule
        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Test Schedule for Note",
            StartTime = new DateTime(2025, 10, 15, 8, 0, 0),
            EndTime = new DateTime(2025, 10, 15, 10, 0, 0),
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2025, 10, 15)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var schedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Arrange
        var createDto = new CreateNoteDto
        {
            ScheduleId = schedule!.ScheduleId,
            Content = "This is a test note for the schedule."
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/notes", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var note = await response.Content.ReadFromJsonAsync<NoteResponseDto>();
        Assert.NotNull(note);
        Assert.Equal(createDto.Content, note.Content);
        Assert.Equal(createDto.ScheduleId, note.ScheduleId);
    }

    [Fact]
    public async Task GetNotes_ForSchedule_ShouldReturnNotes()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject for Get Notes",
            SubjectCode = "TSGN101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Create a schedule
        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Test Schedule for Get Notes",
            StartTime = new DateTime(2025, 10, 15, 8, 0, 0),
            EndTime = new DateTime(2025, 10, 15, 10, 0, 0),
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2025, 10, 15)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var schedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Create a note
        var createDto = new CreateNoteDto
        {
            ScheduleId = schedule!.ScheduleId,
            Content = "Test note content."
        };

        await _client.PostAsJsonAsync("/api/notes", createDto);

        // Act
        var response = await _client.GetAsync($"/api/notes?scheduleId={schedule.ScheduleId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var notes = await response.Content.ReadFromJsonAsync<List<NoteResponseDto>>();
        Assert.NotNull(notes);
        Assert.Single(notes);
        Assert.Equal(createDto.Content, notes[0].Content);
    }

    [Fact]
    public async Task UpdateNote_ShouldReturnNoContent()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject for Update Note",
            SubjectCode = "TSUN101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Create a schedule
        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Test Schedule for Update Note",
            StartTime = new DateTime(2025, 10, 15, 8, 0, 0),
            EndTime = new DateTime(2025, 10, 15, 10, 0, 0),
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2025, 10, 15)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var schedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Create a note
        var createDto = new CreateNoteDto
        {
            ScheduleId = schedule!.ScheduleId,
            Content = "Original content."
        };

        var createResponse = await _client.PostAsJsonAsync("/api/notes", createDto);
        var note = await createResponse.Content.ReadFromJsonAsync<NoteResponseDto>();

        // Arrange
        var updateDto = new UpdateNoteDto
        {
            Content = "Updated content."
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/notes/{note!.NoteId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteNote_ShouldReturnNoContent()
    {
        // First create a subject
        var subjectDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject for Delete Note",
            SubjectCode = "TSDN101"
        };

        var subjectResponse = await _client.PostAsJsonAsync("/api/subjects", subjectDto);
        var subject = await subjectResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Create a schedule
        var scheduleDto = new CreateScheduleDto
        {
            SubjectId = subject!.SubjectId,
            ScheduleType = "regular",
            Title = "Test Schedule for Delete Note",
            StartTime = new DateTime(2025, 10, 15, 8, 0, 0),
            EndTime = new DateTime(2025, 10, 15, 10, 0, 0),
            StartDate = new DateTime(2025, 10, 15),
            EndDate = new DateTime(2025, 10, 15)
        };

        var scheduleResponse = await _client.PostAsJsonAsync("/api/schedules", scheduleDto);
        var schedule = await scheduleResponse.Content.ReadFromJsonAsync<ScheduleResponseDto>();

        // Create a note
        var createDto = new CreateNoteDto
        {
            ScheduleId = schedule!.ScheduleId,
            Content = "Note to delete."
        };

        var createResponse = await _client.PostAsJsonAsync("/api/notes", createDto);
        var note = await createResponse.Content.ReadFromJsonAsync<NoteResponseDto>();

        // Act
        var response = await _client.DeleteAsync($"/api/notes/{note!.NoteId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}