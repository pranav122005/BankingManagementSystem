using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface IAccountService
{
    Task<BankAccount> CreateAccountAsync(int memberId, string accountType, string actor);
    Task SetAccountStatusAsync(int id, string status, string actor);
    Task<BankingTransaction> DepositAsync(int accountId, decimal amount, string description, string actor);
    Task<BankingTransaction> WithdrawAsync(int accountId, decimal amount, string description, string actor);
    Task<BankingTransaction> TransferAsync(int fromId, int toId, decimal amount, string description, string actor, string type = "Transfer");
}
