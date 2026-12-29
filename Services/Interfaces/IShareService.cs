using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface IShareService
{
    Task<ShareTransaction> RecordShareAsync(int memberId, string type, decimal units, decimal unitPrice, string actor);
    Task DeclareDividendAsync(string financialYear, decimal rate, string actor);
    Task<int> PayDividendsAsync(int dividendId, string actor);
}
