using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

    // Saved file name of the main (first) room photo in wwwroot/uploads/rooms.
    [StringLength(300)]
    public string? ImageFileName { get; set; }

    // Price of 1 bed in this room (must be 0 or more).
    [Required(ErrorMessage = "Price per bed is required.")]
    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 1000000, ErrorMessage = "Price per bed must be 0 or more.")]
    [Display(Name = "Price Per Bed")]
    public decimal PricePerBed { get; set; }

    // True = attached bathroom, false = shared bathroom.
    [Display(Name = "Attached Bathroom")]
    public bool HasAttachedBathroom { get; set; }

    // True = AC room, false = Non-AC room (Step 6).
    [Display(Name = "Air Conditioned (AC)")]
    public bool IsAirConditioned { get; set; }

    // Navigation properties for EF Core Include().
    public Hostel? Hostel { get; set; }
    public List<Bed> Beds { get; set; } = new();

    // Extra photos for this room (one Room has many RoomImages).
    public List<RoomImage> RoomImages { get; set; } = new();
}
