namespace HostelManager.Models.ViewModels;

// Unified Resident Dashboard view model supporting active stays, no-membership empty states, and stay history.
public class ResidentDashboardViewModel
{
    public ResidentProfile? Profile { get; set; }
    public HostelMembership? ActiveMembership { get; set; }
    public Student? LegacyStudent { get; set; }
    public OwnerProfile? HostelOwner { get; set; }
    public List<HostelMembership> PastMemberships { get; set; } = new();
    public int PendingInvitationCount { get; set; }

    // Shared 30-day cycle due-date summary matching the Owner Memberships page.
    public DateTime? NextDueDate { get; set; }
    public string DueStatusText { get; set; } = string.Empty;
    public string DueBadgeClass { get; set; } = "status-badge--neutral";
}
