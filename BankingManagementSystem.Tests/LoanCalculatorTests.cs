using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class LoanCalculatorTests
{
    [Fact]
    public void CalculateMonthlyEmi_ZeroInterest_DividesEvenly()
    {
        var emi = LoanCalculator.CalculateMonthlyEmi(12000m, 0m, 12);
        Assert.Equal(1000.00m, emi);
    }

    [Fact]
    public void CalculateMonthlyEmi_StandardRate_ReturnsExpectedAmount()
    {
        var emi = LoanCalculator.CalculateMonthlyEmi(100000m, 12m, 12);
        Assert.Equal(8884.88m, emi);
    }

    [Theory]
    [InlineData(0, 10, 12)]
    [InlineData(-5000, 10, 12)]
    [InlineData(10000, -1, 12)]
    [InlineData(10000, 51, 12)]
    [InlineData(10000, 10, 0)]
    [InlineData(10000, 10, 361)]
    public void CalculateMonthlyEmi_InvalidInputs_ThrowsArgumentOutOfRange(decimal principal, decimal rate, int term)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanCalculator.CalculateMonthlyEmi(principal, rate, term));
    }

    [Fact]
    public void GenerateSchedule_SumOfPrincipalEqualsOriginalPrincipal()
    {
        var start = new DateTime(2026, 1, 1);
        var schedule = LoanCalculator.GenerateSchedule(50000m, 10.5m, 18, start);

        Assert.Equal(18, schedule.Count);
        Assert.Equal(50000.00m, schedule.Sum(x => x.PrincipalDue));
        Assert.Equal(0m, schedule[^1].RemainingPrincipal);
        Assert.Equal(new DateTime(2026, 2, 1), schedule[0].DueDate);
        Assert.Equal(new DateTime(2027, 7, 1), schedule[^1].DueDate);
    }

    [Fact]
    public void GenerateSchedule_EachRowEmiEqualsPrincipalPlusInterest()
    {
        var schedule = LoanCalculator.GenerateSchedule(25000m, 9.25m, 12, new DateTime(2026, 3, 15));
        foreach (var row in schedule)
        {
            Assert.Equal(row.PrincipalDue + row.InterestDue, row.EmiAmount);
            Assert.True(row.PrincipalDue >= 0m);
            Assert.True(row.InterestDue >= 0m);
        }
    }
}
