using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Represents a complaint submitted by an active resident to their hostel owner.
public class Complaint
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public int HostelId { get; set; }

    public int? HostelMembershipId { get; set; }

    [Required]
    [StringLength(50)]
    public string Category { get; set; } = "General";

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000)]
    public string Message { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(1000)]
    public string? OwnerReply { get; set; }

    public DateTime? RepliedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    [StringLength(300)]
    public string? AttachmentFileName { get; set; }

    [StringLength(20)]
    public string? AttachmentType { get; set; }

    public Hostel? Hostel { get; set; }
    public HostelMembership? HostelMembership { get; set; }
}
