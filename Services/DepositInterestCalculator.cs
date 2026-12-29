namespace BankingManagementSystem.Services;

/// <summary>
/// Pure daily pro-rata simple interest calculator for savings and term deposit accounts.
/// </summary>
public static class DepositInterestCalculator
{
    public static int CalculateAccrualDays(DateTime lastInterestDate, DateTime today, DateTime? maturityDate)
    {
        var effectiveEnd = maturityDate.HasValue && maturityDate.Value.Date < today.Date
            ? maturityDate.Value.Date
            : today.Date;
        return Math.Max(0, (effectiveEnd - lastInterestDate.Date).Days);
    }

    public static decimal CalculateSimpleInterest(decimal principalBalance, decimal annualRatePercent, int days)
    {
        if (principalBalance <= 0m || annualRatePercent <= 0m || days <= 0)
            return 0m;

        return decimal.Round(
            principalBalance * annualRatePercent / 100m * days / 365m,
            2,
            MidpointRounding.AwayFromZero);
    }
}
