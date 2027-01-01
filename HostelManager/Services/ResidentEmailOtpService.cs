using System.Security.Cryptography;
using System.Text;
using HostelManager.Data;
using HostelManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Services;

public enum OtpRequestStatus
{
    Sent,
    RateLimited,
    DeliveryUnavailable
}

public class OtpRequestResult
{
    public OtpRequestStatus Status { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool UsedConsoleFallback { get; init; }

    public static OtpRequestResult Sent(string message, bool usedConsoleFallback = false) =>
        new() { Status = OtpRequestStatus.Sent, Message = message, UsedConsoleFallback = usedConsoleFallback };

    public static OtpRequestResult RateLimited(string message) =>
        new() { Status = OtpRequestStatus.RateLimited, Message = message };

    public static OtpRequestResult DeliveryUnavailable(string message) =>
        new() { Status = OtpRequestStatus.DeliveryUnavailable, Message = message };
}

public class OtpVerifyResult
{
    public bool Succeeded { get; init; }
    public IdentityUser? User { get; init; }
    public string Message { get; init; } = string.Empty;

    public static OtpVerifyResult Success(IdentityUser user) =>
        new() { Succeeded = true, User = user };

    public static OtpVerifyResult Failure(string message) =>
        new() { Succeeded = false, Message = message };
}

// Handles short-lived, single-use 6-digit email OTP sign-in codes for Resident accounts ONLY.
public class ResidentEmailOtpService
{
    public const int CodeExpiryMinutes = 5;
    public const int ResendCooldownSeconds = 60;
    public const int MaxRequestsPerWindow = 5;
    public const int RequestWindowMinutes = 15;
    public const int MaxVerifyAttempts = 5;

    private const string GenericSentMessage =
        "If a resident account exists for that email, a 6-digit sign-in code has been sent. It expires in 5 minutes.";
    private const string GenericInvalidCodeMessage =
        "Invalid or expired code. Please check the 6-digit code or request a new one.";

    private readonly HostelDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly EmailSender _emailSender;
    private readonly IHostEnvironment _env;
    private readonly ILogger<ResidentEmailOtpService> _logger;

    public ResidentEmailOtpService(
        HostelDbContext context,
        UserManager<IdentityUser> userManager,
        EmailSender emailSender,
        IHostEnvironment env,
        ILogger<ResidentEmailOtpService> logger)
    {
        _context = context;
        _userManager = userManager;
        _emailSender = emailSender;
        _env = env;
        _logger = logger;
    }

    public async Task<OtpRequestResult> RequestOtpAsync(string rawEmail, string? clientIp)
    {
        string trimmedEmail = rawEmail.Trim();
        string normalizedEmail = trimmedEmail.ToLowerInvariant();
        DateTime now = DateTime.UtcNow;

        // Per-email cooldown: max 1 code every 60 seconds.
        DateTime cooldownSince = now.AddSeconds(-ResendCooldownSeconds);
        bool sentRecently = await _context.ResidentEmailOtps
            .AnyAsync(o => o.Email == normalizedEmail && o.CreatedAtUtc >= cooldownSince);
        if (sentRecently)
        {
            return OtpRequestResult.RateLimited(
                $"Please wait {ResendCooldownSeconds} seconds before requesting another code.");
        }

        // Per-email window limit: max 5 codes per 15 minutes.
        DateTime windowSince = now.AddMinutes(-RequestWindowMinutes);
        int recentCount = await _context.ResidentEmailOtps
            .CountAsync(o => o.Email == normalizedEmail && o.CreatedAtUtc >= windowSince);
        if (recentCount >= MaxRequestsPerWindow)
        {
            return OtpRequestResult.RateLimited(
                "Too many sign-in code requests for this email. Please try again in 15 minutes.");
        }

        IdentityUser? user = await _userManager.FindByEmailAsync(trimmedEmail);
        if (user == null)
        {
            // Return the same generic message to avoid revealing whether an account exists.
            return OtpRequestResult.Sent(GenericSentMessage);
        }

        // Server-side role gate: allow ONLY Resident accounts, never Owners or other roles.
        bool isResident = await _userManager.IsInRoleAsync(user, "Resident");
        bool isOwner = await _userManager.IsInRoleAsync(user, "Owner");
        if (!isResident || isOwner || await _userManager.IsLockedOutAsync(user))
        {
            _logger.LogInformation("Skipped email OTP request for non-resident or unavailable account {UserId}.", user.Id);
            return OtpRequestResult.Sent(GenericSentMessage);
        }

        // If SMTP is not configured outside Development, fail safely without logging any OTP code.
        bool allowConsoleFallback = _env.IsDevelopment();
        if (!_emailSender.IsConfigured && !allowConsoleFallback)
        {
            _logger.LogWarning("Resident email OTP cannot be sent because SMTP settings are not configured.");
            return OtpRequestResult.DeliveryUnavailable(
                "Email sign-in is temporarily unavailable. Please log in with your password instead.");
        }

        // Invalidate any previous unused codes for this user before issuing a new one.
        await _context.ResidentEmailOtps
            .Where(o => o.UserId == user.Id && !o.IsInvalidated && o.ConsumedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsInvalidated, true));

