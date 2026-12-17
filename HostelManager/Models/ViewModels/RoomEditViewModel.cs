using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for editing a room's number and optional photo.
public class RoomEditViewModel
{
    public int Id { get; set; }
    public int HostelId { get; set; }
    public string HostelName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Room number is required.")]
    [StringLength(20)]
    [Display(Name = "Room Number")]
    public string RoomNumber { get; set; } = string.Empty;

    public string? ExistingImageFileName { get; set; }

    [Display(Name = "Replace Room Photo (Optional)")]
    public IFormFile? Photo { get; set; }
}
