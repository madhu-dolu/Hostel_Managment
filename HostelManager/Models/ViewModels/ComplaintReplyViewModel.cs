using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

public class ComplaintReplyViewModel
{
    public int ComplaintId { get; set; }

    [StringLength(1000)]
    [Display(Name = "Owner Reply")]
    public string? OwnerReply { get; set; }

    [Required]
    public ComplaintStatus Status { get; set; }
}
