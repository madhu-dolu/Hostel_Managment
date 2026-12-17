using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for creating a room: asks ONLY for Room number, Number of beds, and optional photo (BR28).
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

    // Optional room photo (BR27, Section 12.8).
    [Display(Name = "Room Photo (Optional)")]
    public IFormFile? Photo { get; set; }
}
