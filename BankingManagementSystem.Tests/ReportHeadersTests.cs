using BankingManagementSystem.Services;
using Xunit;

namespace BankingManagementSystem.Tests;

public class ReportHeadersTests
{
    [Fact]
    public void MemberRegister_English_ReturnsExpectedColumns()
    {
        var headers = ReportHeaders.MemberRegister("English");
        Assert.Equal(6, headers.Length);
        Assert.Equal("Member No", headers[0]);
        Assert.Equal("Full Name", headers[1]);
    }

    [Fact]
    public void MemberRegister_Marathi_ReturnsLocalizedColumns()
    {
        var headers = ReportHeaders.MemberRegister("Marathi");
        Assert.Equal(6, headers.Length);
        Assert.Equal("सभासद क्र.", headers[0]);
        Assert.Equal("पूर्ण नाव", headers[1]);
    }

    [Fact]
    public void TrialBalance_ReturnsSixColumnsInBothLanguages()
    {
        Assert.Equal(6, ReportHeaders.TrialBalance("English").Length);
        Assert.Equal(6, ReportHeaders.TrialBalance("Marathi").Length);
    }
}
