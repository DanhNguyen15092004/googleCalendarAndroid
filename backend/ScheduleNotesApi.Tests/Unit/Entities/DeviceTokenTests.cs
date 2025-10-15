using System.ComponentModel.DataAnnotations;
using Xunit;

namespace ScheduleNotesApi.Tests.Unit.Entities;

public class DeviceTokenTests
{
    [Fact]
    public void DeviceToken_WithValidData_ShouldPassValidation()
    {
        // Arrange
        var deviceToken = new ScheduleNotesApi.Data.Entities.DeviceToken
        {
            DeviceTokenId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Token = "valid_fcm_token_string",
            Platform = "android",
            DeviceName = "Samsung Galaxy S23",
            IsActive = true
        };

        // Act
        var validationResults = ValidateModel(deviceToken);

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void DeviceToken_WithEmptyToken_ShouldFailValidation()
    {
        // Arrange
        var deviceToken = new ScheduleNotesApi.Data.Entities.DeviceToken
        {
            DeviceTokenId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Token = "", // Empty token - should fail
            Platform = "android"
        };

        // Act
        var validationResults = ValidateModel(deviceToken);

        // Assert
        Assert.NotEmpty(validationResults);
        Assert.Contains(validationResults, v => v.MemberNames.Contains("Token"));
    }

    [Fact]
    public void DeviceToken_WithInvalidPlatform_ShouldFailValidation()
    {
        // Arrange
        var deviceToken = new ScheduleNotesApi.Data.Entities.DeviceToken
        {
            DeviceTokenId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Token = "valid_token",
            Platform = "windows" // Invalid platform
        };

        // Act
        var validationResults = ValidateModel(deviceToken);

        // Assert
        Assert.NotEmpty(validationResults);
    }

    [Fact]
    public void DeviceToken_DefaultValues_ShouldBeSetCorrectly()
    {
        // Arrange & Act
        var deviceToken = new ScheduleNotesApi.Data.Entities.DeviceToken();

        // Assert
        Assert.True(deviceToken.IsActive); // Should default to true
        Assert.NotEqual(default(DateTime), deviceToken.CreatedAt);
    }

    private List<ValidationResult> ValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        Validator.TryValidateObject(model, validationContext, validationResults, true);
        return validationResults;
    }
}
