using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface IAccountingService
{
    Task<JournalEntry> PostAsync(
        string sourceType,
        long? sourceId,
        string narration,
        IEnumerable<JournalLineInput> lines,
        string actor,
        int? branchId = null,
        DateTime? postingDate = null);

    Task<JournalEntry> PostManualAsync(
        DateTime date,
        string narration,
        string debitCode,
        string creditCode,
        decimal amount,
        string actor,
        int? branchId = null);

    Task EnsureChartAsync();
}
