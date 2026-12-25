using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelManager.Models;

// Administrative record of an optional offline physical room-key deposit for a HostelMembership.
public class KeyDepositRecord
{
    public int Id { get; set; }

    [Required]
    public int HostelMembershipId { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 1000000)]
    public decimal Amount { get; set; }

    public bool IsCollected { get; set; }

    [DataType(DataType.Date)]
    public DateTime? CollectedDate { get; set; }

    public KeyDepositRefundStatus RefundStatus { get; set; } = KeyDepositRefundStatus.NotCollected;

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 1000000)]
    public decimal RefundedAmount { get; set; }

    [DataType(DataType.Date)]
    public DateTime? RefundDate { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public HostelMembership? HostelMembership { get; set; }
}
