using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Holds the form fields when a new hostel owner registers.
public class RegisterViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(100)]
    [Display(Name = "Your Name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "UPI ID is required.")]
    [StringLength(100)]
    [Display(Name = "UPI ID (e.g. yourname@okaxis)")]
    public string UpiId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // Custom validation to make sure UpiId looks like name@bank (contains exactly one '@').
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(UpiId))
        {
            int atCount = UpiId.Count(c => c == '@');
            if (atCount != 1 || UpiId.StartsWith('@') || UpiId.EndsWith('@'))
            {
                yield return new ValidationResult(
                    "UPI ID must contain exactly one '@' (for example: name@bank).",
                    new[] { nameof(UpiId) });
            }
        }
    }
}
