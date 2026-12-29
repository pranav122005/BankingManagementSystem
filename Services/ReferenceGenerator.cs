using System.Security.Cryptography;

namespace BankingManagementSystem.Services;

/// <summary>
/// Generates collision-resistant business reference numbers using cryptographic randomness.
/// </summary>
public static class ReferenceGenerator
{
    public static string Create(string prefix, DateTime? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            throw new ArgumentException("Reference prefix is required.", nameof(prefix));

        var timestamp = (utcNow ?? DateTime.UtcNow).ToString("yyMMddHHmmss");
        var random = RandomNumberGenerator.GetHexString(8);
        return $"{prefix.Trim().ToUpperInvariant()}-{timestamp}-{random}";
    }

    public static string CreateAccountNumber(DateTime? utcNow = null)
    {
        var date = (utcNow ?? DateTime.UtcNow).ToString("yyMMdd");
        var suffix = RandomNumberGenerator.GetInt32(10000000, 99999999);
        return $"61{date}{suffix}";
    }
}
