namespace ScheduleNotesApi.Services;

public static class ValidationService
{
    public static bool IsValidRrule(string? rrule)
    {
        if (string.IsNullOrEmpty(rrule))
        {
            return true; // Non-recurring schedules don't need RRULE
        }

        if (!rrule.StartsWith("FREQ=", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Could add more sophisticated RRULE validation here in the future
        // For now, we just check the basic format

        return true;
    }
}