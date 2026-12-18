using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for creating or editing a Hostel (OwnerId is never in the form).
public class HostelViewModel
{
    public int Id { get; set; }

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

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Amenities (comma separated)")]
    public string? Amenities { get; set; }

    [StringLength(500)]
    [Display(Name = "House Rules")]
    public string? HouseRules { get; set; }
}
