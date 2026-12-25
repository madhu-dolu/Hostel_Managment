using System.Security.Cryptography;
using System.Text;

namespace HostelManager.Services;

// Generates cryptographically secure single-use invitation tokens and computes SHA-256 hashes.
public static class InvitationTokenHelper
{
    public static string GenerateRawToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public static string HashToken(string rawToken)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken.Trim()));
        return Convert.ToHexString(hashBytes);
    }
}
