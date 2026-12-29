using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface ITransactionService
{
    Task<BankingTransaction> ReverseTransactionAsync(long transactionId, string reason, string actor);
}
