using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;

namespace ScheduleNotesApi.Services;

public class FcmService : IFcmService
{
    private readonly ILogger<FcmService> _logger;

    public FcmService(ILogger<FcmService> logger)
    {
        _logger = logger;
    }

    public async Task<FcmResult> SendNotificationAsync(
        string deviceToken,
        string title,
        string body,
        Dictionary<string, string>? data = null)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(deviceToken))
        {
            return new FcmResult
            {
                Success = false,
                ErrorMessage = "Device token is required"
            };
        }

        try
        {
            var message = new Message()
            {
                Token = deviceToken,
                Notification = new Notification()
                {
                    Title = title,
                    Body = body
                },
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification()
                    {
                        ChannelId = "schedule_reminders",
                        Sound = "default",
                        Priority = NotificationPriority.HIGH
                    }
                }
            };

            string messageId = await FirebaseMessaging.DefaultInstance.SendAsync(message);

            _logger.LogInformation("FCM sent successfully. MessageId: {MessageId}", messageId);

            return new FcmResult
            {
                Success = true,
                MessageId = messageId
            };
        }
        catch (FirebaseMessagingException ex)
        {
            _logger.LogError(ex, "FCM send failed for token: {Token}", deviceToken);

            bool isTokenInvalid = ex.MessagingErrorCode == MessagingErrorCode.Unregistered ||
                                  ex.MessagingErrorCode == MessagingErrorCode.InvalidArgument;

            return new FcmResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                IsTokenInvalid = isTokenInvalid
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error sending FCM");

            return new FcmResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<FcmBatchResult> SendBatchNotificationsAsync(
        List<string> deviceTokens,
        string title,
        string body,
        Dictionary<string, string>? data = null)
    {
        if (deviceTokens == null || !deviceTokens.Any())
        {
            return new FcmBatchResult
            {
                SuccessCount = 0,
                FailureCount = 0
            };
        }

        try
        {
            var multicastMessage = new MulticastMessage()
            {
                Tokens = deviceTokens,
                Notification = new Notification()
                {
                    Title = title,
                    Body = body
                },
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification()
                    {
                        ChannelId = "schedule_reminders",
                        Sound = "default",
                        Priority = NotificationPriority.HIGH
                    }
                }
            };

            var response = await FirebaseMessaging.DefaultInstance.SendMulticastAsync(multicastMessage);

            _logger.LogInformation("FCM batch sent. Success: {Success}, Failed: {Failed}",
                response.SuccessCount, response.FailureCount);

            return new FcmBatchResult
            {
                SuccessCount = response.SuccessCount,
                FailureCount = response.FailureCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending batch FCM");

            return new FcmBatchResult
            {
                SuccessCount = 0,
                FailureCount = deviceTokens.Count
            };
        }
    }
}
