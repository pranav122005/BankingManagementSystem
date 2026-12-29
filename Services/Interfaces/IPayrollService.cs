namespace BankingManagementSystem.Services.Interfaces;

public interface IPayrollService
{
    Task ApplyLeaveAsync(int employeeId, string leaveType, DateTime from, DateTime to, string? reason);
    Task ReviewLeaveAsync(int id, bool approve);
    Task<int> ProcessPayrollAsync(string period, string actor);
    Task PayPayslipAsync(int payslipId, string actor);
}
