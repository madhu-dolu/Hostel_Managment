namespace HostelManager.Models;

// Status of a resident's stay/membership at a specific hostel.
public enum MembershipStatus
{
    Pending = 0,
    Active = 1,
    Vacated = 2,
    Cancelled = 3
}

// Lifecycle of a manual/code-based hostel joining invitation.
public enum InvitationStatus
{
    Pending = 0,
    AwaitingOwnerConfirmation = 1,
    Accepted = 2,
    Declined = 3,
    Expired = 4,
    Cancelled = 5
}

// Offline refund status for an optional physical room-key deposit.
public enum KeyDepositRefundStatus
{
    NotCollected = 0,
    Held = 1,
    PartiallyRefunded = 2,
    FullyRefunded = 3
}

// Lifecycle of a resident complaint.
public enum ComplaintStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2
}
