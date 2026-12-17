using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents a hostel owned by one registered Owner.
public class Hostel
{
    public int Id { get; set; }

    // The Identity UserId of the owner who owns this hostel (BR19).
    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hostel name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Warden name is required.")]
    [StringLength(100)]
    [Display(Name = "Warden Name")]
    public string WardenName { get; set; } = string.Empty;

    // Navigation property: one hostel has many rooms and many students.
    public List<Room> Rooms { get; set; } = new();
    public List<Student> Students { get; set; } = new();
}
