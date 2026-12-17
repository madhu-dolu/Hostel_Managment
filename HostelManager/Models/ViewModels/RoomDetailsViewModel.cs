namespace HostelManager.Models.ViewModels;

// Displays full details for one room: photo, live bed counts, and beds table (BR31).
public class RoomDetailsViewModel
{
    public int Id { get; set; }
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }

    public int TotalBeds { get; set; }
    public int FilledBeds { get; set; }
    public int EmptyBeds { get; set; }

    public List<BedListItemViewModel> Beds { get; set; } = new();
}
