// Services/UserService.cs
using Microsoft.EntityFrameworkCore;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;

namespace ScheduleNotesApi.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;

    public UserService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserResponseDto> GetUserProfileAsync(Guid userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            throw new KeyNotFoundException("User not found.");

        return MapToDto(user);
    }

    public async Task<UserResponseDto> UpdateProfileAsync(Guid userId, UpdateUserProfileDto dto)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            throw new KeyNotFoundException("User not found.");

        // Cập nhật các trường được phép (chỉ update nếu có giá trị)
        if (dto.FullName != null)
            user.FullName = dto.FullName.Trim();

        if (dto.AvatarUrl != null)
            user.AvatarUrl = dto.AvatarUrl.Trim();

        if (dto.Timezone != null)
            user.Timezone = dto.Timezone.Trim();

        user.UpdatedAt = DateTime.UtcNow;

        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        return MapToDto(user);
    }

    private static UserResponseDto MapToDto(User user)
    {
        return new UserResponseDto
        {
            UserId = user.UserId,
            Email = user.Email,
            Username = user.Username,
            FullName = user.FullName,
            AvatarUrl = user.AvatarUrl,
            Timezone = user.Timezone,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            IsActive = user.IsActive,
            IsVerified = user.IsVerified
        };
    }
}