using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScheduleNotesApi.Data.Entities;

[Table("user_preferences")]
public class UserPreferences
{
    [Key]
    [Column("preference_id")]
    public Guid PreferenceId { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("notification_enabled")]
    public bool NotificationEnabled { get; set; } = true;

    [Column("notification_time_before")]
    [Range(1, 120)]
    public int NotificationTimeBefore { get; set; } = 15; // minutes

    [StringLength(20)]
    [Column("theme")]
    public string Theme { get; set; } = "light";

    [StringLength(10)]
    [Column("language")]
    public string Language { get; set; } = "vi";

    [StringLength(20)]
    [Column("calendar_view")]
    public string CalendarView { get; set; } = "week";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}
