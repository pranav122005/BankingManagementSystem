namespace BankingManagementSystem.Services.Interfaces;

public interface ICollectionService
{
    Task RecordDailyCollectionAsync(int memberId, int accountId, int? agentId, decimal amount, string mode, string actor);
    Task CalculateCommissionAsync(int employeeId, string period, decimal rate, string actor);
    Task PayAgentCommissionAsync(int commissionId, string fundingAccountCode, string actor);
}
