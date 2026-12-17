using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents one bed inside a Room.
public class Bed
{
    public int Id { get; set; }

    // Bed number inside the room (1, 2, 3...).
    [Required]
    [Range(1, 100, ErrorMessage = "Bed number must be 1 or more.")]
    [Display(Name = "Bed Number")]
    public int BedNumber { get; set; }

    // Foreign key linking this bed to its Room.
    [Required]
    public int RoomId { get; set; }

    // Navigation property back to the Room and optional active Student.
    public Room? Room { get; set; }
    public Student? Student { get; set; }
}
