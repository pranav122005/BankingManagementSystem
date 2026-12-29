namespace BankingManagementSystem.Services;

/// <summary>
/// Bilingual (English / Marathi) column headers for exported cooperative-bank CSV reports.
/// </summary>
public static class ReportHeaders
{
    public static string Localize(string language, string english, string marathi)
        => string.Equals(language, "Marathi", StringComparison.OrdinalIgnoreCase) ? marathi : english;

    public static string[] MemberRegister(string language) =>
    [
        Localize(language, "Member No", "सभासद क्र."),
        Localize(language, "Full Name", "पूर्ण नाव"),
        Localize(language, "Phone", "दूरध्वनी"),
        Localize(language, "Email", "ईमेल"),
        Localize(language, "Status", "स्थिती"),
        Localize(language, "Joined", "नोंदणी दिनांक")
    ];

    public static string[] TrialBalance(string language) =>
    [
        Localize(language, "Account Code", "खाते कोड"),
        Localize(language, "Account Name", "खात्याचे नाव"),
        Localize(language, "Account Type", "खात्याचा प्रकार"),
        Localize(language, "Debit", "नावे"),
        Localize(language, "Credit", "जमा"),
        Localize(language, "Net Balance", "निव्वळ शिल्लक")
    ];
}
