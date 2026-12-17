namespace HostelManager.Models.ViewModels;

// Displays one room row with live bed counts calculated using Count() (BR29).
public class RoomListViewModel
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public int TotalBeds { get; set; }
    public int FilledBeds { get; set; }
    public int AvailableBeds { get; set; }
}
