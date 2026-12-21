using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// WHY: Dedicated ViewModel for the owner's reply and status update form on a complaint.
public class ComplaintReplyViewModel
{
    public int ComplaintId { get; set; }

    [StringLength(1000, ErrorMessage = "Reply cannot exceed 1000 characters.")]
    [Display(Name = "Owner Reply")]
    public string? OwnerReply { get; set; }

    [Required]
    public ComplaintStatus Status { get; set; }
}
