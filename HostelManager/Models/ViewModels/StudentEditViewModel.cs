using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields for editing a student's details, NextDueDate, or assigned bed.
public class StudentEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Student name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(15)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [Range(1, 1000000, ErrorMessage = "Monthly fee must be greater than 0.")]
    [Display(Name = "Monthly Fee")]
    public decimal MonthlyFee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Next Due Date")]
    public DateTime NextDueDate { get; set; }

    public bool IsActive { get; set; }

    [Display(Name = "Assigned Bed")]
    public int? BedId { get; set; }
}
