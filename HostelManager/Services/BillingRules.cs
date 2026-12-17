namespace HostelManager.Services;

// Single place for all due-date calculations (Section 10).
public static class BillingRules
{
    // Option A (default): calendar months, keeping date-only (BR14).
    public static DateTime AddPeriods(DateTime date, int periods)
    {
        return date.Date.AddMonths(periods);
    }
}
