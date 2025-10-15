using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Services;
using System.IO;
using Microsoft.AspNetCore.Hosting;

namespace ScheduleNotesApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotesController : BaseController
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<ScheduleNotesApi.Hubs.NotesHub> _hubContext;
    private readonly IWebHostEnvironment _environment;

    public NotesController(ApplicationDbContext context, IHubContext<ScheduleNotesApi.Hubs.NotesHub> hubContext, IWebHostEnvironment environment)
    {
        _context = context;
        _hubContext = hubContext;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<NoteResponseDto>>> GetNotes([FromQuery] Guid scheduleId)
    {
        var userId = GetCurrentUserId();

        // Ensure the schedule belongs to the user
        var scheduleExists = await _context.Schedules
            .AnyAsync(s => s.ScheduleId == scheduleId && s.UserId == userId);

        if (!scheduleExists)
        {
            return NotFound("Schedule not found or does not belong to user");
        }

        var notes = await _context.Notes
            .Where(n => n.ScheduleId == scheduleId)
            .Include(n => n.Attachments)
            .OrderBy(n => n.CreatedAt)
            .Select(n => n.ToResponseDto())
            .ToListAsync();

        return Ok(notes);
    }

    [HttpGet("shared")]
    public async Task<ActionResult<IEnumerable<NoteResponseDto>>> GetSharedNotes()
    {
        var userId = GetCurrentUserId();

        var notes = await _context.Notes
            .Where(n => n.IsShared && n.Collaborators != null && n.Collaborators.Contains(userId.ToString()))
            .Include(n => n.Schedule)
            .Include(n => n.Attachments)
            .OrderByDescending(n => n.UpdatedAt)
            .Select(n => n.ToResponseDto())
            .ToListAsync();

        return Ok(notes);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<NoteResponseDto>> GetNote(Guid id)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .Include(n => n.Attachments)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId || (n.IsShared && n.Collaborators != null && n.Collaborators.Contains(userId.ToString())));

        if (note == null)
        {
            return NotFound();
        }

        return Ok(note);
    }

    [HttpPost]
    public async Task<ActionResult<NoteResponseDto>> CreateNote(CreateNoteDto createDto)
    {
        var userId = GetCurrentUserId();

        // Ensure the schedule belongs to the user
        var schedule = await _context.Schedules
            .FirstOrDefaultAsync(s => s.ScheduleId == createDto.ScheduleId && s.UserId == userId);

        if (schedule == null)
        {
            return BadRequest("Schedule not found or does not belong to user");
        }

        var note = new Note
        {
            ScheduleId = createDto.ScheduleId,
            Content = createDto.Content
        };

        _context.Notes.Add(note);
        await _context.SaveChangesAsync();

        var response = note.ToResponseDto();

        return CreatedAtAction(nameof(GetNote), new { id = note.NoteId }, response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateNote(Guid id, UpdateNoteDto updateDto)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId || (n.IsShared && n.Collaborators != null && n.Collaborators.Contains(userId.ToString())));

        if (note == null)
        {
            return NotFound();
        }

        note.Content = updateDto.Content;
        note.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Broadcast the update to all connected clients for this note
        await _hubContext.Clients.Group(note.NoteId.ToString())
            .SendAsync("NoteContentUpdated", note.NoteId, note.Content, note.UpdatedAt);

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteNote(Guid id)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId);

        if (note == null)
        {
            return NotFound();
        }

        _context.Notes.Remove(note);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/share")]
    public async Task<IActionResult> ShareNote(Guid id, ShareNoteDto shareDto)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId);

        if (note == null)
        {
            return NotFound();
        }

        note.IsShared = shareDto.IsShared;
        if (shareDto.IsShared && string.IsNullOrEmpty(note.ShareLink))
        {
            // Generate unique share link
            note.ShareLink = GenerateShareLink();
        }
        else if (!shareDto.IsShared)
        {
            note.ShareLink = null;
            note.Collaborators = null; // Clear collaborators when unsharing
        }

        note.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/collaborators")]
    public async Task<IActionResult> AddCollaborator(Guid id, AddCollaboratorDto collaboratorDto)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId);

        if (note == null)
        {
            return NotFound();
        }

        if (!note.IsShared)
        {
            return BadRequest("Note must be shared before adding collaborators");
        }

        // Verify collaborator exists
        var collaboratorExists = await _context.Users
            .AnyAsync(u => u.UserId.ToString() == collaboratorDto.UserId);

        if (!collaboratorExists)
        {
            return BadRequest("Collaborator not found");
        }

        var collaborators = string.IsNullOrEmpty(note.Collaborators)
            ? new List<string>()
            : note.Collaborators.Split(',').ToList();

        if (!collaborators.Contains(collaboratorDto.UserId))
        {
            collaborators.Add(collaboratorDto.UserId);
            note.Collaborators = string.Join(",", collaborators);
            note.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return NoContent();
    }

    [HttpDelete("{id}/collaborators/{collaboratorId}")]
    public async Task<IActionResult> RemoveCollaborator(Guid id, string collaboratorId)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId);

        if (note == null)
        {
            return NotFound();
        }

        var collaborators = string.IsNullOrEmpty(note.Collaborators)
            ? new List<string>()
            : note.Collaborators.Split(',').ToList();

        if (collaborators.Remove(collaboratorId))
        {
            note.Collaborators = collaborators.Any() ? string.Join(",", collaborators) : null;
            note.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("shared/{shareLink}")]
    public async Task<ActionResult<NoteResponseDto>> GetSharedNote(string shareLink)
    {
        var note = await _context.Notes
            .Where(n => n.ShareLink == shareLink && n.IsShared)
            .Include(n => n.Schedule)
            .Include(n => n.Attachments)
            .Select(n => n.ToResponseDto())
            .FirstOrDefaultAsync();

        if (note == null)
        {
            return NotFound();
        }

        return Ok(note);
    }

    [HttpPost("{id}/upload")]
    public async Task<IActionResult> UploadAttachment(Guid id, IFormFile file)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == id)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId || (n.IsShared && n.Collaborators != null && n.Collaborators.Contains(userId.ToString())));

        if (note == null)
        {
            return NotFound();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        // Validate file type (allow images and common files)
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx", ".txt" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest("File type not allowed");
        }

        // Create uploads directory if it doesn't exist
        var uploadsFolder = Path.Combine(_environment.WebRootPath ?? "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        // Generate unique filename
        var uniqueFileName = Guid.NewGuid().ToString() + extension;
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var attachment = new Attachment
        {
            NoteId = id,
            FileName = file.FileName,
            FilePath = $"/uploads/{uniqueFileName}",
            ContentType = file.ContentType,
            FileSize = file.Length
        };

        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        return Ok(new AttachmentDto
        {
            AttachmentId = attachment.AttachmentId,
            FileName = attachment.FileName,
            FilePath = attachment.FilePath,
            ContentType = attachment.ContentType,
            FileSize = attachment.FileSize,
            UploadedAt = attachment.UploadedAt
        });
    }

    [HttpDelete("{noteId}/attachments/{attachmentId}")]
    public async Task<IActionResult> DeleteAttachment(Guid noteId, Guid attachmentId)
    {
        var userId = GetCurrentUserId();

        var note = await _context.Notes
            .Where(n => n.NoteId == noteId)
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.Schedule.UserId == userId || (n.IsShared && n.Collaborators != null && n.Collaborators.Contains(userId.ToString())));

        if (note == null)
        {
            return NotFound("Note not found");
        }

        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.AttachmentId == attachmentId && a.NoteId == noteId);

        if (attachment == null)
        {
            return NotFound("Attachment not found");
        }

        // Delete the file from disk
        var filePath = Path.Combine(_environment.WebRootPath ?? "wwwroot", attachment.FilePath.TrimStart('/'));
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }

        _context.Attachments.Remove(attachment);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private string GenerateShareLink()
    {
        // Generate a unique 8-character share link
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var link = new string(Enumerable.Repeat(chars, 8)
            .Select(s => s[random.Next(s.Length)]).ToArray());

        // Ensure uniqueness
        while (_context.Notes.Any(n => n.ShareLink == link))
        {
            link = new string(Enumerable.Repeat(chars, 8)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        return link;
    }
}