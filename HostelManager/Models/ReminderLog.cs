using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Logs every reminder email sent so the same reminder is never sent twice in one day (Section 11).
public class ReminderLog
{
    public int Id { get; set; }

    // Filled when sending the owner's daily summary email ("OwnerSummary").
    public string? OwnerId { get; set; }

    // Filled when sending an individual resident reminder.
    public int? HostelMembershipId { get; set; }
    public HostelMembership? HostelMembership { get; set; }

    // One of: DayBefore, DueToday, Overdue, OwnerSummary.
    [Required]
    [StringLength(30)]
    public string ReminderType { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime? ForDueDate { get; set; }

    // Date-only (DateTime.Today) when the reminder was sent.
    [Required]
    [DataType(DataType.Date)]
    public DateTime SentOn { get; set; }
}
