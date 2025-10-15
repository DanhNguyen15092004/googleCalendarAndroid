using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using Xunit;

namespace ScheduleNotesApi.Tests.Integration.Controllers;

public class DeviceTokensControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public DeviceTokensControllerTests(TestWebApplicationFactory factory)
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
    public async Task RegisterDeviceToken_ShouldReturnCreated()
    {
        // Arrange
        var request = new
        {
            deviceToken = "test_fcm_token_" + Guid.NewGuid(),
            platform = "android",
            deviceName = "Test Device"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/devicetokens", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var context = GetDbContext();
        var deviceToken = await context.DeviceTokens.FirstOrDefaultAsync(dt => dt.Token == request.deviceToken);
        Assert.NotNull(deviceToken);
        Assert.Equal("android", deviceToken.Platform);
        Assert.Equal(Guid.Parse(TestAuthHandler.TestUserId), deviceToken.UserId);
    }

    [Fact]
    public async Task DeactivateDeviceToken_ShouldReturnNoContent()
    {
        // Arrange
        var testUserId = Guid.Parse(TestAuthHandler.TestUserId);
        Guid deviceTokenId;

        using (var context = GetDbContext())
        {
            var deviceToken = new DeviceToken
            {
                UserId = testUserId,
                Token = "token_to_deactivate_" + Guid.NewGuid(),
                Platform = "android",
                IsActive = true
            };
            context.DeviceTokens.Add(deviceToken);
            await context.SaveChangesAsync();
            deviceTokenId = deviceToken.DeviceTokenId;
        }

        // Verify it was saved
        using (var context = GetDbContext())
        {
            var saved = await context.DeviceTokens.FindAsync(deviceTokenId);
            Assert.NotNull(saved);
            Assert.True(saved.IsActive);
        }

        // Act
        var response = await _client.DeleteAsync($"/api/devicetokens/{deviceTokenId}");

        // Assert - Log response for debugging
        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            var content = await response.Content.ReadAsStringAsync();
            throw new Exception($"Expected NoContent but got {response.StatusCode}. Response: {content}. TokenId: {deviceTokenId}, UserId: {testUserId}");
        }
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var contextForAssert = GetDbContext();
        var updatedToken = await contextForAssert.DeviceTokens.FindAsync(deviceTokenId);
        Assert.False(updatedToken!.IsActive);
    }
}