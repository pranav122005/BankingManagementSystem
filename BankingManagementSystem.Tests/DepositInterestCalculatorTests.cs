using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class DepositInterestCalculatorTests
{
    [Fact]
    public void CalculateAccrualDays_CapsAtMaturityDate()
    {
        var days = DepositInterestCalculator.CalculateAccrualDays(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 2, 15),
            new DateTime(2026, 1, 31));

        Assert.Equal(30, days);
    }

    [Fact]
    public void CalculateAccrualDays_UsesTodayWhenNoMaturity()
    {
        var days = DepositInterestCalculator.CalculateAccrualDays(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 11),
            null);

        Assert.Equal(10, days);
    }

    [Fact]
    public void CalculateAccrualDays_ReturnsZeroWhenLastDateInFuture()
    {
        var days = DepositInterestCalculator.CalculateAccrualDays(
            new DateTime(2026, 5, 1),
            new DateTime(2026, 4, 1),
            null);

        Assert.Equal(0, days);
    }

    [Fact]
    public void CalculateSimpleInterest_ExactFullYear()
    {
        var interest = DepositInterestCalculator.CalculateSimpleInterest(10000m, 6m, 365);
        Assert.Equal(600.00m, interest);
    }

    [Theory]
    [InlineData(0, 6, 30)]
    [InlineData(10000, 0, 30)]
    [InlineData(10000, 6, 0)]
    [InlineData(-1000, 6, 30)]
    public void CalculateSimpleInterest_NonPositiveInputs_ReturnsZero(decimal balance, decimal rate, int days)
    {
        Assert.Equal(0m, DepositInterestCalculator.CalculateSimpleInterest(balance, rate, days));
    }
}
