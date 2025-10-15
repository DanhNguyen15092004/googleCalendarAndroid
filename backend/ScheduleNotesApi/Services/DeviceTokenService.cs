using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScheduleNotesApi.Data;
using ScheduleNotesApi.Data.Entities;

namespace ScheduleNotesApi.Services;

public class DeviceTokenService : IDeviceTokenService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DeviceTokenService> _logger;

    public DeviceTokenService(
        ApplicationDbContext context,
        ILogger<DeviceTokenService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<DeviceTokenResponseDto> RegisterTokenAsync(
        RegisterDeviceTokenDto dto,
        Guid userId)
    {
        // Check if token already exists
        var existingToken = await _context.DeviceTokens
            .FirstOrDefaultAsync(dt => dt.Token == dto.DeviceToken);

        if (existingToken != null)
        {
            // Update existing token
            existingToken.UserId = userId;
            existingToken.Platform = dto.Platform;
            existingToken.DeviceName = dto.DeviceName;
            existingToken.IsActive = true;
            existingToken.LastUsedAt = DateTime.UtcNow;
            existingToken.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Updated device token for user: {UserId}", userId);

            return MapToDto(existingToken);
        }

        // Create new token
        var deviceToken = new DeviceToken
        {
            UserId = userId,
            Token = dto.DeviceToken,
            Platform = dto.Platform,
            DeviceName = dto.DeviceName,
            IsActive = true
        };

        _context.DeviceTokens.Add(deviceToken);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Registered new device token for user: {UserId}", userId);

        return MapToDto(deviceToken);
    }

    public async Task<bool> DeactivateTokenAsync(Guid tokenId, Guid userId)
    {
        var token = await _context.DeviceTokens
            .FirstOrDefaultAsync(dt => dt.DeviceTokenId == tokenId && dt.UserId == userId);

        if (token == null)
            return false;

        token.IsActive = false;
        token.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Deactivated device token: {TokenId}", tokenId);

        return true;
    }

    private DeviceTokenResponseDto MapToDto(DeviceToken token)
    {
        return new DeviceTokenResponseDto
        {
            Id = token.DeviceTokenId,
            UserId = token.UserId,
            DeviceToken = token.Token,
            Platform = token.Platform,
            DeviceName = token.DeviceName,
            IsActive = token.IsActive,
            CreatedAt = token.CreatedAt
        };
    }
}
