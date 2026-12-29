using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingManagementSystem.Data.Configurations;

public sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.HasIndex(x => x.LoanNumber).IsUnique();
        builder.HasIndex(x => new { x.MemberId, x.Status });
        builder.HasOne(x => x.DisbursementAccount).WithMany().HasForeignKey(x => x.DisbursementAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
