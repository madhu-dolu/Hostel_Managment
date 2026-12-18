namespace HostelManager.Models.ViewModels;

// Displays one room card on the Rooms list page with its main photo, room number, and sharing text.
public class RoomListViewModel
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public decimal PricePerBed { get; set; }
    public int TotalBeds { get; set; }
    public int FilledBeds { get; set; }
    public int AvailableBeds { get; set; }

    // Calculated live from TotalBeds (never stored in the database).
    public string SharingText
    {
        get
        {
            if (TotalBeds == 0)
            {
                return "No beds";
            }

            if (TotalBeds == 1)
            {
                return "Single Room";
            }

            return $"{TotalBeds} Sharing";
        }
    }
}
