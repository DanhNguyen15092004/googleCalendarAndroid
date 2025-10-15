using System.ComponentModel.DataAnnotations;

namespace ScheduleNotesApi.Services;

public class UpdateUserProfileDto
{
    [MaxLength(255)]
    public string? FullName { get; set; }

    public string? AvatarUrl { get; set; }

    [MaxLength(50)]
    public string? Timezone { get; set; }
}