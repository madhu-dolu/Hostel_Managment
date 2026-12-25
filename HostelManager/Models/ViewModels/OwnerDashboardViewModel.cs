using Microsoft.AspNetCore.Mvc.Rendering;

namespace HostelManager.Models.ViewModels;

// Holds all data shown on the Owner Dashboard (Phase 7).
public class OwnerDashboardViewModel
{
    public int PendingPaymentCount { get; set; }
    public int? SelectedHostelId { get; set; }
    public List<SelectListItem> HostelFilterOptions { get; set; } = new();
    public List<HostelSummaryRow> Hostels { get; set; } = new();
    public List<DueResidentRow> DueResidents { get; set; } = new();
}

// Per-hostel summary counts calculated with Count() (BR5, BR18).
public class HostelSummaryRow
{
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;
    public int RoomCount { get; set; }
    public int BedCount { get; set; }
    public int ResidentsStaying { get; set; }
    public int FreeBeds { get; set; }
}

// One row in the Due / Overdue residents table on the Owner Dashboard.
public class DueResidentRow
{
    public int MembershipId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string HostelName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string BedNumber { get; set; } = string.Empty;
    public DateTime NextDueDate { get; set; }
    public int DaysOverdue { get; set; }
    public decimal Amount { get; set; }
}
