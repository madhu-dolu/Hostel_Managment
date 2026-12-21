using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents a hostel owned by one registered Owner.
public class Hostel
{
    public int Id { get; set; }

    // The Identity UserId of the owner who owns this hostel (BR19).
    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hostel name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Warden name is required.")]
    [StringLength(100)]
    [Display(Name = "Warden Name")]
    public string WardenName { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Hostel Type")]
    public string? HostelType { get; set; }

    // Optional details shown on Home/Details (Step 5).
    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Amenities (comma separated)")]
    public string? Amenities { get; set; }

    [StringLength(500)]
    [Display(Name = "House Rules")]
    public string? HouseRules { get; set; }

    // Navigation property: one hostel has many rooms, students, and photos.
    public List<Room> Rooms { get; set; } = new();
    public List<Student> Students { get; set; } = new();
    public List<HostelImage> Images { get; set; } = new();
}
