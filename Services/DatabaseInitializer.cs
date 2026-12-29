using BankingManagementSystem.Data;
using BankingManagementSystem.Infrastructure;
using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BankingManagementSystem.Services;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var seedOptions = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;

        await db.Database.EnsureCreatedAsync();
        await EnsureExtendedSchemaAsync(db);
        await scope.ServiceProvider.GetRequiredService<AccountingService>().EnsureChartAsync();

        if (!await db.Branches.AnyAsync())
        {
            db.Branches.Add(new Branch { Code = "HO-001", Name = "Head Office", Address = "Main Office", IsHeadOffice = true });
            await db.SaveChangesAsync();
        }

        // Convert legacy member deposits, outstanding loans and share capital into an opening control journal once.
        if (!await db.JournalEntries.AnyAsync())
        {
            var depositAccounts = await db.BankAccounts.AsNoTracking().Where(x => x.Balance > 0).ToListAsync();
            var deposits = depositAccounts.Where(x => x.AccountType is "Fixed Deposit" or "Recurring Deposit").Sum(x => x.Balance);
            var savings = depositAccounts.Where(x => x.AccountType is not ("Fixed Deposit" or "Recurring Deposit")).Sum(x => x.Balance);
            var loanRows = await db.Loans.AsNoTracking().Where(x => x.Status == "Disbursed" || x.Status == "Completed").ToListAsync();
            var loans = loanRows.Sum(x => x.Principal - x.AmountRepaid);
            var shareRows = await db.ShareTransactions.AsNoTracking().ToListAsync();
            var shareCapital = shareRows.Sum(x => x.Type is "Purchase" or "Transfer In" ? x.Amount : -x.Amount);
            var debits = loans;
            var credits = savings + deposits + shareCapital;
            var openingLines = new List<JournalLineInput>();
            if (loans > 0) openingLines.Add(new("1100", loans, 0m, "Opening loan receivable balances"));
            if (savings > 0) openingLines.Add(new("2000", 0m, savings, "Opening member savings balances"));
            if (deposits > 0) openingLines.Add(new("2010", 0m, deposits, "Opening term deposit balances"));
            if (shareCapital > 0) openingLines.Add(new("3000", 0m, shareCapital, "Opening share capital balances"));
            var difference = decimal.Round(debits - credits, 2);
            if (difference < 0) openingLines.Add(new("3990", -difference, 0m, "Opening balance conversion clearing"));
            else if (difference > 0) openingLines.Add(new("3990", 0m, difference, "Opening balance conversion clearing"));
            if (openingLines.Count >= 2)
                await scope.ServiceProvider.GetRequiredService<AccountingService>().PostAsync("Opening Balance", null, "Opening balances migrated from existing SQLite records", openingLines, "system");
        }

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[]
                 {
                     AuthorizationPolicies.RoleAdmin,
                     AuthorizationPolicies.RoleManager,
                     AuthorizationPolicies.RoleTeller,
                     AuthorizationPolicies.RoleAuditor
                 })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (!seedOptions.Enabled)
        {
            logger.LogInformation("Initial account seeding is disabled (Seed:Enabled=false).");
            return;
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (!string.IsNullOrWhiteSpace(seedOptions.AdminEmail) && !string.IsNullOrWhiteSpace(seedOptions.AdminPassword))
        {
            await EnsureUserAsync(userManager, seedOptions.AdminEmail, seedOptions.AdminPassword, seedOptions.AdminFullName, AuthorizationPolicies.RoleAdmin);
        }
        else if (env.IsDevelopment())
        {
            logger.LogWarning("Seed:AdminPassword is not set. Skipping automatic admin creation; configure Seed__AdminEmail and Seed__AdminPassword via environment variables or dotnet user-secrets.");
        }

        if (!string.IsNullOrWhiteSpace(seedOptions.TellerEmail) && !string.IsNullOrWhiteSpace(seedOptions.TellerPassword))
        {
            await EnsureUserAsync(userManager, seedOptions.TellerEmail, seedOptions.TellerPassword, seedOptions.TellerFullName, AuthorizationPolicies.RoleTeller);
        }
    }

    private static async Task EnsureExtendedSchemaAsync(BankingDbContext db)
    {
        // Additive SQLite DDL keeps existing members/accounts/transactions intact when upgrading.
        var ddl = new[]
        {
            "CREATE TABLE IF NOT EXISTS Branches (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL, Name TEXT NOT NULL, Address TEXT NOT NULL, Phone TEXT NULL, IfscCode TEXT NULL, IsHeadOffice INTEGER NOT NULL, Status TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS MemberRegistryProfiles (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, MemberId INTEGER NOT NULL, Profession TEXT NULL, PinCode TEXT NULL, MemberCategory TEXT NOT NULL, VoterEligible INTEGER NOT NULL, BranchId INTEGER NULL, UpdatedAt TEXT NOT NULL, FOREIGN KEY(MemberId) REFERENCES Members(Id) ON DELETE RESTRICT, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS DepositTerms (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, AccountId INTEGER NOT NULL, AnnualInterestRate INTEGER NOT NULL, TenureMonths INTEGER NOT NULL, StartDate TEXT NOT NULL, MaturityDate TEXT NULL, LastInterestDate TEXT NOT NULL, AutoRenew INTEGER NOT NULL, Compounding TEXT NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ChartOfAccounts (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL, Name TEXT NOT NULL, AccountType TEXT NOT NULL, IsSystemAccount INTEGER NOT NULL, AllowPosting INTEGER NOT NULL, IsActive INTEGER NOT NULL)",
            "CREATE TABLE IF NOT EXISTS JournalEntries (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Reference TEXT NOT NULL, SourceType TEXT NOT NULL, SourceId INTEGER NULL, PostingDate TEXT NOT NULL, Narration TEXT NOT NULL, BranchId INTEGER NULL, PostedBy TEXT NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS JournalLines (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, JournalEntryId INTEGER NOT NULL, ChartOfAccountId INTEGER NOT NULL, BranchId INTEGER NULL, Debit INTEGER NOT NULL, Credit INTEGER NOT NULL, Narration TEXT NOT NULL, FOREIGN KEY(JournalEntryId) REFERENCES JournalEntries(Id) ON DELETE RESTRICT, FOREIGN KEY(ChartOfAccountId) REFERENCES ChartOfAccounts(Id) ON DELETE RESTRICT, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ChequeBooks (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, BookNumber TEXT NOT NULL, AccountId INTEGER NOT NULL, LeafCount INTEGER NOT NULL, FirstChequeNumber TEXT NOT NULL, LastChequeNumber TEXT NOT NULL, IssuedAt TEXT NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ChequeStopPayments (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, AccountId INTEGER NOT NULL, ChequeNumber TEXT NOT NULL, Reason TEXT NOT NULL, Status TEXT NOT NULL, RequestedBy TEXT NOT NULL, CreatedAt TEXT NOT NULL, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS Employees (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, EmployeeCode TEXT NOT NULL, FullName TEXT NOT NULL, Designation TEXT NOT NULL, Phone TEXT NULL, Email TEXT NULL, JoiningDate TEXT NOT NULL, BasicSalary INTEGER NOT NULL, HouseRentAllowance INTEGER NOT NULL, OtherAllowance INTEGER NOT NULL, ProvidentFund INTEGER NOT NULL, ProfessionalTax INTEGER NOT NULL, BranchId INTEGER NULL, Status TEXT NOT NULL, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS PayrollRuns (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, PeriodKey TEXT NOT NULL, ProcessedAt TEXT NOT NULL, ProcessedBy TEXT NOT NULL, GrossTotal INTEGER NOT NULL, DeductionTotal INTEGER NOT NULL, NetTotal INTEGER NOT NULL, Status TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Payslips (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, PayrollRunId INTEGER NOT NULL, EmployeeId INTEGER NOT NULL, GrossPay INTEGER NOT NULL, Deductions INTEGER NOT NULL, NetPay INTEGER NOT NULL, PaymentStatus TEXT NOT NULL, FOREIGN KEY(PayrollRunId) REFERENCES PayrollRuns(Id) ON DELETE RESTRICT, FOREIGN KEY(EmployeeId) REFERENCES Employees(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS EmployeeLeaves (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, EmployeeId INTEGER NOT NULL, LeaveType TEXT NOT NULL, FromDate TEXT NOT NULL, ToDate TEXT NOT NULL, Days INTEGER NOT NULL, Reason TEXT NULL, Status TEXT NOT NULL, AppliedAt TEXT NOT NULL, FOREIGN KEY(EmployeeId) REFERENCES Employees(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ShareClasses (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, FaceValue INTEGER NOT NULL, IsActive INTEGER NOT NULL)",
            "CREATE TABLE IF NOT EXISTS ShareDividends (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, FinancialYear TEXT NOT NULL, DividendRatePercent INTEGER NOT NULL, TotalDeclared INTEGER NOT NULL, DeclaredAt TEXT NOT NULL, Status TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS ShareDividendPayments (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ShareDividendId INTEGER NOT NULL, MemberId INTEGER NOT NULL, EligibleUnits INTEGER NOT NULL, Amount INTEGER NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(ShareDividendId) REFERENCES ShareDividends(Id) ON DELETE RESTRICT, FOREIGN KEY(MemberId) REFERENCES Members(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ServiceChargeRules (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, AppliesToAccountType TEXT NOT NULL, FixedAmount INTEGER NOT NULL, PercentageRate INTEGER NOT NULL, IsActive INTEGER NOT NULL)",
            "CREATE TABLE IF NOT EXISTS ServiceChargePostings (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ServiceChargeRuleId INTEGER NOT NULL, AccountId INTEGER NOT NULL, Reference TEXT NOT NULL, Amount INTEGER NOT NULL, PostedAt TEXT NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(ServiceChargeRuleId) REFERENCES ServiceChargeRules(Id) ON DELETE RESTRICT, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS DailyCollections (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, MemberId INTEGER NOT NULL, AccountId INTEGER NOT NULL, AgentEmployeeId INTEGER NULL, Amount INTEGER NOT NULL, CollectionMode TEXT NOT NULL, ReceiptNumber TEXT NOT NULL, CollectedAt TEXT NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(MemberId) REFERENCES Members(Id) ON DELETE RESTRICT, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT, FOREIGN KEY(AgentEmployeeId) REFERENCES Employees(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS AgentCommissions (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, EmployeeId INTEGER NOT NULL, PeriodKey TEXT NOT NULL, CollectionTotal INTEGER NOT NULL, CommissionRatePercent INTEGER NOT NULL, CommissionAmount INTEGER NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(EmployeeId) REFERENCES Employees(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS InterBranchTransfers (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, FromBranchId INTEGER NOT NULL, ToBranchId INTEGER NOT NULL, Amount INTEGER NOT NULL, Reference TEXT NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, CreatedBy TEXT NOT NULL, FOREIGN KEY(FromBranchId) REFERENCES Branches(Id) ON DELETE RESTRICT, FOREIGN KEY(ToBranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ExternalPaymentInstructions (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, Rail TEXT NOT NULL, FromAccountId INTEGER NOT NULL, BeneficiaryName TEXT NOT NULL, BeneficiaryAccount TEXT NOT NULL, IfscCode TEXT NOT NULL, Amount INTEGER NOT NULL, Reference TEXT NOT NULL, Status TEXT NOT NULL, ResponseMessage TEXT NOT NULL, RequestedBy TEXT NOT NULL, CreatedAt TEXT NOT NULL, FOREIGN KEY(FromAccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS AccountInterestPostings (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, AccountId INTEGER NOT NULL, PeriodKey TEXT NOT NULL, RatePercent INTEGER NOT NULL, Days INTEGER NOT NULL, Amount INTEGER NOT NULL, PostedAt TEXT NOT NULL, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS LoanInstallments (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, LoanId INTEGER NOT NULL, InstallmentNumber INTEGER NOT NULL, DueDate TEXT NOT NULL, EmiAmount INTEGER NOT NULL, PrincipalDue INTEGER NOT NULL, InterestDue INTEGER NOT NULL, PrincipalPaid INTEGER NOT NULL, InterestPaid INTEGER NOT NULL, Status TEXT NOT NULL, PaidAt TEXT NULL, FOREIGN KEY(LoanId) REFERENCES Loans(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS BankCollectionDevices (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, DeviceSerial TEXT NOT NULL, DeviceName TEXT NOT NULL, BranchId INTEGER NULL, Channel TEXT NOT NULL, Status TEXT NOT NULL, RegisteredAt TEXT NOT NULL, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ReportRuns (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ReportType TEXT NOT NULL, PeriodKey TEXT NOT NULL, Language TEXT NOT NULL, GeneratedBy TEXT NOT NULL, GeneratedAt TEXT NOT NULL, Status TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS BackupRecords (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, FileName TEXT NOT NULL, FileSizeBytes INTEGER NOT NULL, CreatedBy TEXT NOT NULL, CreatedAt TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS ShareCertificates (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, CertificateNumber TEXT NOT NULL, MemberId INTEGER NOT NULL, ShareClassId INTEGER NOT NULL, Units INTEGER NOT NULL, IssuedAt TEXT NOT NULL, Status TEXT NOT NULL, FOREIGN KEY(MemberId) REFERENCES Members(Id) ON DELETE RESTRICT, FOREIGN KEY(ShareClassId) REFERENCES ShareClasses(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ShareTransfers (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, FromMemberId INTEGER NOT NULL, ToMemberId INTEGER NOT NULL, Units INTEGER NOT NULL, Status TEXT NOT NULL, RequestedBy TEXT NOT NULL, ReviewedBy TEXT NULL, RequestedAt TEXT NOT NULL, ReviewedAt TEXT NULL, FOREIGN KEY(FromMemberId) REFERENCES Members(Id) ON DELETE RESTRICT, FOREIGN KEY(ToMemberId) REFERENCES Members(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS ChequePayments (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, AccountId INTEGER NOT NULL, ChequeNumber TEXT NOT NULL, PayeeName TEXT NOT NULL, Amount INTEGER NOT NULL, Reference TEXT NOT NULL, Status TEXT NOT NULL, ProcessedBy TEXT NOT NULL, PresentedAt TEXT NOT NULL, FOREIGN KEY(AccountId) REFERENCES BankAccounts(Id) ON DELETE RESTRICT)",
            "CREATE TABLE IF NOT EXISTS InvestmentHoldings (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, InvestmentNumber TEXT NOT NULL, InstrumentType TEXT NOT NULL, InstitutionName TEXT NOT NULL, InstrumentReference TEXT NOT NULL, PrincipalAmount INTEGER NOT NULL, AnnualInterestRate INTEGER NOT NULL, StartDate TEXT NOT NULL, MaturityDate TEXT NULL, LastInterestDate TEXT NOT NULL, InterestAccrued INTEGER NOT NULL, FundingAccountCode TEXT NOT NULL, BranchId INTEGER NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, FOREIGN KEY(BranchId) REFERENCES Branches(Id) ON DELETE RESTRICT)",
            // Unique constraints
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ShareCertificates_CertificateNumber ON ShareCertificates(CertificateNumber)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_Branches_Code ON Branches(Code)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ChartOfAccounts_Code ON ChartOfAccounts(Code)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_JournalEntries_Reference ON JournalEntries(Reference)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_MemberRegistryProfiles_MemberId ON MemberRegistryProfiles(MemberId)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_DepositTerms_AccountId ON DepositTerms(AccountId)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_PayrollRuns_PeriodKey ON PayrollRuns(PeriodKey)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ChequeBooks_BookNumber ON ChequeBooks(BookNumber)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ExternalPaymentInstructions_Reference ON ExternalPaymentInstructions(Reference)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ChequePayments_AccountId_ChequeNumber ON ChequePayments(AccountId, ChequeNumber)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_InvestmentHoldings_InvestmentNumber ON InvestmentHoldings(InvestmentNumber)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_LoanInstallments_LoanId_InstallmentNumber ON LoanInstallments(LoanId, InstallmentNumber)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_AgentCommissions_EmployeeId_PeriodKey ON AgentCommissions(EmployeeId, PeriodKey)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ShareDividends_FinancialYear ON ShareDividends(FinancialYear)",
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ShareDividendPayments_ShareDividendId_MemberId ON ShareDividendPayments(ShareDividendId, MemberId)",
            // Performance indexes for hot queries and foreign-key lookups
            "CREATE INDEX IF NOT EXISTS IX_JournalLines_JournalEntryId ON JournalLines(JournalEntryId)",
            "CREATE INDEX IF NOT EXISTS IX_JournalLines_ChartOfAccountId ON JournalLines(ChartOfAccountId)",
            "CREATE INDEX IF NOT EXISTS IX_JournalLines_BranchId ON JournalLines(BranchId)",
            "CREATE INDEX IF NOT EXISTS IX_JournalEntries_PostingDate ON JournalEntries(PostingDate)",
            "CREATE INDEX IF NOT EXISTS IX_JournalEntries_SourceType_SourceId ON JournalEntries(SourceType, SourceId)",
            "CREATE INDEX IF NOT EXISTS IX_BankingTransactions_CreatedAt ON BankingTransactions(CreatedAt)",
            "CREATE INDEX IF NOT EXISTS IX_BankingTransactions_FromAccountId ON BankingTransactions(FromAccountId)",
            "CREATE INDEX IF NOT EXISTS IX_BankingTransactions_ToAccountId ON BankingTransactions(ToAccountId)",
            "CREATE INDEX IF NOT EXISTS IX_BankingTransactions_MemberId ON BankingTransactions(MemberId)",
            "CREATE INDEX IF NOT EXISTS IX_LedgerEntries_AccountId ON LedgerEntries(AccountId)",
            "CREATE INDEX IF NOT EXISTS IX_LedgerEntries_CreatedAt ON LedgerEntries(CreatedAt)",
            "CREATE INDEX IF NOT EXISTS IX_LoanInstallments_LoanId_DueDate_Status ON LoanInstallments(LoanId, DueDate, Status)",
            "CREATE INDEX IF NOT EXISTS IX_StandingInstructions_IsActive_NextRunAt ON StandingInstructions(IsActive, NextRunAt)",
            "CREATE INDEX IF NOT EXISTS IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt)",
            "CREATE INDEX IF NOT EXISTS IX_ChequeBooks_AccountId_Status ON ChequeBooks(AccountId, Status)",
            "CREATE INDEX IF NOT EXISTS IX_ChequeStopPayments_AccountId_ChequeNumber_Status ON ChequeStopPayments(AccountId, ChequeNumber, Status)"
        };
        foreach (var statement in ddl)
            await db.Database.ExecuteSqlRawAsync(statement);
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> users, string email, string password, string name, string role)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, IsEnabled = true };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded) throw new InvalidOperationException("Could not create starter user: " + string.Join("; ", result.Errors.Select(x => x.Description)));
        }
        if (!await users.IsInRoleAsync(user, role)) await users.AddToRoleAsync(user, role);
    }
}
