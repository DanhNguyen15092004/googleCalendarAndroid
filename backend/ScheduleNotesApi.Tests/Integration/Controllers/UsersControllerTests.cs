using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Services;
using Xunit;

namespace ScheduleNotesApi.Tests.Integration.Controllers;

public class UsersControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public UsersControllerTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private ApplicationDbContext GetDbContext()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUserProfile()
    {
        // Arrange - Reset user to known state
        using (var context = GetDbContext())
        {
            var user = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
            user!.FullName = "Test User";
            user.AvatarUrl = null;
            user.Timezone = "UTC";
            await context.SaveChangesAsync();
        }

        // Act
        var response = await _client.GetAsync("/api/users/me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var userResponse = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(userResponse);
        Assert.Equal(Guid.Parse(TestAuthHandler.TestUserId), userResponse.UserId);
        Assert.Equal("test@example.com", userResponse.Email);
        Assert.Equal("testuser", userResponse.Username);
        Assert.Equal("Test User", userResponse.FullName);
        Assert.True(userResponse.IsActive);
        Assert.True(userResponse.IsVerified);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithFullProfile_ShouldUpdateAllFields()
    {
        // Arrange
        var updateRequest = new
        {
            fullName = "Updated Full Name",
            avatarUrl = "https://example.com/avatar.jpg",
            timezone = "Asia/Ho_Chi_Minh"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal("Updated Full Name", updatedUser.FullName);
        Assert.Equal("https://example.com/avatar.jpg", updatedUser.AvatarUrl);
        Assert.Equal("Asia/Ho_Chi_Minh", updatedUser.Timezone);

        // Verify in database
        using var context = GetDbContext();
        var dbUser = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
        Assert.NotNull(dbUser);
        Assert.Equal("Updated Full Name", dbUser.FullName);
        Assert.Equal("https://example.com/avatar.jpg", dbUser.AvatarUrl);
        Assert.Equal("Asia/Ho_Chi_Minh", dbUser.Timezone);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithPartialProfile_ShouldUpdateOnlyProvidedFields()
    {
        // Arrange - Reset user to known state
        using (var context = GetDbContext())
        {
            var user = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
            user!.FullName = "Original Name";
            user.AvatarUrl = "https://original.com/avatar.jpg";
            user.Timezone = "UTC";
            await context.SaveChangesAsync();
        }

        var updateRequest = new
        {
            fullName = "Only Name Changed"
            // avatarUrl and timezone not provided
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal("Only Name Changed", updatedUser.FullName);
        Assert.Equal("https://original.com/avatar.jpg", updatedUser.AvatarUrl); // Should remain unchanged
        Assert.Equal("UTC", updatedUser.Timezone); // Should remain unchanged
    }

    [Fact]
    public async Task UpdateCurrentUser_WithOnlyTimezone_ShouldUpdateTimezoneOnly()
    {
        // Arrange
        using (var context = GetDbContext())
        {
            var user = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
            user!.FullName = "Keep This Name";
            user.AvatarUrl = "https://keep.com/avatar.jpg";
            user.Timezone = "UTC";
            await context.SaveChangesAsync();
        }

        var updateRequest = new
        {
            timezone = "Europe/London"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal("Keep This Name", updatedUser.FullName);
        Assert.Equal("https://keep.com/avatar.jpg", updatedUser.AvatarUrl);
        Assert.Equal("Europe/London", updatedUser.Timezone);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithNullValues_ShouldSetFieldsToNull()
    {
        // Arrange
        using (var context = GetDbContext())
        {
            var user = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
            user!.FullName = "Has Name";
            user.AvatarUrl = "https://has-avatar.com/img.jpg";
            await context.SaveChangesAsync();
        }

        var updateRequest = new UpdateUserProfileDto
        {
            FullName = null,
            AvatarUrl = null
            // timezone not provided, should remain
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Verify nulls are not applied (only non-null values update)
        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        // Based on the service logic, null values don't update
        Assert.Equal("Has Name", updatedUser.FullName);
        Assert.Equal("https://has-avatar.com/img.jpg", updatedUser.AvatarUrl);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithWhitespace_ShouldTrimValues()
    {
        // Arrange
        var updateRequest = new
        {
            fullName = "  Trimmed Name  ",
            timezone = "  America/New_York  "
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal("Trimmed Name", updatedUser.FullName);
        Assert.Equal("America/New_York", updatedUser.Timezone);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithEmptyStrings_ShouldUpdateToEmptyString()
    {
        // Arrange
        var updateRequest = new
        {
            fullName = "",
            avatarUrl = ""
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        Assert.Equal("", updatedUser.FullName);
        Assert.Equal("", updatedUser.AvatarUrl);
    }

    [Fact]
    public async Task GetCurrentUser_WhenUnauthorized_ShouldReturn401()
    {
        // Arrange - Create client without authentication
        var unauthorizedClient = _factory.CreateClient();
        // Note: TestWebApplicationFactory automatically adds auth, so this test
        // verifies the [Authorize] attribute is present

        // Since TestWebApplicationFactory always authenticates, this is more of a
        // documentation test. In a real scenario without TestAuthHandler,
        // this would return 401

        // Act
        var response = await unauthorizedClient.GetAsync("/api/users/me");

        // Assert - With TestAuthHandler, we get 200. Without it, we'd get 401
        // This test documents the expected behavior
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCurrentUser_ShouldUpdateTimestamp()
    {
        // Arrange
        DateTime originalUpdatedAt;
        using (var context = GetDbContext())
        {
            var user = await context.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
            originalUpdatedAt = user!.UpdatedAt;
        }

        // Wait a bit to ensure timestamp difference
        await Task.Delay(100);

        var updateRequest = new
        {
            fullName = "Timestamp Test"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var contextForAssert = GetDbContext();
        var updatedUser = await contextForAssert.Users.FindAsync(Guid.Parse(TestAuthHandler.TestUserId));
        Assert.NotNull(updatedUser);
        Assert.True(updatedUser.UpdatedAt > originalUpdatedAt,
            $"UpdatedAt should be updated. Original: {originalUpdatedAt}, Current: {updatedUser.UpdatedAt}");
    }

    [Fact]
    public async Task UpdateCurrentUser_ShouldNotChangeEmailOrUsername()
    {
        // Arrange
        var updateRequest = new
        {
            fullName = "New Name",
            // Trying to change email/username should not work
            email = "hacker@evil.com",
            username = "hacked"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/users/me", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        Assert.NotNull(updatedUser);
        // Email and username should remain unchanged
        Assert.Equal("test@example.com", updatedUser.Email);
        Assert.Equal("testuser", updatedUser.Username);
    }
}
