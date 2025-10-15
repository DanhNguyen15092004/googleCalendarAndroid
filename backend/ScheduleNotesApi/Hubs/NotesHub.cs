using Microsoft.AspNetCore.SignalR;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ScheduleNotesApi.Hubs;

public class NotesHub : Hub
{
    private readonly ApplicationDbContext _context;

    public NotesHub(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task JoinNoteGroup(Guid noteId)
    {
        // Verify user has access to this note
        var userId = Context.User?.Identity?.Name;
        if (string.IsNullOrEmpty(userId))
        {
            throw new HubException("User not authenticated");
        }

        var note = await _context.Notes
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.NoteId == noteId);

        if (note == null)
        {
            throw new HubException("Note not found");
        }

        // Check if user owns the note or is a collaborator
        var hasAccess = note.Schedule.UserId.ToString() == userId ||
                       (note.IsShared && !string.IsNullOrEmpty(note.Collaborators) &&
                        note.Collaborators.Split(',').Contains(userId));

        if (!hasAccess)
        {
            throw new HubException("Access denied");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, noteId.ToString());
    }

    public async Task LeaveNoteGroup(Guid noteId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, noteId.ToString());
    }

    public async Task UpdateNoteContent(Guid noteId, string content)
    {
        var userId = Context.User?.Identity?.Name;
        if (string.IsNullOrEmpty(userId))
        {
            throw new HubException("User not authenticated");
        }

        var note = await _context.Notes
            .Include(n => n.Schedule)
            .FirstOrDefaultAsync(n => n.NoteId == noteId);

        if (note == null)
        {
            throw new HubException("Note not found");
        }

        // Check permissions
        var hasAccess = note.Schedule.UserId.ToString() == userId ||
                       (note.IsShared && !string.IsNullOrEmpty(note.Collaborators) &&
                        note.Collaborators.Split(',').Contains(userId));

        if (!hasAccess)
        {
            throw new HubException("Access denied");
        }

        // Update the note
        note.Content = content;
        note.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Broadcast the update to all clients in the group (except sender)
        await Clients.GroupExcept(noteId.ToString(), Context.ConnectionId)
            .SendAsync("NoteContentUpdated", noteId, content, note.UpdatedAt);
    }

    public async Task SendCursorPosition(Guid noteId, int position, string userName)
    {
        await Clients.GroupExcept(noteId.ToString(), Context.ConnectionId)
            .SendAsync("CursorPositionUpdated", noteId, position, userName);
    }
}