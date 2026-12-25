using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelManager.Models;

// Cryptographically secure, single-use, time-limited invitation created by an owner for resident onboarding.
public class ResidentInvitation
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required]
    public int HostelId { get; set; }

    [Required]
    public int RoomId { get; set; }

    [Required]
    public int BedId { get; set; }

    [Required]
    [StringLength(100)]
    public string IntendedName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? IntendedEmail { get; set; }

    [StringLength(20)]
    public string? IntendedPhone { get; set; }

    // Set when an owner targets an existing BookMyBed user via their unique AccountCode.
    public string? TargetUserId { get; set; }

    [DataType(DataType.Date)]
    public DateTime ProposedJoiningDate { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal MonthlyFee { get; set; }

    // Optional offline room-key deposit info proposed on the invitation.
    [Column(TypeName = "decimal(10,2)")]
    public decimal? OptionalKeyDepositAmount { get; set; }

    public bool KeyDepositCollected { get; set; }

    [StringLength(500)]
    public string? KeyDepositNotes { get; set; }

    // SHA-256 hex hash of the raw invitation token (raw token is never stored in DB).
    [Required]
    [StringLength(128)]
    public string TokenHash { get; set; } = string.Empty;

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    // Identity UserId of the logged-in user who claimed/accepted this invitation.
    public string? ClaimedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    public Hostel? Hostel { get; set; }
    public Room? Room { get; set; }
    public Bed? Bed { get; set; }
}
