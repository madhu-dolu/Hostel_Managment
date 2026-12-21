using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// WHY: Represents one rating and review comment posted by an active student for their own hostel.
public class Feedback
{
    public int Id { get; set; }

    // WHY: Links to the student who wrote the feedback; set on the server from the logged-in user.
    [Required]
    public int StudentId { get; set; }

    // WHY: Copied from Student.HostelId at posting time so the feedback stays tied to that hostel.
    [Required]
    public int HostelId { get; set; }

    [Required(ErrorMessage = "Rating is required.")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(500)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // WHY: Soft-delete flag so owners can hide feedback from public view without erasing history.
    public bool IsHiddenByOwner { get; set; } = false;

    public DateTime? HiddenAt { get; set; }

    // WHY: Navigation properties live only on Feedback so Student.cs and Hostel.cs stay untouched.
    public Student? Student { get; set; }
    public Hostel? Hostel { get; set; }
}
