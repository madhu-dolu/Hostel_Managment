using System.ComponentModel.DataAnnotations;

namespace HostelManager.Models;

// One permanent resident profile per registered individual (independent of hostel stays).
public class ResidentProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile number is required.")]
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    // Contact verification flags (kept false until future verification phases).
    public bool IsEmailVerified { get; set; } = false;
    public bool IsPhoneVerified { get; set; } = false;

    // Unique resident code (e.g. BMB-482913) so owners can safely target an existing account.
    [Required]
    [StringLength(20)]
    public string AccountCode { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
