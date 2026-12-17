using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for an owner to reset a student's login password.
public class StudentResetPasswordViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Temporary Password")]
    public string NewPassword { get; set; } = string.Empty;
}
