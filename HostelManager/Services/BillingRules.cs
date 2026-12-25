namespace HostelManager.Services;

// Single place for all due-date calculations (exact 30-day billing cycle).
public static class BillingRules
{
    public const int CycleDays = 30;

    // Exact 30-day cycle: First Due Date = Joining Date + 30 Days; subsequent cycles = +30 days each.
    public static DateTime AddPeriods(DateTime date, int periods)
    {
        return date.Date.AddDays(CycleDays * periods);
    }

    // Shared due-date resolver so Owner Memberships and Resident Dashboard always match.
    public static DateTime GetEffectiveDueDate(DateTime joiningDate, DateTime? legacyNextDueDate)
    {
        if (legacyNextDueDate.HasValue)
        {
            return legacyNextDueDate.Value.Date;
        }

        return AddPeriods(joiningDate, 1);
    }

    // Shared status text and badge CSS class for a scheduled due date.
    public static (string StatusText, string BadgeClass, int DaysRemaining) GetDueStatus(
        DateTime dueDate,
        bool isActiveStay,
        DateTime? todayOverride = null)
    {
        if (!isActiveStay)
        {
            return ("Ended", "status-badge--neutral", 0);
        }

        DateTime today = (todayOverride ?? DateTime.Today).Date;
        int daysRemaining = (dueDate.Date - today).Days;

        if (daysRemaining < 0)
        {
            int overdueDays = -daysRemaining;
            return ($"Overdue by {overdueDays} day{(overdueDays == 1 ? "" : "s")}", "status-badge--danger", daysRemaining);
        }

        if (daysRemaining == 0)
        {
            return ("Due today", "status-badge--danger", 0);
        }

        if (daysRemaining == 1)
        {
            return ("Due tomorrow", "status-badge--danger", 1);
        }

        // > 1 day remaining: show only the actual due date (no green remaining-days badge).
        return (string.Empty, string.Empty, daysRemaining);
    }
}
