using System.Text.RegularExpressions;

namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Reusable input validation helpers for cooperative banking formats.
/// </summary>
public static partial class BankingValidators
{
    public static bool IsValidPeriodKey(string? value)
        => !string.IsNullOrWhiteSpace(value) && PeriodKeyRegex().IsMatch(value.Trim());

    public static bool IsValidFinancialYear(string? value)
        => !string.IsNullOrWhiteSpace(value) && FinancialYearRegex().IsMatch(value.Trim());

    public static bool IsValidIfsc(string? value)
        => !string.IsNullOrWhiteSpace(value) && IfscRegex().IsMatch(value.Trim().ToUpperInvariant());

    public static bool IsValidPinCode(string? value)
        => !string.IsNullOrWhiteSpace(value) && PinCodeRegex().IsMatch(value.Trim());

    public static bool IsValidPhone(string? value)
        => !string.IsNullOrWhiteSpace(value) && PhoneRegex().IsMatch(value.Trim());

    public static bool IsValidCurrencyAmount(decimal amount)
        => amount > 0m && decimal.Round(amount, 2) == amount;

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PeriodKeyRegex();

    [GeneratedRegex(@"^\d{4}-\d{2}$")]
    private static partial Regex FinancialYearRegex();

    [GeneratedRegex(@"^[A-Z]{4}0[A-Z0-9]{6}$")]
    private static partial Regex IfscRegex();

    [GeneratedRegex(@"^\d{6}$")]
    private static partial Regex PinCodeRegex();

    [GeneratedRegex(@"^\+?[0-9\-\s]{7,18}$")]
    private static partial Regex PhoneRegex();
}
