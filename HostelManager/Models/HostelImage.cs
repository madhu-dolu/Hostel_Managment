using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Stores one uploaded photo for a Hostel (up to 6 per hostel, BR37).
public class HostelImage
{
    public int Id { get; set; }

    // Foreign key linking this photo to its Hostel.
    [Required]
    public int HostelId { get; set; }

    // Stores ONLY the file name (GUID + extension), never a folder path (Rule 12.5, BR37).
    [Required]
    [StringLength(300)]
    public string ImagePath { get; set; } = string.Empty;

    // Controls the order photos appear in the slider (lowest first).
    public int DisplayOrder { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // Navigation property back to the parent Hostel.
    public Hostel? Hostel { get; set; }
}
