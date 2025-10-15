using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScheduleNotesApi.Data.Entities;

[Table("device_tokens")]
public class DeviceToken
{
    [Key]
    [Column("device_token_id")]
    public Guid DeviceTokenId { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(500)]
    [Column("device_token")]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    [Column("platform")]
    [RegularExpression("^(android|ios)$", ErrorMessage = "Platform must be 'android' or 'ios'")]
    public string Platform { get; set; } = string.Empty;

    [StringLength(100)]
    [Column("device_name")]
    public string? DeviceName { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Column("last_used_at")]
    public DateTime LastUsedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}
