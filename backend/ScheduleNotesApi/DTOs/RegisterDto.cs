using System.ComponentModel.DataAnnotations;

namespace ScheduleNotesApi.Services;

public class RegisterRequestDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Username is required")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers and underscores")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
    public string Password { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Full name cannot exceed 255 characters")]
    public string? FullName { get; set; }

    [Required]
    [StringLength(50, ErrorMessage = "Timezone cannot exceed 50 characters")]
    public string Timezone { get; set; } = "UTC";
}

