namespace ScheduleNotesApi.Services;

public interface IDeviceTokenService
{
    Task<DeviceTokenResponseDto> RegisterTokenAsync(RegisterDeviceTokenDto dto, Guid userId);
    Task<bool> DeactivateTokenAsync(Guid tokenId, Guid userId);
}
