namespace BankingManagementSystem.Services;

/// <summary>
/// Enforces segregation of duties (maker-checker) between initiation and approval/reversal actions.
/// </summary>
public static class MakerCheckerPolicy
{
    public static void EnsureDifferentActor(string? maker, string? checker, string actionDescription)
    {
        if (string.IsNullOrWhiteSpace(maker) || string.IsNullOrWhiteSpace(checker))
            return;

        if (string.Equals(maker.Trim(), checker.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Segregation of duties violation: the same user cannot both initiate and {actionDescription}.");
    }

    public static bool CanApprove(string? maker, string? checker)
    {
        if (string.IsNullOrWhiteSpace(maker) || string.IsNullOrWhiteSpace(checker))
            return false;
        return !string.Equals(maker.Trim(), checker.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
