using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Stores extra profile details for each hostel owner (one row per owner).
public class OwnerProfile
{
    public int Id { get; set; }

    // Links this profile to the owner's login in AspNetUsers.
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(100)]
    [Display(Name = "Display Name")]
    public string DisplayName { get; set; } = string.Empty;

    // Owner's UPI ID shown to their students on the Payment page.
    [Required(ErrorMessage = "UPI ID is required.")]
    [StringLength(100)]
    [Display(Name = "UPI ID")]
    public string UpiId { get; set; } = string.Empty;
}
