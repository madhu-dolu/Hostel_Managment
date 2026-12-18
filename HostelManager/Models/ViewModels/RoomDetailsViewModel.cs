namespace HostelManager.Models.ViewModels;

// Displays full details for one room: all images, sharing text, price, bathroom type, and beds grid.
public class RoomDetailsViewModel
{
    public int Id { get; set; }
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;

    // Main (first) room photo file name.
    public string? ImageFileName { get; set; }

    // Extra room photo file names loaded from the RoomImages table.
    public List<string> ExtraImages { get; set; } = new();

    // Price of 1 bed and bathroom type for display on Room Details.
    public decimal PricePerBed { get; set; }
    public bool HasAttachedBathroom { get; set; }

    public int TotalBeds { get; set; }
    public int FilledBeds { get; set; }
    public int EmptyBeds { get; set; }

    // Calculated live from TotalBeds (updates automatically when beds are added or removed).
    public string SharingText
    {
        get
        {
            if (TotalBeds == 1)
            {
                return "Single Room";
            }

            return $"{TotalBeds} Sharing";
        }
    }

    public List<BedListItemViewModel> Beds { get; set; } = new();
}
