namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Validates file names used in backup/restore workflows to prevent path traversal (CWE-22).
/// </summary>
public static class SafeFileName
{
    public static bool IsValidDatabaseBackupName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var trimmed = fileName.Trim();
        if (trimmed != fileName)
            return false;

        if (trimmed.Contains("..") || trimmed.Contains('/') || trimmed.Contains('\\'))
            return false;

        var baseName = Path.GetFileName(trimmed);
        return string.Equals(baseName, trimmed, StringComparison.Ordinal)
               && trimmed.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
               && trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }
}
