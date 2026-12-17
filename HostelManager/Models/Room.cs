using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents one room inside a Hostel.
public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Room number is required.")]
    [StringLength(20)]
    [Display(Name = "Room Number")]
    public string RoomNumber { get; set; } = string.Empty;

    // Foreign key linking this room to its Hostel.
    [Required]
    public int HostelId { get; set; }

    // Optional saved file name of the room photo in wwwroot/uploads/rooms (BR27, 12.9).
    [StringLength(300)]
    public string? ImageFileName { get; set; }

    // Navigation properties for EF Core Include().
    public Hostel? Hostel { get; set; }
    public List<Bed> Beds { get; set; } = new();
}
