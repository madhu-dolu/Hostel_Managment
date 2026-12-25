using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models.ViewModels;

// Owner form to record offline room-key deposit collection or full/partial refund.
public class KeyDepositUpdateViewModel
{
    public int MembershipId { get; set; }
    public string ResidentName { get; set; } = string.Empty;
    public string HostelName { get; set; } = string.Empty;

    [Range(0, 1000000)]
    [Display(Name = "Key Deposit Amount")]
    public decimal Amount { get; set; }

    [Display(Name = "Collected offline")]
    public bool IsCollected { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Collected Date")]
    public DateTime? CollectedDate { get; set; }

    [Display(Name = "Refund Status")]
    public KeyDepositRefundStatus RefundStatus { get; set; } = KeyDepositRefundStatus.NotCollected;

    [Range(0, 1000000)]
    [Display(Name = "Refunded Amount")]
    public decimal RefundedAmount { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Refund Date")]
    public DateTime? RefundDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Remarks / Deduction Reason")]
    public string? Remarks { get; set; }
}
