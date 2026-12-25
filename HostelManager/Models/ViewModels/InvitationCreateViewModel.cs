using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Owner form to create a secure hostel joining invitation (for an existing or new resident).
public class InvitationCreateViewModel
{
    [Required(ErrorMessage = "Please select a hostel.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a hostel.")]
    [Display(Name = "Hostel")]
    public int HostelId { get; set; }

    [Required(ErrorMessage = "Please select a room.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a room.")]
    [Display(Name = "Room")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Please select an available bed.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select an available bed.")]
    [Display(Name = "Bed")]
    public int BedId { get; set; }

    [StringLength(20)]
    [Display(Name = "Existing Resident Account Code (Optional)")]
    public string? ExistingAccountCode { get; set; }

    [Required(ErrorMessage = "Resident full name is required.")]
    [StringLength(100)]
    [Display(Name = "Resident Full Name")]
    public string IntendedName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    [Display(Name = "Email Address (Optional)")]
    public string? IntendedEmail { get; set; }

    [Required(ErrorMessage = "Mobile number is required.")]
    [Phone(ErrorMessage = "Please enter a valid mobile number.")]
    [RegularExpression(@"^\+?[0-9\s\-]{7,20}$", ErrorMessage = "Please enter a valid mobile number (7 to 20 digits).")]
    [StringLength(20)]
    [Display(Name = "Mobile Number")]
    public string IntendedPhone { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Proposed Joining Date")]
    public DateTime ProposedJoiningDate { get; set; } = DateTime.Today;

    [Required]
    [Range(0, 1000000, ErrorMessage = "Monthly rent must be 0 or greater.")]
    [Display(Name = "Monthly Rent")]
    public decimal MonthlyFee { get; set; }

    [Range(0, 1000000, ErrorMessage = "Key deposit must be 0 or greater.")]
    [Display(Name = "Optional Room-Key Deposit")]
    public decimal? OptionalKeyDepositAmount { get; set; }

    [Display(Name = "Key deposit already collected offline")]
    public bool KeyDepositCollected { get; set; }

    [StringLength(500)]
    [Display(Name = "Deposit / Onboarding Notes (Optional)")]
    public string? KeyDepositNotes { get; set; }

    [Range(1, 30)]
    [Display(Name = "Invitation Valid For (Days)")]
    public int ExpiryDays { get; set; } = 7;
}
