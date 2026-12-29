namespace BankingManagementSystem.Services.Interfaces;

public interface IDepositService
{
    Task SaveDepositTermsAsync(int accountId, decimal rate, int months, bool autoRenew);
    Task<int> ProcessDepositMaturitiesAsync(string actor);
    Task RenewMaturedDepositAsync(int accountId, string actor);
    Task<int> AccrueDepositInterestAsync(string actor);
}
