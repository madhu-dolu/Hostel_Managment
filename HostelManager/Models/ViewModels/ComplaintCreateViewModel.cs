using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// WHY: Dedicated ViewModel for creating a complaint so StudentId, HostelId, and Status cannot be over-posted.
public class ComplaintCreateViewModel
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Message is required.")]
    [StringLength(1000, ErrorMessage = "Message cannot exceed 1000 characters.")]
    public string Message { get; set; } = string.Empty;

    // WHY: Optional photo or short video evidence attached by the student.
    [Display(Name = "Photo or Video (Optional)")]
    public IFormFile? Attachment { get; set; }
}
