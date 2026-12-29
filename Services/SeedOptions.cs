namespace BankingManagementSystem.Services;

/// <summary>
/// Configuration options for optional initial role and staff account seeding.
/// Supply values via environment variables (Seed__AdminEmail, Seed__AdminPassword) in production.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public string AdminFullName { get; set; } = "System Administrator";

    public string? TellerEmail { get; set; }
    public string? TellerPassword { get; set; }
    public string TellerFullName { get; set; } = "Bank Teller";
}
