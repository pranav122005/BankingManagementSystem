using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingManagementSystem.Data.Configurations;

public sealed class ChequeBookConfiguration : IEntityTypeConfiguration<ChequeBook>
{
    public void Configure(EntityTypeBuilder<ChequeBook> builder)
    {
        builder.HasIndex(x => x.BookNumber).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.Status });
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChequeStopPaymentConfiguration : IEntityTypeConfiguration<ChequeStopPayment>
{
    public void Configure(EntityTypeBuilder<ChequeStopPayment> builder)
    {
        builder.HasIndex(x => new { x.AccountId, x.ChequeNumber, x.Status });
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChequePaymentConfiguration : IEntityTypeConfiguration<ChequePayment>
{
    public void Configure(EntityTypeBuilder<ChequePayment> builder)
    {
        builder.HasIndex(x => new { x.AccountId, x.ChequeNumber }).IsUnique();
        builder.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
