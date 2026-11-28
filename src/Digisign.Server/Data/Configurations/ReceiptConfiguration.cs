using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Digisign.Server.Data.Configurations;

public class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
{
    public void Configure(EntityTypeBuilder<Receipt> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Amount).HasColumnType("numeric(12,2)");
        builder.Property(r => r.ReferenceNumber).IsRequired().HasMaxLength(64);
        builder.Property(r => r.PaymentMode).HasConversion<string>().HasMaxLength(16);

        builder.HasOne(r => r.Customer)
            .WithMany(c => c.Receipts)
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.License)
            .WithMany(l => l.Receipts)
            .HasForeignKey(r => r.LicenseId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
