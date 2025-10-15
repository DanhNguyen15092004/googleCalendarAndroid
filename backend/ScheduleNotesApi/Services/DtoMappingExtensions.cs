using ScheduleNotesApi.Data.Entities;
using ScheduleNotesApi.DTOs;

namespace ScheduleNotesApi.Services;

public static class DtoMappingExtensions
{
    public static SubjectResponseDto ToResponseDto(this Subject subject)
    {
        return new SubjectResponseDto
        {
            SubjectId = subject.SubjectId,
            UserId = subject.UserId,
            SubjectName = subject.SubjectName,
            SubjectCode = subject.SubjectCode,
            Credits = subject.Credits,
            Color = subject.Color,
            Description = subject.Description,
            CreatedAt = subject.CreatedAt,
            UpdatedAt = subject.UpdatedAt
        };
    }

    public static ScheduleResponseDto ToResponseDto(this Schedule schedule, Subject? subject = null)
    {
        return new ScheduleResponseDto
        {
            ScheduleId = schedule.ScheduleId,
            UserId = schedule.UserId,
            SubjectId = schedule.SubjectId,
            ScheduleType = schedule.ScheduleType,
            Title = schedule.Title,
            Location = schedule.Location,
            RoomNumber = schedule.RoomNumber,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            StartDate = schedule.StartDate,
            EndDate = schedule.EndDate,
            IsRecurring = schedule.IsRecurring,
            RecurrenceRule = schedule.RecurrenceRule,
            CreatedAt = schedule.CreatedAt,
            UpdatedAt = schedule.UpdatedAt,
            Subject = subject?.ToResponseDto()
        };
    }

    public static Subject ToEntity(this CreateSubjectDto dto, Guid userId)
    {
        return new Subject
        {
            UserId = userId,
            SubjectName = dto.SubjectName,
            SubjectCode = dto.SubjectCode,
            Credits = dto.Credits,
            Color = dto.Color,
            Description = dto.Description
        };
    }

    public static Schedule ToEntity(this CreateScheduleDto dto, Guid userId)
    {
        return new Schedule
        {
            UserId = userId,
            SubjectId = dto.SubjectId,
            ScheduleType = dto.ScheduleType,
            Title = dto.Title,
            Location = dto.Location,
            RoomNumber = dto.RoomNumber,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsRecurring = dto.IsRecurring,
            RecurrenceRule = dto.RecurrenceRule
        };
    }

    public static void UpdateFromDto(this Subject subject, UpdateSubjectDto dto)
    {
        subject.SubjectName = dto.SubjectName;
        subject.SubjectCode = dto.SubjectCode;
        subject.Credits = dto.Credits;
        subject.Color = dto.Color;
        subject.Description = dto.Description;
        subject.UpdatedAt = DateTime.UtcNow;
    }

    public static void UpdateFromDto(this Schedule schedule, UpdateScheduleDto dto)
    {
        schedule.ScheduleType = dto.ScheduleType;
        schedule.Title = dto.Title;
        schedule.Location = dto.Location;
        schedule.RoomNumber = dto.RoomNumber;
        schedule.StartTime = dto.StartTime;
        schedule.EndTime = dto.EndTime;
        schedule.StartDate = dto.StartDate;
        schedule.EndDate = dto.EndDate;
        schedule.IsRecurring = dto.IsRecurring;
        schedule.RecurrenceRule = dto.RecurrenceRule;
        schedule.UpdatedAt = DateTime.UtcNow;
    }

    public static NoteResponseDto ToResponseDto(this Note note)
    {
        return new NoteResponseDto
        {
            NoteId = note.NoteId,
            ScheduleId = note.ScheduleId,
            Content = note.Content,
            CreatedAt = note.CreatedAt,
            UpdatedAt = note.UpdatedAt,
            IsShared = note.IsShared,
            ShareLink = note.ShareLink,
            Collaborators = string.IsNullOrEmpty(note.Collaborators)
                ? new List<string>()
                : note.Collaborators.Split(',').ToList(),
            Attachments = note.Attachments.Select(a => new AttachmentDto
            {
                AttachmentId = a.AttachmentId,
                FileName = a.FileName,
                FilePath = a.FilePath,
                ContentType = a.ContentType,
                FileSize = a.FileSize,
                UploadedAt = a.UploadedAt
            }).ToList()
        };
    }
}