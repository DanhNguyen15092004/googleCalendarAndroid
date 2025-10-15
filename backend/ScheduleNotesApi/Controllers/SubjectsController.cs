using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Services;

namespace ScheduleNotesApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SubjectsController : BaseController
{
    private readonly ApplicationDbContext _context;

    public SubjectsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubjectResponseDto>>> GetSubjects()
    {
        var userId = GetCurrentUserId();

        var subjects = await _context.Subjects
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => s.ToResponseDto())
            .ToListAsync();

        return Ok(subjects);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SubjectResponseDto>> GetSubject(Guid id)
    {
        var userId = GetCurrentUserId();

        var subject = await _context.Subjects
            .Where(s => s.UserId == userId && s.SubjectId == id)
            .Select(s => s.ToResponseDto())
            .FirstOrDefaultAsync();

        if (subject == null)
        {
            return NotFound();
        }

        return Ok(subject);
    }

    [HttpPost]
    public async Task<ActionResult<SubjectResponseDto>> CreateSubject(CreateSubjectDto createDto)
    {
        var userId = GetCurrentUserId();

        var subject = createDto.ToEntity(userId);

        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        var response = subject.ToResponseDto();

        return CreatedAtAction(nameof(GetSubject), new { id = subject.SubjectId }, response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSubject(Guid id, UpdateSubjectDto updateDto)
    {
        var userId = GetCurrentUserId();

        var subject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.UserId == userId && s.SubjectId == id);

        if (subject == null)
        {
            return NotFound();
        }

        subject.UpdateFromDto(updateDto);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSubject(Guid id)
    {
        var userId = GetCurrentUserId();

        var subject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.UserId == userId && s.SubjectId == id);

        if (subject == null)
        {
            return NotFound();
        }

        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}