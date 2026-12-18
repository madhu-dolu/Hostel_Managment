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

    // Optional contact phone number (digits and '+' only).
    [StringLength(15)]
    [RegularExpression(@"^[0-9+]+$", ErrorMessage = "Phone number can contain only digits and '+'.")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    // Optional WhatsApp number (digits and '+' only).
    [StringLength(15)]
    [RegularExpression(@"^[0-9+]+$", ErrorMessage = "WhatsApp number can contain only digits and '+'.")]
    [Display(Name = "WhatsApp Number")]
    public string? WhatsAppNumber { get; set; }

    // When true, WhatsAppNumber is copied from PhoneNumber on save.
    [Display(Name = "Same as phone number")]
    public bool WhatsAppSameAsPhone { get; set; }

    // Bank or UPI account holder name shown alongside UPI ID.
    [StringLength(100)]
    [Display(Name = "Account Holder Name")]
    public string? AccountHolderName { get; set; }

    // Saved GUID file name of the owner's profile photo in wwwroot/uploads/owners.
    [StringLength(300)]
    public string? ProfilePhotoFileName { get; set; }

    // Saved GUID file name of the owner's UPI QR code in wwwroot/uploads/owners.
    [StringLength(300)]
    public string? UpiQrFileName { get; set; }
}
