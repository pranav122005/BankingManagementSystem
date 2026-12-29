using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface ILoanService
{
    Task<Loan> ApplyForLoanAsync(int memberId, int accountId, decimal principal, double rate, int termMonths, string purpose, string actor);
    Task DecideLoanAsync(int loanId, bool approve, string actor);
    Task<BankingTransaction> DisburseLoanAsync(int loanId, string actor);
    Task<BankingTransaction> RepayLoanAsync(int loanId, int payingAccountId, decimal amount, string actor);
    Task GenerateLoanScheduleAsync(int loanId);
    Task PayLoanInstallmentAsync(long installmentId, int payingAccountId, string actor);
}
