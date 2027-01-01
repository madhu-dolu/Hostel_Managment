using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// Stores a hashed, short-lived, single-use 6-digit email sign-in code for Resident accounts only.
public class ResidentEmailOtp
{
    public int Id { get; set; }

    // Foreign key to AspNetUsers.Id (Restrict delete).
    [Required]
    public string UserId { get; set; } = string.Empty;

    // Normalized (lowercase, trimmed) email address used for lookup and rate limiting.
    [Required]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    // Random per-code salt (Base64) so identical 6-digit codes produce different hashes.
    [Required]
    [StringLength(64)]
    public string Salt { get; set; } = string.Empty;

    // SHA-256 hash (hex) of "<salt>:<code>". The raw 6-digit code is never stored in the database.
    [Required]
    [StringLength(64)]
    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    // Set once the code is successfully used (prevents replay/reuse).
    public DateTime? ConsumedAtUtc { get; set; }

    // Set to true when superseded by a newer code or after too many wrong attempts.
    public bool IsInvalidated { get; set; } = false;

    // Counts failed verification attempts for this code.
    public int AttemptCount { get; set; } = 0;

    [StringLength(64)]
    public string? RequestedFromIp { get; set; }
}
