using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace ScheduleNotesApi.Data.Entities;

public class Note
{
    [Key]
    public Guid NoteId { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ScheduleId { get; set; }

    [ForeignKey("ScheduleId")]
    public Schedule Schedule { get; set; } = null!;

    [Required]
    [MaxLength(5000)] // Adjust as needed
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Sharing fields
    public bool IsShared { get; set; } = false;

    [MaxLength(100)]
    public string? ShareLink { get; set; }

    // Collaborators - stored as comma-separated user IDs for simplicity
    [MaxLength(1000)]
    public string? Collaborators { get; set; } // e.g., "user1,user2,user3"

    // Attachments
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}