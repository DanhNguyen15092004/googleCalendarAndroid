namespace ScheduleNotesApi.Services;

public interface IFcmService
{
    Task<FcmResult> SendNotificationAsync(
        string deviceToken,
        string title,
        string body,
        Dictionary<string, string>? data = null);

    Task<FcmBatchResult> SendBatchNotificationsAsync(
        List<string> deviceTokens,
        string title,
        string body,
        Dictionary<string, string>? data = null);
}

public class FcmResult
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsTokenInvalid { get; set; } // Token expired/unregistered
}

public class FcmBatchResult
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<FcmResult> Results { get; set; } = new();
}
