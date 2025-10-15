using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.DTOs;
using ScheduleNotesApi.Services;

namespace ScheduleNotesApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SchedulesController : BaseController
{
    private readonly ApplicationDbContext _context;

    public SchedulesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ScheduleResponseDto>>> GetSchedules(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? subjectId)
    {
        var userId = GetCurrentUserId();

        IQueryable<Schedule> query = _context.Schedules
            .Where(s => s.UserId == userId)
            .Include(s => s.Subject);

        if (subjectId.HasValue)
        {
            query = query.Where(s => s.SubjectId == subjectId.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(s => s.StartDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.EndDate <= endDate.Value);
        }

        var schedules = await query
            .OrderBy(s => s.StartDate)
            .ThenBy(s => s.StartTime)
            .Select(s => s.ToResponseDto(s.Subject))
            .ToListAsync();

        return Ok(schedules);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ScheduleResponseDto>> GetSchedule(Guid id)
    {
        var userId = GetCurrentUserId();

        var schedule = await _context.Schedules
            .Where(s => s.UserId == userId && s.ScheduleId == id)
            .Include(s => s.Subject)
            .Select(s => s.ToResponseDto(s.Subject))
            .FirstOrDefaultAsync();

        if (schedule == null)
        {
            return NotFound();
        }

        return Ok(schedule);
    }

    [HttpPost]
    public async Task<ActionResult<ScheduleResponseDto>> CreateSchedule(CreateScheduleDto createDto)
    {
        var userId = GetCurrentUserId();

        // Validate that subject belongs to user
        var subject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.SubjectId == createDto.SubjectId && s.UserId == userId);

        if (subject == null)
        {
            return BadRequest("Subject not found or does not belong to user");
        }

        // Validate RRULE format if recurring
        if (!ValidationService.IsValidRrule(createDto.RecurrenceRule))
        {
            return BadRequest("Invalid RRULE format. Must start with FREQ=");
        }

        var schedule = createDto.ToEntity(userId);

        _context.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        var response = schedule.ToResponseDto(subject);

        return CreatedAtAction(nameof(GetSchedule), new { id = schedule.ScheduleId }, response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSchedule(Guid id, UpdateScheduleDto updateDto)
    {
        var userId = GetCurrentUserId();

        var schedule = await _context.Schedules
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ScheduleId == id);

        if (schedule == null)
        {
            return NotFound();
        }

        // Validate RRULE format if recurring
        if (!ValidationService.IsValidRrule(updateDto.RecurrenceRule))
        {
            return BadRequest("Invalid RRULE format. Must start with FREQ=");
        }

        schedule.UpdateFromDto(updateDto);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSchedule(Guid id)
    {
        var userId = GetCurrentUserId();

        var schedule = await _context.Schedules
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ScheduleId == id);

        if (schedule == null)
        {
            return NotFound();
        }

        _context.Schedules.Remove(schedule);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}