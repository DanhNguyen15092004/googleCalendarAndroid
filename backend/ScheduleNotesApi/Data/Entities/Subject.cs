using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScheduleNotesApi.Data.Entities;

[Table("subjects")]
public class Subject
{
    [Key]
    [Column("subject_id")]
    public Guid SubjectId { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("semester_id")]
    public Guid? SemesterId { get; set; }

    [StringLength(50)]
    [Column("subject_code")]
    public string? SubjectCode { get; set; }

    [Required]
    [StringLength(255)]
    [Column("subject_name")]
    public string SubjectName { get; set; } = string.Empty;

    [Column("credits")]
    public int? Credits { get; set; }

    [StringLength(7)]
    [Column("color")]
    public string? Color { get; set; } // hex color code

    [Column("description")]
    public string? Description { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    public virtual ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
}
