using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for adding a new student and creating their Student login.
public class StudentCreateViewModel
{
    [Required(ErrorMessage = "Student name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(15)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Join Date")]
    public DateTime JoinDate { get; set; } = DateTime.Today;

    [Required]
    [Range(1, 1000000, ErrorMessage = "Monthly fee must be greater than 0.")]
    [Display(Name = "Monthly Fee")]
    public decimal MonthlyFee { get; set; }

    [Required(ErrorMessage = "Please select a free bed.")]
    [Display(Name = "Assign Bed")]
    public int BedId { get; set; }

    [Required(ErrorMessage = "Temporary password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Temporary Password")]
    public string TemporaryPassword { get; set; } = string.Empty;
}
