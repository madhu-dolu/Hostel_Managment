using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Form fields and display info for the Resident Payment page (Section 9).
public class PaymentCreateViewModel
{
    public string HostelName { get; set; } = string.Empty;
    public string OwnerUpiId { get; set; } = string.Empty;
    public decimal MonthlyFee { get; set; }
    public DateTime NextDueDate { get; set; }
    public bool HasPendingPayment { get; set; }

    [Required]
    [Range(1, 12, ErrorMessage = "Please select between 1 and 12 months.")]
    [Display(Name = "Number of Months")]
    public int MonthsPaid { get; set; } = 1;

    [Required(ErrorMessage = "Please upload a payment screenshot.")]
    [Display(Name = "Payment Screenshot")]
    public IFormFile? Screenshot { get; set; }
}
