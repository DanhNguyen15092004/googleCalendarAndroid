using System.ComponentModel.DataAnnotations;

namespace ScheduleNotesApi.DTOs;

public class CreateScheduleDto
{
    [Required]
    public Guid SubjectId { get; set; }

    [Required]
    [StringLength(20)]
    public string ScheduleType { get; set; } = "regular"; // 'regular', 'exam', 'makeup', 'event'

    [Required]
    [StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Location { get; set; }

    [StringLength(50)]
    public string? RoomNumber { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public bool IsRecurring { get; set; } = false;

    public string? RecurrenceRule { get; set; } // iCalendar RRULE format
}

public class UpdateScheduleDto
{
    [Required]
    [StringLength(20)]
    public string ScheduleType { get; set; } = "regular";

    [Required]
    [StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Location { get; set; }

    [StringLength(50)]
    public string? RoomNumber { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public bool IsRecurring { get; set; } = false;

    public string? RecurrenceRule { get; set; }
}

public class ScheduleResponseDto
{
    public Guid ScheduleId { get; set; }
    public Guid UserId { get; set; }
    public Guid SubjectId { get; set; }
    public string ScheduleType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? RoomNumber { get; set; }
    public int? DayOfWeek { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsRecurring { get; set; }
    public string? RecurrenceRule { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public SubjectResponseDto? Subject { get; set; }
}