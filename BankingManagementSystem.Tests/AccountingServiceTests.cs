using BankingManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankingManagementSystem.Tests;

public class AccountingServiceTests
{
    [Fact]
    public async Task EnsureChartAsync_SeedsExpectedSystemAccountsOnce()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);

        await accounting.EnsureChartAsync();
        await accounting.EnsureChartAsync();

        var count = await fixture.Db.ChartOfAccounts.CountAsync();
        Assert.Equal(21, count);
    }

    [Fact]
    public async Task PostAsync_UnbalancedJournal_Throws()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            accounting.PostAsync("Manual", null, "Unbalanced",
                [new("1000", 500m, 0m, "Dr"), new("3990", 0m, 400m, "Cr")], "tester"));
    }

    [Fact]
    public async Task PostAsync_CashOutflowExceedingControlBalance_Throws()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            accounting.PostAsync("Test", null, "Overdraw cash",
                [new("5000", 100m, 0m, "Expense"), new("1000", 0m, 100m, "Cash out")], "tester"));
    }

    [Fact]
    public async Task PostAsync_BalancedOpeningCash_PersistsJournalLines()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();

        var entry = await accounting.PostManualAsync(DateTime.UtcNow.Date, "Opening cash", "1000", "3990", 5000m, "admin");

        Assert.Equal("Posted", entry.Status);
        var lines = await fixture.Db.JournalLines.Where(x => x.JournalEntryId == entry.Id).ToListAsync();
        Assert.Equal(2, lines.Count);
        Assert.Equal(5000m, lines.Sum(x => x.Debit));
        Assert.Equal(5000m, lines.Sum(x => x.Credit));
    }
}
