using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelManager.Models;

// Represents one payment request submitted by a resident with a UPI screenshot.
public class Payment
{
    public int Id { get; set; }

    // Links payment to a specific hostel stay (HostelMembership).
    public int? HostelMembershipId { get; set; }

    // Number of months being paid (1 to 12, BR12).
    [Required]
    [Range(1, 12)]
    public int MonthsPaid { get; set; }

    // Always calculated on the server as Student.MonthlyFee * MonthsPaid (BR11).
    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal AmountPaid { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime RequestedOn { get; set; }

    // Saved GUID file name inside PrivateUploads/payments (Section 12.5).
    [Required]
    [StringLength(300)]
    public string ScreenshotPath { get; set; } = string.Empty;

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [DataType(DataType.Date)]
    public DateTime? ApprovedOn { get; set; }

    [StringLength(300)]
    public string? RejectReason { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DueDateBefore { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DueDateAfter { get; set; }

    // Navigation property back to HostelMembership.
    public HostelMembership? HostelMembership { get; set; }
}
