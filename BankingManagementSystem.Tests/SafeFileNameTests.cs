using BankingManagementSystem.Infrastructure;
using Xunit;

namespace BankingManagementSystem.Tests;

public class SafeFileNameTests
{
    [Theory]
    [InlineData("banking-backup-20261229-120000.db", true)]
    [InlineData("snapshot.DB", true)]
    [InlineData("../banking-backup.db", false)]
    [InlineData("sub/banking-backup.db", false)]
    [InlineData("sub\\banking-backup.db", false)]
    [InlineData("backup.txt", false)]
    [InlineData("", false)]
    [InlineData(" leading-space.db", false)]
    public void IsValidDatabaseBackupName_BlocksPathTraversalAndInvalidExtensions(string name, bool expected)
        => Assert.Equal(expected, SafeFileName.IsValidDatabaseBackupName(name));
}
