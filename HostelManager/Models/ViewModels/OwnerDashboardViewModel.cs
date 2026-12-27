using Microsoft.AspNetCore.Mvc.Rendering;

namespace HostelManager.Models.ViewModels;

// Holds all data shown on the Owner Dashboard (Phase 7).
public class OwnerDashboardViewModel
{
    public int PendingPaymentCount { get; set; }
    public int? SelectedHostelId { get; set; }
    public int? SelectedPanelHostelId { get; set; }
    public List<SelectListItem> HostelFilterOptions { get; set; } = new();
    public List<SelectListItem> PanelHostelFilterOptions { get; set; } = new();
    public List<HostelSummaryRow> Hostels { get; set; } = new();
    public List<HostelOverviewItem> HostelOverviews { get; set; } = new();
    public List<DueResidentRow> DueResidents { get; set; } = new();
}

// Per-hostel occupancy, AC/Non-AC breakdown, image, and rating summary for the Hostel Overview panel.
public class HostelOverviewItem
{
    public int HostelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string CoverImageUrl { get; set; } = "/images/hostel-default.jpg";
    public int RoomCount { get; set; }
    public int TotalBeds { get; set; }
    public int OccupiedBeds { get; set; }
    public int AvailableBeds { get; set; }
    public int OccupancyPercent { get; set; }
    public int AvailablePercent { get; set; }
    public int AcTotalBeds { get; set; }
    public int AcOccupiedBeds { get; set; }
    public int NonAcTotalBeds { get; set; }
    public int NonAcOccupiedBeds { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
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