        // Generate a cryptographically random 6-digit code and store only its salted SHA-256 hash.
        string rawCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        string salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        string codeHash = ComputeHash(salt, rawCode);

        var otp = new ResidentEmailOtp
        {
            UserId = user.Id,
            Email = normalizedEmail,
            Salt = salt,
            CodeHash = codeHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(CodeExpiryMinutes),
            IsInvalidated = false,
            AttemptCount = 0,
            RequestedFromIp = string.IsNullOrWhiteSpace(clientIp)
                ? null
                : (clientIp.Length > 64 ? clientIp[..64] : clientIp)
        };

        _context.ResidentEmailOtps.Add(otp);
        await _context.SaveChangesAsync();

        string subject = "Your Hostel Manager sign-in code";
        string body =
            $"Your 6-digit sign-in code is: {rawCode}\n\n" +
            $"This code expires in {CodeExpiryMinutes} minutes and can only be used once.\n\n" +
            "If you did not request this code, you can safely ignore this email.";

        try
        {
            bool sent = await _emailSender.SendEmailAsync(user.Email!, subject, body, allowConsoleFallback);
            if (!sent)
            {
                otp.IsInvalidated = true;
                await _context.SaveChangesAsync();
                return OtpRequestResult.DeliveryUnavailable(
                    "Email sign-in is temporarily unavailable. Please log in with your password instead.");
            }
        }
        catch (Exception ex)
        {
            // Never log the raw code; invalidate the OTP if email delivery failed.
            _logger.LogError(ex, "Failed to send resident login OTP email for user {UserId}.", user.Id);
            otp.IsInvalidated = true;
            await _context.SaveChangesAsync();
            return OtpRequestResult.DeliveryUnavailable(
                "Could not send the sign-in email right now. Please try again shortly or log in with your password.");
        }

        return OtpRequestResult.Sent(GenericSentMessage, usedConsoleFallback: !_emailSender.IsConfigured && allowConsoleFallback);
    }

    public async Task<OtpVerifyResult> VerifyOtpAsync(string rawEmail, string rawCode)
    {
        string trimmedEmail = rawEmail.Trim();
        string trimmedCode = rawCode.Trim();
        if (trimmedCode.Length != 6 || !trimmedCode.All(char.IsAsciiDigit))
        {
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        IdentityUser? user = await _userManager.FindByEmailAsync(trimmedEmail);
        if (user == null)
        {
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        // Re-check server-side role gate before verifying or signing in.
        bool isResident = await _userManager.IsInRoleAsync(user, "Resident");
        bool isOwner = await _userManager.IsInRoleAsync(user, "Owner");
        if (!isResident || isOwner || await _userManager.IsLockedOutAsync(user))
        {
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        DateTime now = DateTime.UtcNow;

        ResidentEmailOtp? otp = await _context.ResidentEmailOtps
            .Where(o => o.UserId == user.Id && !o.IsInvalidated && o.ConsumedAtUtc == null)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync();

        if (otp == null || otp.ExpiresAtUtc <= now)
        {
            if (otp != null && !otp.IsInvalidated)
            {
                otp.IsInvalidated = true;
                await _context.SaveChangesAsync();
            }
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        if (otp.AttemptCount >= MaxVerifyAttempts)
        {
            otp.IsInvalidated = true;
            await _context.SaveChangesAsync();
            return OtpVerifyResult.Failure("Too many invalid attempts. Please request a new 6-digit code.");
        }

        string candidateHash = ComputeHash(otp.Salt, trimmedCode);
        bool matches = CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(candidateHash),
            Encoding.ASCII.GetBytes(otp.CodeHash));

        if (!matches)
        {
            otp.AttemptCount += 1;
            if (otp.AttemptCount >= MaxVerifyAttempts)
            {
                otp.IsInvalidated = true;
                await _context.SaveChangesAsync();
                return OtpVerifyResult.Failure("Too many invalid attempts. Please request a new 6-digit code.");
            }

            await _context.SaveChangesAsync();
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        // Atomically consume the OTP so concurrent requests with the same code cannot both succeed.
        int consumed = await _context.ResidentEmailOtps
            .Where(o => o.Id == otp.Id && o.ConsumedAtUtc == null && !o.IsInvalidated && o.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.ConsumedAtUtc, now));

        if (consumed != 1)
        {
            return OtpVerifyResult.Failure(GenericInvalidCodeMessage);
        }

        // Proof of inbox ownership: mark the resident's email as confirmed/verified.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }

        ResidentProfile? profile = await _context.ResidentProfiles
            .FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (profile != null && !profile.IsEmailVerified)
        {
            profile.IsEmailVerified = true;
            profile.UpdatedAt = now;
            await _context.SaveChangesAsync();
        }

        return OtpVerifyResult.Success(user);
    }

    public static string ComputeHash(string salt, string rawCode)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{rawCode}"));
        return Convert.ToHexString(hashBytes);
    }
}
