using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for an owner to view or edit their own DisplayName and UpiId.
public class OwnerProfileViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(100)]
    [Display(Name = "Display Name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "UPI ID is required.")]
    [StringLength(100)]
    [Display(Name = "UPI ID (e.g. yourname@okaxis)")]
    public string UpiId { get; set; } = string.Empty;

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
