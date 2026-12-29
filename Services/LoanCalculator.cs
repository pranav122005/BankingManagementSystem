namespace BankingManagementSystem.Services;

public record EmiScheduleRow(
    int InstallmentNumber,
    DateTime DueDate,
    decimal EmiAmount,
    decimal PrincipalDue,
    decimal InterestDue,
    decimal RemainingPrincipal);

/// <summary>
/// Pure reducing-balance EMI calculator for cooperative bank lending.
/// </summary>
public static class LoanCalculator
{
    public const double MaxAnnualInterestRate = 50.0;
    public const int MaxTermMonths = 360;

    public static decimal CalculateMonthlyEmi(decimal principal, decimal annualRatePercent, int termMonths)
    {
        if (principal <= 0) throw new ArgumentOutOfRangeException(nameof(principal), "Principal must be positive.");
        if (annualRatePercent < 0 || annualRatePercent > (decimal)MaxAnnualInterestRate)
            throw new ArgumentOutOfRangeException(nameof(annualRatePercent), $"Interest rate must be between 0 and {MaxAnnualInterestRate}%.");
        if (termMonths < 1 || termMonths > MaxTermMonths)
            throw new ArgumentOutOfRangeException(nameof(termMonths), $"Term must be between 1 and {MaxTermMonths} months.");

        var monthlyRate = annualRatePercent / 1200m;
        if (monthlyRate == 0m)
            return decimal.Round(principal / termMonths, 2, MidpointRounding.AwayFromZero);

        var factor = (decimal)Math.Pow((double)(1m + monthlyRate), termMonths);
        var emi = principal * monthlyRate * factor / (factor - 1m);
        return decimal.Round(emi, 2, MidpointRounding.AwayFromZero);
    }

    public static IReadOnlyList<EmiScheduleRow> GenerateSchedule(
        decimal principal,
        decimal annualRatePercent,
        int termMonths,
        DateTime startDate)
    {
        var emi = CalculateMonthlyEmi(principal, annualRatePercent, termMonths);
        var monthlyRate = annualRatePercent / 1200m;
        var balance = decimal.Round(principal, 2, MidpointRounding.AwayFromZero);
        var rows = new List<EmiScheduleRow>(termMonths);

        for (var n = 1; n <= termMonths; n++)
        {
            var interest = decimal.Round(balance * monthlyRate, 2, MidpointRounding.AwayFromZero);
            var principalPart = n == termMonths
                ? balance
                : Math.Min(balance, Math.Max(0m, decimal.Round(emi - interest, 2, MidpointRounding.AwayFromZero)));
            var amount = principalPart + interest;
            balance -= principalPart;

            rows.Add(new EmiScheduleRow(n, startDate.Date.AddMonths(n), amount, principalPart, interest, balance));
        }

        return rows;
    }
}
