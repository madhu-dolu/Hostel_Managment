using System.Globalization;

namespace HostelManager.Services;

// Formatting helper so money and dates look consistent across every view.
public static class UiFormat
{
    // Formats currency in Indian Rupees (e.g. ₹3,000.00).
    public static string Money(decimal amount)
    {
        return amount.ToString("C", new CultureInfo("en-IN"));
    }

    // Formats dates consistently (e.g. 10 Feb 2027).
    public static string Date(DateTime date)
    {
        return date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
    }
}
