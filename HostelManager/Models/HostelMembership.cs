using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelManager.Models;

// Connects one permanent user account (UserId) to a specific hostel stay, preserving full stay history.
public class HostelMembership
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    // Optional link to a legacy Student row so existing records and payments stay intact.
    public int? LegacyStudentId { get; set; }

    [Required]
    public int HostelId { get; set; }

    [Required]
    public int RoomId { get; set; }

    // Nullable after vacating so the bed becomes available for future residents.
    public int? BedId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime JoiningDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime? VacatingDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime? NextDueDate { get; set; }

    public MembershipStatus Status { get; set; } = MembershipStatus.Active;

    [Column(TypeName = "decimal(10,2)")]
    public decimal MonthlyFee { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Hostel? Hostel { get; set; }
    public Room? Room { get; set; }
    public Bed? Bed { get; set; }
    public Student? LegacyStudent { get; set; }
    public KeyDepositRecord? KeyDeposit { get; set; }
}
