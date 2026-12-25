using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

public class ComplaintCreateViewModel
{
    [Required(ErrorMessage = "Category is required.")]
    [StringLength(50)]
    public string Category { get; set; } = "Maintenance";

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000)]
    [Display(Name = "Description")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Photo Attachment (Optional)")]
    public IFormFile? Attachment { get; set; }

    public static readonly string[] CategoryOptions =
    {
        "Maintenance",
        "Cleanliness",
        "Water / Electricity",
        "Wi-Fi / Internet",
        "Food / Mess",
        "Security",
        "Other"
    };
}
