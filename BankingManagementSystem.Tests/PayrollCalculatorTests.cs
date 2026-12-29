using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class PayrollCalculatorTests
{
    [Fact]
    public void Calculate_WithoutUnpaidLeave_ComputesExpectedNetPay()
    {
        var result = PayrollCalculator.Calculate(
            basicSalary: 30000m,
            houseRentAllowance: 10000m,
            otherAllowance: 5000m,
            providentFund: 1800m,
            professionalTax: 200m);

        Assert.Equal(45000m, result.GrossPay);
        Assert.Equal(0m, result.UnpaidLeaveDeduction);
        Assert.Equal(2000m, result.StatutoryDeductions);
        Assert.Equal(2000m, result.TotalDeductions);
        Assert.Equal(43000m, result.NetPay);
    }

    [Fact]
    public void Calculate_WithUnpaidLeave_DeductsProRata()
    {
        var result = PayrollCalculator.Calculate(
            basicSalary: 30000m,
            houseRentAllowance: 0m,
            otherAllowance: 0m,
            providentFund: 1800m,
            professionalTax: 200m,
            unpaidLeaveDays: 3m);

        Assert.Equal(30000m, result.GrossPay);
        Assert.Equal(3000m, result.UnpaidLeaveDeduction);
        Assert.Equal(5000m, result.TotalDeductions);
        Assert.Equal(25000m, result.NetPay);
    }

    [Fact]
    public void Calculate_DeductionsExceedGross_ClampsNetPayToZero()
    {
        var result = PayrollCalculator.Calculate(1000m, 0m, 0m, 1500m, 500m, 0m);
        Assert.Equal(0m, result.NetPay);
    }

    [Fact]
    public void Calculate_UnpaidDaysOver30_ClampsTo30()
    {
        var result = PayrollCalculator.Calculate(30000m, 0m, 0m, 0m, 0m, 45m);
        Assert.Equal(30000m, result.UnpaidLeaveDeduction);
        Assert.Equal(0m, result.NetPay);
    }
}
