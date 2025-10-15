using ScheduleNotesApi.Data.Entities;


namespace ScheduleNotesApi.Services;

public interface IUserService
{
    Task<UserResponseDto> GetUserProfileAsync(Guid userId);
    Task<UserResponseDto> UpdateProfileAsync(Guid userId, UpdateUserProfileDto dto);
}