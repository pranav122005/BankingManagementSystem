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
        builder.Entity<Member>().HasIndex(x => x.MemberNumber).IsUnique();
        builder.Entity<BankAccount>().HasIndex(x => x.AccountNumber).IsUnique();
        builder.Entity<BankingTransaction>().HasIndex(x => x.Reference).IsUnique();
        builder.Entity<Loan>().HasIndex(x => x.LoanNumber).IsUnique();
        builder.Entity<StandingInstruction>().HasIndex(x => x.Reference).IsUnique();
        builder.Entity<ShareTransaction>().HasIndex(x => x.Reference).IsUnique();
        builder.Entity<Branch>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<ChartOfAccount>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<JournalEntry>().HasIndex(x => x.Reference).IsUnique();
        builder.Entity<MemberRegistryProfile>().HasIndex(x => x.MemberId).IsUnique();
        builder.Entity<DepositTerms>().HasIndex(x => x.AccountId).IsUnique();
        builder.Entity<PayrollRun>().HasIndex(x => x.PeriodKey).IsUnique();
        builder.Entity<ChequeBook>().HasIndex(x => x.BookNumber).IsUnique();
        builder.Entity<ExternalPaymentInstruction>().HasIndex(x => x.Reference).IsUnique();
        builder.Entity<ShareCertificate>().HasIndex(x => x.CertificateNumber).IsUnique();
        builder.Entity<ChequePayment>().HasIndex(x => new { x.AccountId, x.ChequeNumber }).IsUnique();
        builder.Entity<InvestmentHolding>().ToTable("InvestmentHoldings");
        builder.Entity<InvestmentHolding>().HasIndex(x => x.InvestmentNumber).IsUnique();
        builder.Entity<MemberRegistryProfile>().HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MemberRegistryProfile>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<DepositTerms>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<JournalEntry>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<JournalLine>().HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<JournalLine>().HasOne<ChartOfAccount>().WithMany().HasForeignKey(x => x.ChartOfAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<JournalLine>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ChequeBook>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ChequeStopPayment>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Employee>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payslip>().HasOne<PayrollRun>().WithMany().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payslip>().HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<EmployeeLeave>().HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareDividendPayment>().HasOne<ShareDividend>().WithMany().HasForeignKey(x => x.ShareDividendId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareDividendPayment>().HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceChargePosting>().HasOne<ServiceChargeRule>().WithMany().HasForeignKey(x => x.ServiceChargeRuleId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceChargePosting>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<DailyCollection>().HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<DailyCollection>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<DailyCollection>().HasOne<Employee>().WithMany().HasForeignKey(x => x.AgentEmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AgentCommission>().HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InterBranchTransfer>().HasOne<Branch>().WithMany().HasForeignKey(x => x.FromBranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InterBranchTransfer>().HasOne<Branch>().WithMany().HasForeignKey(x => x.ToBranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ExternalPaymentInstruction>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.FromAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AccountInterestPosting>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<LoanInstallment>().HasOne<Loan>().WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BankCollectionDevice>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareCertificate>().HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareCertificate>().HasOne<ShareClass>().WithMany().HasForeignKey(x => x.ShareClassId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareTransfer>().HasOne<Member>().WithMany().HasForeignKey(x => x.FromMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ChequePayment>().HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InvestmentHolding>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ShareTransfer>().HasOne<Member>().WithMany().HasForeignKey(x => x.ToMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BankingTransaction>().HasOne(x => x.FromAccount).WithMany().HasForeignKey(x => x.FromAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BankingTransaction>().HasOne(x => x.ToAccount).WithMany().HasForeignKey(x => x.ToAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BankingTransaction>().HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BankingTransaction>().HasOne(x => x.ReversalOf).WithMany().HasForeignKey(x => x.ReversalOfId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<LedgerEntry>().HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Loan>().HasOne(x => x.DisbursementAccount).WithMany().HasForeignKey(x => x.DisbursementAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StandingInstruction>().HasOne(x => x.FromAccount).WithMany().HasForeignKey(x => x.FromAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StandingInstruction>().HasOne(x => x.ToAccount).WithMany().HasForeignKey(x => x.ToAccountId).OnDelete(DeleteBehavior.Restrict);

        // Store currency and share quantities as integer minor units to avoid floating-point money errors.
        var cents = new ValueConverter<decimal, long>(
            value => decimal.ToInt64(decimal.Round(value * 100m, 0, MidpointRounding.AwayFromZero)),
            value => value / 100m);
        foreach (var property in builder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Where(p => p.ClrType == typeof(decimal)))
            property.SetValueConverter(cents);
    }
}
