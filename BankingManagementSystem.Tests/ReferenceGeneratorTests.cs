using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class ReferenceGeneratorTests
{
    [Fact]
    public void Create_ProducesExpectedPrefixAndTimestamp()
    {
        var fixedUtc = new DateTime(2026, 12, 29, 14, 5, 9, DateTimeKind.Utc);
        var reference = ReferenceGenerator.Create("txn", fixedUtc);

        Assert.StartsWith("TXN-261229140509-", reference);
        Assert.Equal(25, reference.Length);
    }

    [Fact]
    public void Create_GeneratesDistinctValues()
    {
        var refs = Enumerable.Range(0, 50).Select(_ => ReferenceGenerator.Create("REF")).ToHashSet();
        Assert.Equal(50, refs.Count);
    }

    [Fact]
    public void CreateAccountNumber_StartsWith61AndHas16Digits()
    {
        var accountNumber = ReferenceGenerator.CreateAccountNumber(new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc));
        Assert.StartsWith("61261229", accountNumber);
        Assert.Equal(16, accountNumber.Length);
        Assert.All(accountNumber, c => Assert.True(char.IsDigit(c)));
    }
}
