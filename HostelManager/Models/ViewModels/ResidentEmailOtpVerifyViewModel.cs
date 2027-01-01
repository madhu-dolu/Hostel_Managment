using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form model for verifying a 6-digit email login code (Resident accounts only).
public class ResidentEmailOtpVerifyViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(256)]
    [Display(Name = "Resident email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the 6-digit code.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code must be exactly 6 digits.")]
    [Display(Name = "6-digit code")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}
