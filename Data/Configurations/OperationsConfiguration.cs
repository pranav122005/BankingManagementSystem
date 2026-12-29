using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingManagementSystem.Data.Configurations;

public sealed class ServiceChargePostingConfiguration : IEntityTypeConfiguration<ServiceChargePosting>
{
    public void Configure(EntityTypeBuilder<ServiceChargePosting> builder)
    {
        builder.HasOne<ServiceChargeRule>().WithMany().HasForeignKey(x => x.ServiceChargeRuleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DailyCollectionConfiguration : IEntityTypeConfiguration<DailyCollection>
{
    public void Configure(EntityTypeBuilder<DailyCollection> builder)
    {
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany().HasForeignKey(x => x.AgentEmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AgentCommissionConfiguration : IEntityTypeConfiguration<AgentCommission>
{
    public void Configure(EntityTypeBuilder<AgentCommission> builder)
    {
        builder.HasIndex(x => new { x.EmployeeId, x.PeriodKey }).IsUnique();
        builder.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InterBranchTransferConfiguration : IEntityTypeConfiguration<InterBranchTransfer>
{
    public void Configure(EntityTypeBuilder<InterBranchTransfer> builder)
    {
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.FromBranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.ToBranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExternalPaymentInstructionConfiguration : IEntityTypeConfiguration<ExternalPaymentInstruction>
{
    public void Configure(EntityTypeBuilder<ExternalPaymentInstruction> builder)
    {
        builder.HasIndex(x => x.Reference).IsUnique();
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.FromAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AccountInterestPostingConfiguration : IEntityTypeConfiguration<AccountInterestPosting>
{
    public void Configure(EntityTypeBuilder<AccountInterestPosting> builder)
    {
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LoanInstallmentConfiguration : IEntityTypeConfiguration<LoanInstallment>
{
    public void Configure(EntityTypeBuilder<LoanInstallment> builder)
    {
        builder.HasIndex(x => new { x.LoanId, x.InstallmentNumber }).IsUnique();
        builder.HasIndex(x => new { x.LoanId, x.DueDate, x.Status });
        builder.HasOne<Loan>().WithMany().HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BankCollectionDeviceConfiguration : IEntityTypeConfiguration<BankCollectionDevice>
{
    public void Configure(EntityTypeBuilder<BankCollectionDevice> builder)
    {
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InvestmentHoldingConfiguration : IEntityTypeConfiguration<InvestmentHolding>
{
    public void Configure(EntityTypeBuilder<InvestmentHolding> builder)
    {
        builder.ToTable("InvestmentHoldings");
        builder.HasIndex(x => x.InvestmentNumber).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasIndex(x => x.CreatedAt);
    }
}
