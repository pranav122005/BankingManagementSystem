namespace BankingManagementSystem.Models;

public sealed record DashboardKpiResponse(
    int Members,
    int ActiveAccounts,
    decimal TotalDeposits,
    decimal OutstandingLoans,
    int PendingLoans,
    int TotalTransactions,
    DateTime GeneratedAtUtc);

public sealed record TrialBalanceAccountDto(
    string Code,
    string Name,
    string AccountType,
    decimal Debit,
    decimal Credit,
    decimal NetBalance);

public sealed record TrialBalanceResponse(
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced,
    IReadOnlyList<TrialBalanceAccountDto> Accounts);
