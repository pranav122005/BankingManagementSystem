using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class MakerCheckerPolicyTests
{
    [Fact]
    public void EnsureDifferentActor_SameUserCaseInsensitive_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MakerCheckerPolicy.EnsureDifferentActor("admin@local.bank", "ADMIN@local.bank", "approve loan"));
    }

    [Fact]
    public void EnsureDifferentActor_DifferentUsers_DoesNotThrow()
    {
        var ex = Record.Exception(() =>
            MakerCheckerPolicy.EnsureDifferentActor("teller@local.bank", "manager@local.bank", "approve loan"));
        Assert.Null(ex);
    }

    [Fact]
    public void CanApprove_RejectsSelfApprovalAndMissingActors()
    {
        Assert.False(MakerCheckerPolicy.CanApprove("user1", "user1"));
        Assert.False(MakerCheckerPolicy.CanApprove("", "user2"));
        Assert.True(MakerCheckerPolicy.CanApprove("user1", "user2"));
    }
}
