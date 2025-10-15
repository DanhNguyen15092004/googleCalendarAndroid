using System.ComponentModel.DataAnnotations;

namespace ScheduleNotesApi.DTOs;

public class CreateSubjectDto
{
    [Required]
    [StringLength(255)]
    public string SubjectName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? SubjectCode { get; set; }

    public int? Credits { get; set; }

    [StringLength(7)] // hex color code
    public string? Color { get; set; }

    public string? Description { get; set; }
}

public class UpdateSubjectDto
{
    [Required]
    [StringLength(255)]
    public string SubjectName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? SubjectCode { get; set; }

    public int? Credits { get; set; }

    [StringLength(7)]
    public string? Color { get; set; }

    public string? Description { get; set; }
}

public class SubjectResponseDto
{
    public Guid SubjectId { get; set; }
    public Guid UserId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string? SubjectCode { get; set; }
    public int? Credits { get; set; }
    public string? Color { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}