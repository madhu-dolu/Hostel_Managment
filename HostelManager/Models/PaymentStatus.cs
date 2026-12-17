namespace HostelManager.Models;

// Status of a student's payment request (Section 7, BR9).
public enum PaymentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
