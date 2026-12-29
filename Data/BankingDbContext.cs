using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BankingManagementSystem.Data;

public class BankingDbContext(DbContextOptions<BankingDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankingTransaction> BankingTransactions => Set<BankingTransaction>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<ShareTransaction> ShareTransactions => Set<ShareTransaction>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<StandingInstruction> StandingInstructions => Set<StandingInstruction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<MemberRegistryProfile> MemberRegistryProfiles => Set<MemberRegistryProfile>();
    public DbSet<DepositTerms> DepositTerms => Set<DepositTerms>();
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<ChequeBook> ChequeBooks => Set<ChequeBook>();
    public DbSet<ChequeStopPayment> ChequeStopPayments => Set<ChequeStopPayment>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<EmployeeLeave> EmployeeLeaves => Set<EmployeeLeave>();
    public DbSet<ShareClass> ShareClasses => Set<ShareClass>();
    public DbSet<ShareDividend> ShareDividends => Set<ShareDividend>();
    public DbSet<ShareDividendPayment> ShareDividendPayments => Set<ShareDividendPayment>();
    public DbSet<ServiceChargeRule> ServiceChargeRules => Set<ServiceChargeRule>();
    public DbSet<ServiceChargePosting> ServiceChargePostings => Set<ServiceChargePosting>();
    public DbSet<DailyCollection> DailyCollections => Set<DailyCollection>();
    public DbSet<AgentCommission> AgentCommissions => Set<AgentCommission>();
    public DbSet<InterBranchTransfer> InterBranchTransfers => Set<InterBranchTransfer>();
    public DbSet<ExternalPaymentInstruction> ExternalPaymentInstructions => Set<ExternalPaymentInstruction>();
    public DbSet<AccountInterestPosting> AccountInterestPostings => Set<AccountInterestPosting>();
    public DbSet<LoanInstallment> LoanInstallments => Set<LoanInstallment>();
    public DbSet<BankCollectionDevice> BankCollectionDevices => Set<BankCollectionDevice>();
    public DbSet<ReportRun> ReportRuns => Set<ReportRun>();
    public DbSet<BackupRecord> BackupRecords => Set<BackupRecord>();
    public DbSet<ShareCertificate> ShareCertificates => Set<ShareCertificate>();
    public DbSet<ShareTransfer> ShareTransfers => Set<ShareTransfer>();
    public DbSet<ChequePayment> ChequePayments => Set<ChequePayment>();
    public DbSet<InvestmentHolding> Investments => Set<InvestmentHolding>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(BankingDbContext).Assembly);

        // Store currency and share quantities as integer minor units to avoid floating-point money errors.
        var cents = new ValueConverter<decimal, long>(
            value => decimal.ToInt64(decimal.Round(value * 100m, 0, MidpointRounding.AwayFromZero)),
            value => value / 100m);

        foreach (var property in builder.Model.GetEntityTypes()
                     .SelectMany(e => e.GetProperties())
                     .Where(p => p.ClrType == typeof(decimal)))
        {
            property.SetValueConverter(cents);
        }
    }
}
