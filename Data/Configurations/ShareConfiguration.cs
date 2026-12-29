using BankingManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankingManagementSystem.Data.Configurations;

public sealed class ShareTransactionConfiguration : IEntityTypeConfiguration<ShareTransaction>
{
    public void Configure(EntityTypeBuilder<ShareTransaction> builder)
    {
        builder.HasIndex(x => x.Reference).IsUnique();
    }
}

public sealed class ShareCertificateConfiguration : IEntityTypeConfiguration<ShareCertificate>
{
    public void Configure(EntityTypeBuilder<ShareCertificate> builder)
    {
        builder.HasIndex(x => x.CertificateNumber).IsUnique();
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ShareClass>().WithMany().HasForeignKey(x => x.ShareClassId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ShareDividendConfiguration : IEntityTypeConfiguration<ShareDividend>
{
    public void Configure(EntityTypeBuilder<ShareDividend> builder)
    {
        builder.HasIndex(x => x.FinancialYear).IsUnique();
    }
}

public sealed class ShareDividendPaymentConfiguration : IEntityTypeConfiguration<ShareDividendPayment>
{
    public void Configure(EntityTypeBuilder<ShareDividendPayment> builder)
    {
        builder.HasIndex(x => new { x.ShareDividendId, x.MemberId }).IsUnique();
        builder.HasOne<ShareDividend>().WithMany().HasForeignKey(x => x.ShareDividendId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ShareTransferConfiguration : IEntityTypeConfiguration<ShareTransfer>
{
    public void Configure(EntityTypeBuilder<ShareTransfer> builder)
    {
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.FromMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.ToMemberId).OnDelete(DeleteBehavior.Restrict);
    }
}
