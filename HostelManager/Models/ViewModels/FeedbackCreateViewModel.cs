using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// WHY: Dedicated ViewModel for creating feedback so StudentId, HostelId, and IsHiddenByOwner cannot be over-posted.
public class FeedbackCreateViewModel
{
    [Required(ErrorMessage = "Please select a star rating from 1 to 5.")]
    [Range(1, 5, ErrorMessage = "Please select a star rating from 1 to 5.")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(500, ErrorMessage = "Comment cannot exceed 500 characters.")]
    public string Comment { get; set; } = string.Empty;
}
