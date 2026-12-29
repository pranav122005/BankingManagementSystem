using BankingManagementSystem.Infrastructure;
using Xunit;

namespace BankingManagementSystem.Tests;

public class CsvSanitizerTests
{
    [Theory]
    [InlineData("=SUM(A1:A2)", "\"'=SUM(A1:A2)\"")]
    [InlineData("+1234", "\"'+1234\"")]
    [InlineData("-500", "\"'-500\"")]
    [InlineData("@cmd", "\"'@cmd\"")]
    public void Escape_NeutralizesFormulaPrefixes(string input, string expected)
    {
        Assert.Equal(expected, CsvSanitizer.Escape(input));
    }

    [Fact]
    public void Escape_DoublesEmbeddedQuotes()
    {
        Assert.Equal("\"A \"\"quoted\"\" name\"", CsvSanitizer.Escape("A \"quoted\" name"));
    }

    [Fact]
    public void Escape_NullOrEmpty_ReturnsEmptyQuotes()
    {
        Assert.Equal("\"\"", CsvSanitizer.Escape(null));
        Assert.Equal("\"\"", CsvSanitizer.Escape(""));
    }

    [Fact]
    public void Row_JoinsEscapedColumns()
    {
        var row = CsvSanitizer.Row("REF-1", "Member, A", 100.50m);
        Assert.Equal("\"REF-1\",\"Member, A\",\"100.50\"", row);
    }
}
