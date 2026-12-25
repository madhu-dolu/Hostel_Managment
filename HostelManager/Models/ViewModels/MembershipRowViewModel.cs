namespace HostelManager.Models.ViewModels;

// Unified row model for Owner Memberships table & dynamic AJAX filtering.
public class MembershipRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string AccountCode { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string HostelName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string BedNumber { get; set; } = string.Empty;
    public string JoiningDateText { get; set; } = string.Empty;
    public string NextDueDateText { get; set; } = "-";
    public string DueStatusText { get; set; } = "-";
    public string DueBadgeClass { get; set; } = "status-badge--neutral";
    public string StatusText { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = "status-badge--neutral";
    public string DetailsUrl { get; set; } = string.Empty;
}
