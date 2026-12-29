namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Safely escapes CSV values and neutralizes spreadsheet formula injection (CWE-1236).
/// </summary>
public static class CsvSanitizer
{
    private static readonly char[] FormulaPrefixes = ['=', '+', '-', '@', '\t', '\r'];

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "\"\"";

        var sanitized = value;
        if (FormulaPrefixes.Contains(sanitized[0]))
            sanitized = "'" + sanitized;

        return "\"" + sanitized.Replace("\"", "\"\"") + "\"";
    }

    public static string Row(params object?[] cells)
    {
        return string.Join(",", cells.Select(c => Escape(c?.ToString())));
    }
}
