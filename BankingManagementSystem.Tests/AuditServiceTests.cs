using BankingManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankingManagementSystem.Tests;

public class AuditServiceTests
{
    private sealed class FixedTimeProvider(DateTimeOffset fixedUtc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => fixedUtc;
    }

    [Fact]
    public async Task LogAsync_NormalizesActionAndUsesTimeProvider()
    {
        using var fixture = new TestDatabaseFixture();
        var expectedTime = new DateTimeOffset(2026, 6, 15, 10, 30, 0, TimeSpan.Zero);
        var service = new AuditService(fixture.Db, new FixedTimeProvider(expectedTime));

        await service.LogAsync("  ", "create", "Member", "42", "Created member record");

        var log = await fixture.Db.AuditLogs.SingleAsync();
        Assert.Equal("system", log.Actor);
        Assert.Equal("CREATE", log.Action);
        Assert.Equal("Member", log.Entity);
        Assert.Equal("42", log.EntityId);
        Assert.Equal(expectedTime.UtcDateTime, log.CreatedAt);
    }
}
