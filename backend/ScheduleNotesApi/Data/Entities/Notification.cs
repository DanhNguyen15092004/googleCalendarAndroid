using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScheduleNotesApi.Data.Entities;

[Table("notifications")]
public class Notification
{
    [Key]
    [Column("notification_id")]
    public Guid NotificationId { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("schedule_id")]
    public Guid? ScheduleId { get; set; }

    [Required]
    [StringLength(30)]
    [Column("notification_type")]
    public string NotificationType { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("message")]
    public string? Message { get; set; }

    [Required]
    [Column("trigger_time")]
    public DateTime TriggerTime { get; set; }

    [Column("is_sent")]
    public bool IsSent { get; set; } = false;

    [Column("sent_at")]
    public DateTime? SentAt { get; set; }

    [Column("is_read")]
    public bool IsRead { get; set; } = false;

    [Column("read_at")]
    public DateTime? ReadAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // New columns for notification feature
    [Column("retry_count")]
    public int RetryCount { get; set; } = 0;

    [Column("error_message")]
    public string? ErrorMessage { get; set; }

    [StringLength(255)]
    [Column("fcm_message_id")]
    public string? FcmMessageId { get; set; }

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("ScheduleId")]
    public virtual Schedule? Schedule { get; set; }
}
