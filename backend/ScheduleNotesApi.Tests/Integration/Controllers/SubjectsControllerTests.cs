using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Tests.Integration;

namespace ScheduleNotesApi.Tests.Integration.Controllers;

public class SubjectsControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SubjectsControllerTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        // Set up authentication headers if needed
        _client.DefaultRequestHeaders.Add("Authorization", "Bearer test-token");
    }

    [Fact]
    public async Task CreateSubject_ShouldReturnCreated_WhenValidData()
    {
        // Arrange
        var createDto = new CreateSubjectDto
        {
            SubjectName = "Test Subject",
            SubjectCode = "TS101",
            Credits = 3,
            Color = "#FF5733",
            Description = "Test subject description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/subjects", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<SubjectResponseDto>();
        Assert.NotNull(result);
        Assert.Equal("Test Subject", result.SubjectName);
        Assert.Equal("TS101", result.SubjectCode);
        Assert.Equal(3, result.Credits);
        Assert.Equal("#FF5733", result.Color);
    }

    [Fact]
    public async Task GetSubjects_ShouldReturnSubjects_WhenAuthenticated()
    {
        // Act
        var response = await _client.GetAsync("/api/subjects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<SubjectResponseDto>>();
        Assert.NotNull(result);
    }

    [Fact]
    public async Task GetSubject_ShouldReturnSubject_WhenExists()
    {
        // First create a subject
        var createDto = new CreateSubjectDto
        {
            SubjectName = "Get Test Subject",
            SubjectCode = "GTS101"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/subjects", createDto);
        var createdSubject = await createResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Act
        var response = await _client.GetAsync($"/api/subjects/{createdSubject!.SubjectId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<SubjectResponseDto>();
        Assert.NotNull(result);
        Assert.Equal(createdSubject.SubjectId, result.SubjectId);
        Assert.Equal("Get Test Subject", result.SubjectName);
    }

    [Fact]
    public async Task UpdateSubject_ShouldReturnNoContent_WhenValidData()
    {
        // First create a subject
        var createDto = new CreateSubjectDto
        {
            SubjectName = "Update Test Subject",
            SubjectCode = "UTS101"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/subjects", createDto);
        var createdSubject = await createResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Arrange update
        var updateDto = new UpdateSubjectDto
        {
            SubjectName = "Updated Subject Name",
            SubjectCode = "USN101",
            Credits = 4,
            Color = "#3498DB"
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/subjects/{createdSubject!.SubjectId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteSubject_ShouldReturnNoContent_WhenExists()
    {
        // First create a subject
        var createDto = new CreateSubjectDto
        {
            SubjectName = "Delete Test Subject",
            SubjectCode = "DTS101"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/subjects", createDto);
        var createdSubject = await createResponse.Content.ReadFromJsonAsync<SubjectResponseDto>();

        // Act
        var response = await _client.DeleteAsync($"/api/subjects/{createdSubject!.SubjectId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}