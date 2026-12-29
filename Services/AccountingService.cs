using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BankingManagementSystem.Services;

public record JournalLineInput(string AccountCode, decimal Debit, decimal Credit, string Narration, int? BranchId = null);

public class AccountingService(BankingDbContext db)
{
    public async Task<JournalEntry> PostAsync(string sourceType, long? sourceId, string narration,
        IEnumerable<JournalLineInput> lines, string actor, int? branchId = null, DateTime? postingDate = null)
    {
        var items = lines.ToList();
        if (items.Count < 2) throw new InvalidOperationException("A journal requires at least two lines.");
        if (items.Any(x => x.Debit < 0 || x.Credit < 0 || (x.Debit > 0 && x.Credit > 0) || (x.Debit == 0 && x.Credit == 0)))
            throw new InvalidOperationException("Each journal line must contain either a positive debit or a positive credit.");
        var debit = decimal.Round(items.Sum(x => x.Debit), 2);
        var credit = decimal.Round(items.Sum(x => x.Credit), 2);
        if (debit <= 0 || debit != credit) throw new InvalidOperationException($"Journal is not balanced. Debit ₹{debit:N2}; credit ₹{credit:N2}.");

        var codes = items.Select(x => x.AccountCode).Distinct().ToList();
        var accounts = await db.ChartOfAccounts.Where(x => codes.Contains(x.Code) && x.IsActive && x.AllowPosting).ToDictionaryAsync(x => x.Code);
        var missing = codes.Where(c => !accounts.ContainsKey(c)).ToList();
        if (missing.Count > 0) throw new InvalidOperationException("Missing or inactive chart accounts: " + string.Join(", ", missing));

        // Cash/bank control accounts cannot be credited beyond their posted debit balance.
        foreach (var cashCode in new[] { "1000", "1010" }.Where(codes.Contains))
        {
            var netOutflow = items.Where(x => x.AccountCode == cashCode).Sum(x => x.Credit - x.Debit);
            if (netOutflow <= 0) continue;
            var cashAccountId = accounts[cashCode].Id;
            var available = await db.JournalLines.Where(x => x.ChartOfAccountId == cashAccountId).SumAsync(x => x.Debit - x.Credit);
            if (available < netOutflow)
                throw new InvalidOperationException($"Insufficient {accounts[cashCode].Name} control balance. Available ₹{available:N2}; required ₹{netOutflow:N2}. Record and reconcile opening cash/bank funds before posting this payment.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? ownedTransaction = null;
        if (db.Database.CurrentTransaction is null)
            ownedTransaction = await db.Database.BeginTransactionAsync();
        try
        {
            var entry = new JournalEntry
            {
                Reference = $"JV-{DateTime.UtcNow:yyMMddHHmmss}-{RandomNumberGenerator.GetInt32(1000, 9999)}",
                SourceType = sourceType, SourceId = sourceId, PostingDate = (postingDate ?? DateTime.UtcNow).Date,
                Narration = narration, BranchId = branchId, PostedBy = actor, Status = "Posted"
            };
            db.JournalEntries.Add(entry);
            await db.SaveChangesAsync();
            foreach (var line in items)
                db.JournalLines.Add(new JournalLine { JournalEntryId = entry.Id, ChartOfAccountId = accounts[line.AccountCode].Id,
                    Debit = line.Debit, Credit = line.Credit, BranchId = line.BranchId ?? branchId, Narration = line.Narration });
            await db.SaveChangesAsync();
            if (ownedTransaction is not null) await ownedTransaction.CommitAsync();
            return entry;
        }
        catch
        {
            if (ownedTransaction is not null) await ownedTransaction.RollbackAsync();
            throw;
        }
        finally
        {
            if (ownedTransaction is not null) await ownedTransaction.DisposeAsync();
        }
    }

    public Task<JournalEntry> PostManualAsync(DateTime date, string narration, string debitCode, string creditCode, decimal amount, string actor, int? branchId = null)
    {
        if (amount <= 0) throw new InvalidOperationException("Amount must be greater than zero.");
        if (debitCode == creditCode) throw new InvalidOperationException("Debit and credit accounts must be different.");
        return PostAsync("Manual Voucher", null, narration,
            [new(debitCode, amount, 0, narration), new(creditCode, 0, amount, narration)], actor, branchId, date);
    }

    public async Task EnsureChartAsync()
    {
        var defaults = new (string Code, string Name, string Type)[]
        {
            ("1000", "Cash in Hand", "Asset"), ("1010", "Bank Current Account", "Asset"), ("1100", "Loans Receivable", "Asset"), ("1300", "Investments", "Asset"),
            ("1200", "Accrued Interest Receivable", "Asset"), ("2000", "Member Savings Deposits", "Liability"),
            ("2010", "Fixed / Recurring Deposits", "Liability"), ("2020", "Salary Payable", "Liability"),
            ("2030", "Inter-Branch Clearing", "Liability"), ("2040", "Statutory Deductions Payable", "Liability"), ("2050", "Agent Commission Payable", "Liability"), ("2060", "Share Dividend Payable", "Liability"), ("3000", "Share Capital", "Equity"), ("3990", "Opening Balance Clearing", "Equity"),
            ("4000", "Loan Interest Income", "Income"), ("4010", "Service Charge Income", "Income"),
            ("4020", "Other Operating Income", "Income"), ("5000", "Salary Expense", "Expense"),
            ("5010", "Deposit Interest Expense", "Expense"), ("5020", "Dividend Expense", "Expense"), ("5030", "Agent Commission Expense", "Expense")
        };
        foreach (var item in defaults)
            if (!await db.ChartOfAccounts.AnyAsync(x => x.Code == item.Code))
                db.ChartOfAccounts.Add(new ChartOfAccount { Code = item.Code, Name = item.Name, AccountType = item.Type, IsSystemAccount = true, AllowPosting = true, IsActive = true });
        await db.SaveChangesAsync();
    }
}
