using System.ComponentModel.DataAnnotations;

namespace ScheduleNotesApi.Services;

public class RegisterDeviceTokenDto
{
    [Required]
    [StringLength(500)]
    public string DeviceToken { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(android|ios)$", ErrorMessage = "Platform must be 'android' or 'ios'")]
    public string Platform { get; set; } = string.Empty;

    [StringLength(100)]
    public string? DeviceName { get; set; }
}

public class DeviceTokenResponseDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string? DeviceName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
