namespace HostelManager.Models.ViewModels;

// Displays one hostel row with live counts calculated using Count() (BR5).
public class HostelListViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string WardenName { get; set; } = string.Empty;
    public string? HostelType { get; set; }
    public string? CoverImageFileName { get; set; }

    public int RoomCount { get; set; }
    public int BedCount { get; set; }
    public int ActiveResidentCount { get; set; }
}
