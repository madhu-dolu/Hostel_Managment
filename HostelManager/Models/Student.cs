using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelManager.Models;

// Represents a student staying in (or who previously stayed in) a Hostel.
public class Student
{
    public int Id { get; set; }

    // Stays set even after the student leaves, so the owner is always known (BR4).
    [Required]
    public int HostelId { get; set; }

    [Required(ErrorMessage = "Student name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(15)]
    public string Phone { get; set; } = string.Empty;

    // Must be unique across the whole system because Identity uses it for login (BR24).
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Join Date")]
    public DateTime JoinDate { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    [Range(1, 1000000, ErrorMessage = "Monthly fee must be greater than 0.")]
    [Display(Name = "Monthly Fee")]
    public decimal MonthlyFee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Next Due Date")]
    public DateTime NextDueDate { get; set; }

    // True while the student is currently living in the hostel (BR4).
    public bool IsActive { get; set; } = true;

    // Nullable: becomes null when the student leaves so the bed is free again (BR4).
    public int? BedId { get; set; }

    // Links to the student's Identity login in AspNetUsers.
    public string? UserId { get; set; }

    // Navigation properties.
    public Hostel? Hostel { get; set; }
    public Bed? Bed { get; set; }
    public List<Payment> Payments { get; set; } = new();
}
