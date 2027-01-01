using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form model for requesting a 6-digit email login code (Resident accounts only).
public class ResidentEmailOtpRequestViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(256)]
    [Display(Name = "Resident email")]
    public string Email { get; set; } = string.Empty;
}
