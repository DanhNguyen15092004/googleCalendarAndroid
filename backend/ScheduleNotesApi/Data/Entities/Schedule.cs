using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScheduleNotesApi.Data.Entities;

[Table("schedules")]
public class Schedule
{
    [Key]
    [Column("schedule_id")]
    public Guid ScheduleId { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Required]
    [Column("subject_id")]
    public Guid SubjectId { get; set; }

    [Required]
    [StringLength(20)]
    [Column("schedule_type")]
    public string ScheduleType { get; set; } = string.Empty; // 'regular', 'exam', 'makeup', 'event'

    [Required]
    [StringLength(255)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [StringLength(255)]
    [Column("location")]
    public string? Location { get; set; }

    [StringLength(50)]
    [Column("room_number")]
    public string? RoomNumber { get; set; }

    [Column("day_of_week")]
    public int? DayOfWeek { get; set; } // 0=Sunday, 1=Monday, ..., 6=Saturday

    [Column("start_time")]
    public DateTime StartTime { get; set; }

    [Column("end_time")]
    public DateTime EndTime { get; set; }

    [Column("start_date")]
    public DateTime StartDate { get; set; }

    [Column("end_date")]
    public DateTime EndDate { get; set; }

    [Column("recurrence_rule")]
    public string? RecurrenceRule { get; set; } // RRULE format

    [Column("is_recurring")]
    public bool IsRecurring { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("SubjectId")]
    public virtual Subject? Subject { get; set; }

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Note> Notes { get; set; } = new List<Note>();
}
