using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for editing a room's number, price per bed, bathroom type, and optional main photo.
public class RoomEditViewModel
{
    public int Id { get; set; }
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Room number is required.")]
    [StringLength(20)]
    [Display(Name = "Room Number")]
    public string RoomNumber { get; set; } = string.Empty;

    // Allows the owner to update the price of 1 bed.
    [Required(ErrorMessage = "Price per bed is required.")]
    [Range(0, 1000000, ErrorMessage = "Price per bed must be 0 or more.")]
    [Display(Name = "Price Per Bed")]
    public decimal PricePerBed { get; set; }

    // Allows the owner to switch between Attached Bathroom and Shared Bathroom.
    [Display(Name = "Attached Bathroom")]
    public bool HasAttachedBathroom { get; set; }

    [Display(Name = "Air Conditioned (AC)")]
    public bool IsAirConditioned { get; set; }

    public string? ExistingImageFileName { get; set; }

    [Display(Name = "Replace Main Room Photo (Optional)")]
    public IFormFile? Photo { get; set; }
}
