using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingManagementSystem.Data.Configurations;

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class MemberRegistryProfileConfiguration : IEntityTypeConfiguration<MemberRegistryProfile>
{
    public void Configure(EntityTypeBuilder<MemberRegistryProfile> builder)
    {
        builder.HasIndex(x => x.MemberId).IsUnique();
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DepositTermsConfiguration : IEntityTypeConfiguration<DepositTerms>
{
    public void Configure(EntityTypeBuilder<DepositTerms> builder)
    {
        builder.HasIndex(x => x.AccountId).IsUnique();
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
