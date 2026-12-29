using BankingManagementSystem.Infrastructure;
using Xunit;

namespace BankingManagementSystem.Tests;

public class DomainConstantsTests
{
    [Theory]
    [InlineData(DomainConstants.AccountTypes.FixedDeposit, true)]
    [InlineData(DomainConstants.AccountTypes.RecurringDeposit, true)]
    [InlineData(DomainConstants.AccountTypes.Savings, false)]
    [InlineData(DomainConstants.AccountTypes.Current, false)]
    public void IsTermDeposit_ClassifiesAccountTypesCorrectly(string accountType, bool expected)
        => Assert.Equal(expected, DomainConstants.AccountTypes.IsTermDeposit(accountType));

    [Fact]
    public void LeaveTypes_ContainsPrivilegeAndUnpaid()
    {
        Assert.Contains(DomainConstants.LeaveTypes.Privilege, DomainConstants.LeaveTypes.All);
        Assert.Contains(DomainConstants.LeaveTypes.Unpaid, DomainConstants.LeaveTypes.All);
    }
}
