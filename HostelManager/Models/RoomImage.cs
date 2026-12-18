using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Stores each extra photo uploaded for a Room (the main photo stays in Room.ImageFileName).
public class RoomImage
{
    public int Id { get; set; }

    // Saved GUID file name inside wwwroot/uploads/rooms.
    [Required]
    [StringLength(300)]
    public string FileName { get; set; } = string.Empty;

    // Foreign key linking this extra image to its Room.
    [Required]
    public int RoomId { get; set; }

    // Navigation property back to the parent Room.
    public Room? Room { get; set; }
}
