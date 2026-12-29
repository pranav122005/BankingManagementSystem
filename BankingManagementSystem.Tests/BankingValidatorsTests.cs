using BankingManagementSystem.Infrastructure;
using Xunit;

namespace BankingManagementSystem.Tests;

public class BankingValidatorsTests
{
    [Theory]
    [InlineData("2026-01", true)]
    [InlineData("2026-12", true)]
    [InlineData("2026-00", false)]
    [InlineData("2026-13", false)]
    [InlineData("26-01", false)]
    [InlineData("", false)]
    public void IsValidPeriodKey_ValidatesExpectedFormat(string value, bool expected)
        => Assert.Equal(expected, BankingValidators.IsValidPeriodKey(value));

    [Theory]
    [InlineData("2026-27", true)]
    [InlineData("2025-26", true)]
    [InlineData("2026-2027", false)]
    [InlineData("invalid", false)]
    public void IsValidFinancialYear_ValidatesExpectedFormat(string value, bool expected)
        => Assert.Equal(expected, BankingValidators.IsValidFinancialYear(value));

    [Theory]
    [InlineData("SBIN0001234", true)]
    [InlineData("hdfc0009999", true)]
    [InlineData("SBIN1001234", false)]
    [InlineData("SHORT", false)]
    public void IsValidIfsc_ValidatesStandardFormat(string value, bool expected)
        => Assert.Equal(expected, BankingValidators.IsValidIfsc(value));

    [Theory]
    [InlineData("400001", true)]
    [InlineData("12345", false)]
    [InlineData("ABCDEF", false)]
    public void IsValidPinCode_ValidatesSixDigits(string value, bool expected)
        => Assert.Equal(expected, BankingValidators.IsValidPinCode(value));

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(100.50, true)]
    [InlineData(0, false)]
    [InlineData(-5, false)]
    [InlineData(10.123, false)]
    public void IsValidCurrencyAmount_ChecksPositiveTwoDecimals(decimal value, bool expected)
        => Assert.Equal(expected, BankingValidators.IsValidCurrencyAmount(value));
}
