using BankingManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankingManagementSystem.Tests;

public class CooperativeOperationsTests
{
    [Fact]
    public async Task RecordDailyCollection_UpiReference_DebitsBankCurrentAccount1010()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);
        var ops = new CooperativeOperationsService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Priya Kale", null, null, null, null, "admin");
        var account = await banking.CreateAccountAsync(member.Id, "Savings", "admin");

        await ops.RecordDailyCollectionAsync(member.Id, account.Id, null, 750m, "UPI Reference", "teller");

        var bankAccount = await fixture.Db.ChartOfAccounts.FirstAsync(x => x.Code == "1010");
        var bankDebit = await fixture.Db.JournalLines.Where(x => x.ChartOfAccountId == bankAccount.Id).SumAsync(x => x.Debit);
        Assert.Equal(750m, bankDebit);
    }

    [Fact]
    public async Task AddBranch_SecondHeadOffice_Throws()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var ops = new CooperativeOperationsService(fixture.Db, accounting);

        await ops.AddBranchAsync("HO-001", "Head Office", "Main St", null, true);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ops.AddBranchAsync("HO-002", "Second HO", "Other St", null, true));
    }

    [Fact]
    public async Task SaveDepositTerms_OnEdit_PreservesLastInterestDate()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);
        var ops = new CooperativeOperationsService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Vikram Shinde", null, null, null, null, "admin");
        var account = await banking.CreateAccountAsync(member.Id, "Fixed Deposit", "admin");
        await ops.SaveDepositTermsAsync(account.Id, 6.5m, 12, false);

        var originalDate = new DateTime(2026, 1, 1);
        var existing = await fixture.Db.DepositTerms.FirstAsync(x => x.AccountId == account.Id);
        existing.StartDate = originalDate;
        existing.LastInterestDate = originalDate;
        await fixture.Db.SaveChangesAsync();

        await ops.SaveDepositTermsAsync(account.Id, 7.0m, 12, true);

        var updated = await fixture.Db.DepositTerms.FirstAsync(x => x.AccountId == account.Id);
        Assert.Equal(originalDate, updated.StartDate);
        Assert.Equal(originalDate, updated.LastInterestDate);
        Assert.Equal(7.0m, updated.AnnualInterestRate);
        Assert.True(updated.AutoRenew);
    }

    [Fact]
    public async Task SaveMemberProfile_NullOptionalFields_DoesNotThrow()
    {
        using var fixture = new TestDatabaseFixture();
        var accounting = new AccountingService(fixture.Db);
        await accounting.EnsureChartAsync();
        var banking = new BankingService(fixture.Db, accounting);
        var ops = new CooperativeOperationsService(fixture.Db, accounting);

        var member = await banking.CreateMemberAsync("Sneha More", null, null, null, null, "admin");
        await ops.SaveMemberProfileAsync(member.Id, null!, null!, "Ordinary", true, null);

        var profile = await fixture.Db.MemberRegistryProfiles.FirstAsync(x => x.MemberId == member.Id);
        Assert.Equal("", profile.Profession);
        Assert.Equal("", profile.PinCode);
    }
}
