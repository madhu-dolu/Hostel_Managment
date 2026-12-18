using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Holds all data for both /OwnerProfile (Index) and /OwnerProfile/Edit (Edit).
public class OwnerProfileViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    [Display(Name = "Full Name")]
    public string DisplayName { get; set; } = string.Empty;

    // Login email from AspNetUsers (read-only on the profile page).
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [StringLength(15)]
    [RegularExpression(@"^[0-9+]+$", ErrorMessage = "Phone number can contain only digits and '+'.")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [StringLength(15)]
    [RegularExpression(@"^[0-9+]+$", ErrorMessage = "WhatsApp number can contain only digits and '+'.")]
    [Display(Name = "WhatsApp Number")]
    public string? WhatsAppNumber { get; set; }

    [Display(Name = "Same as phone number")]
    public bool WhatsAppSameAsPhone { get; set; }

    [Required(ErrorMessage = "UPI ID is required.")]
    [StringLength(100)]
    [Display(Name = "UPI ID")]
    public string UpiId { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Account Holder Name")]
    public string? AccountHolderName { get; set; }

    // Saved file names currently stored in OwnerProfiles.
    public string? ExistingProfilePhotoFileName { get; set; }
    public string? ExistingUpiQrFileName { get; set; }

    // Optional uploaded files on the Edit page.
    [Display(Name = "Profile Photo")]
    public IFormFile? ProfilePhoto { get; set; }

    [Display(Name = "QR Code")]
    public IFormFile? UpiQrImage { get; set; }

    // Summary numbers for the Managed Properties card.
    public int ListedPropertiesCount { get; set; }
    public int TotalRoomsCount { get; set; }
    public int FilledBedsCount { get; set; }
    public int VacantBedsCount { get; set; }

    // One small item per hostel owned by this owner.
    public List<OwnerPropertyItem> Properties { get; set; } = new();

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

// Holds one hostel's counts for the Managed Properties card.
public class OwnerPropertyItem
{
    public int HostelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int RoomCount { get; set; }
    public int BedCount { get; set; }
    public int VacantCount { get; set; }
}
