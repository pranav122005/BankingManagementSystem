using BankingManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankingManagementSystem.Tests;

public class BankingServiceTests
{
    [Fact]
    public async Task StandingInstruction_PostsBalancedGeneralLedgerEntry()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Asha Patil", null, null, null, null, "admin");
        var savings = await banking.CreateAccountAsync(member.Id, "Savings", "admin");
        var fd = await banking.CreateAccountAsync(member.Id, "Fixed Deposit", "admin");
        await banking.DepositAsync(savings.Id, 2000m, "Initial cash deposit", "admin");

        var si = await banking.CreateStandingInstructionAsync(savings.Id, fd.Id, 500m, "Monthly", DateTime.UtcNow, "admin");
        await banking.RunStandingInstructionAsync(si.Id, "admin");

        var updatedSavings = await fixture.Db.BankAccounts.FindAsync(savings.Id);
        var updatedFd = await fixture.Db.BankAccounts.FindAsync(fd.Id);
        Assert.Equal(1500m, updatedSavings!.Balance);
        Assert.Equal(500m, updatedFd!.Balance);

        var siJournal = await fixture.Db.JournalEntries.FirstOrDefaultAsync(x => x.SourceType == "Standing Transfer");
        Assert.NotNull(siJournal);
        var lines = await fixture.Db.JournalLines.Where(x => x.JournalEntryId == siJournal!.Id).ToListAsync();
        Assert.Equal(500m, lines.Sum(x => x.Debit));
        Assert.Equal(500m, lines.Sum(x => x.Credit));
    }

    [Fact]
    public async Task ReverseTransaction_FiltersBySourceTypeAndMarksOriginalReversed()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Rahul Kulkarni", null, null, null, null, "admin");
        var account = await banking.CreateAccountAsync(member.Id, "Savings", "admin");
        var deposit = await banking.DepositAsync(account.Id, 1000m, "Cash deposit", "admin");

        // Plant a colliding SourceId from another domain
        await accounting.PostAsync("Share Purchase", deposit.Id, "Colliding share purchase",
            [new("1000", 5000m, 0m, "Cash"), new("3000", 0m, 5000m, "Shares")], "admin");

        await banking.ReverseTransactionAsync(deposit.Id, "Duplicate entry", "admin");

        var depositJournal = await fixture.Db.JournalEntries.FirstAsync(x => x.SourceType == "Deposit" && x.SourceId == deposit.Id);
        var shareJournal = await fixture.Db.JournalEntries.FirstAsync(x => x.SourceType == "Share Purchase" && x.SourceId == deposit.Id);
        Assert.Equal("Reversed", depositJournal.Status);
        Assert.Equal("Posted", shareJournal.Status);
    }

    [Fact]
    public async Task ReverseTransaction_FrozenAccount_Throws()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Meera Joshi", null, null, null, null, "admin");
        var account = await banking.CreateAccountAsync(member.Id, "Savings", "admin");
        var deposit = await banking.DepositAsync(account.Id, 1000m, "Deposit", "admin");
        await banking.SetAccountStatusAsync(account.Id, "Frozen", "admin");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            banking.ReverseTransactionAsync(deposit.Id, "Wrong amount", "admin"));
    }

    [Fact]
    public async Task CreateStandingInstruction_PastDate_Throws()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Suresh Deshmukh", null, null, null, null, "admin");
        var a1 = await banking.CreateAccountAsync(member.Id, "Savings", "admin");
        var a2 = await banking.CreateAccountAsync(member.Id, "Current", "admin");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            banking.CreateStandingInstructionAsync(a1.Id, a2.Id, 100m, "Daily", new DateTime(2020, 1, 1), "admin"));
    }
}
