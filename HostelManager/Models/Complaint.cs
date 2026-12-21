using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// WHY: Represents one complaint posted by an active student to the owner of their own hostel.
public class Complaint
{
    public int Id { get; set; }

    // WHY: Links to the student who posted the complaint; set on the server from the logged-in user.
    [Required]
    public int StudentId { get; set; }

    // WHY: Copied from Student.HostelId at posting time so the complaint always stays linked to that hostel.
    [Required]
    public int HostelId { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Message is required.")]
    [StringLength(1000)]
    public string Message { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(1000)]
    public string? OwnerReply { get; set; }

    public DateTime? RepliedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // WHY: Optional GUID filename saved in PrivateUploads/complaints (never a path, Rule 12.5).
    [StringLength(300)]
    public string? AttachmentFileName { get; set; }

    // WHY: Stores "image" or "video" so views know whether to render <img> or <video>.
    [StringLength(20)]
    public string? AttachmentType { get; set; }

    // WHY: Navigation properties live only on Complaint so Student.cs and Hostel.cs stay untouched.
    public Student? Student { get; set; }
    public Hostel? Hostel { get; set; }
}
