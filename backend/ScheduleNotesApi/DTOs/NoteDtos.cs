namespace ScheduleNotesApi.DTOs;

public class CreateNoteDto
{
    public Guid ScheduleId { get; set; }
    public string Content { get; set; } = string.Empty;
}

public class UpdateNoteDto
{
    public string Content { get; set; } = string.Empty;
}

public class NoteResponseDto
{
    public Guid NoteId { get; set; }
    public Guid ScheduleId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsShared { get; set; }
    public string? ShareLink { get; set; }
    public List<string>? Collaborators { get; set; }
    public List<AttachmentDto>? Attachments { get; set; }
}

public class ShareNoteDto
{
    public bool IsShared { get; set; }
}

public class AddCollaboratorDto
{
    public string UserId { get; set; } = string.Empty;
}

public class RemoveCollaboratorDto
{
    public string UserId { get; set; } = string.Empty;
}

public class AttachmentDto
{
    public Guid AttachmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }
}