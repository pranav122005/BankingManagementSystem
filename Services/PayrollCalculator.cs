namespace BankingManagementSystem.Services;

public record PayrollCalculationResult(
    decimal GrossPay,
    decimal UnpaidLeaveDeduction,
    decimal StatutoryDeductions,
    decimal TotalDeductions,
    decimal NetPay);

/// <summary>
/// Pure payroll calculator including pro-rata deductions for approved unpaid leaves.
/// </summary>
public static class PayrollCalculator
{
    public const decimal StandardMonthlyDays = 30m;

    public static PayrollCalculationResult Calculate(
        decimal basicSalary,
        decimal houseRentAllowance,
        decimal otherAllowance,
        decimal providentFund,
        decimal professionalTax,
        decimal unpaidLeaveDays = 0m)
    {
        var fullGross = Math.Max(0m, basicSalary) + Math.Max(0m, houseRentAllowance) + Math.Max(0m, otherAllowance);
        var boundedUnpaidDays = Math.Clamp(unpaidLeaveDays, 0m, StandardMonthlyDays);
        var unpaidDeduction = boundedUnpaidDays > 0m
            ? decimal.Round(fullGross / StandardMonthlyDays * boundedUnpaidDays, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var statutory = Math.Max(0m, providentFund) + Math.Max(0m, professionalTax);
        var totalDeductions = unpaidDeduction + statutory;
        var netPay = Math.Max(0m, fullGross - totalDeductions);

        return new PayrollCalculationResult(fullGross, unpaidDeduction, statutory, totalDeductions, netPay);
    }
}
