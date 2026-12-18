using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for creating a room: room number, beds, price, bathroom type,
// one mandatory main photo, and optional extra photos.
public class RoomCreateViewModel
{
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Room number is required.")]
    [StringLength(20)]
    [Display(Name = "Room Number")]
    public string RoomNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Number of beds is required.")]
    [Range(1, 50, ErrorMessage = "Number of beds must be between 1 and 50.")]
    [Display(Name = "Number of Beds")]
    public int NumberOfBeds { get; set; } = 1;

    // Price of 1 bed in this room (0 or more).
    [Required(ErrorMessage = "Price per bed is required.")]
    [Range(0, 1000000, ErrorMessage = "Price per bed must be 0 or more.")]
    [Display(Name = "Price Per Bed")]
    public decimal PricePerBed { get; set; }

    // Checked = attached bathroom, unchecked = shared bathroom.
    [Display(Name = "Attached Bathroom")]
    public bool HasAttachedBathroom { get; set; }

    [Display(Name = "Air Conditioned (AC)")]
    public bool IsAirConditioned { get; set; }

    // First (main) room photo — mandatory when creating a room.
    [Required(ErrorMessage = "Please upload the main room photo.")]
    [Display(Name = "Main Room Photo (Required)")]
    public IFormFile? MainPhoto { get; set; }

    // Additional room photos — optional, owner can select multiple files.
    [Display(Name = "Extra Room Photos (Optional)")]
    public List<IFormFile>? ExtraPhotos { get; set; }
}
