namespace HostelManager.Models;

// WHY: Tracks the lifecycle of a student's complaint (stored as an int in SQL Server, same as PaymentStatus).
public enum ComplaintStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2
}
