using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents a rating and review submitted by an active resident for their hostel.
public class Feedback
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public int HostelId { get; set; }

    public int? HostelMembershipId { get; set; }

    [Required]
    [Range(1, 5)]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(500)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsHiddenByOwner { get; set; } = false;
    public DateTime? HiddenAt { get; set; }

    public Hostel? Hostel { get; set; }
    public HostelMembership? HostelMembership { get; set; }
}
