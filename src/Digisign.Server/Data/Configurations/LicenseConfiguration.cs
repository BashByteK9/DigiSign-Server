using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Digisign.Server.Data.Configurations;

public class LicenseConfiguration : IEntityTypeConfiguration<License>
{
    public void Configure(EntityTypeBuilder<License> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.LicenseKeyValue).HasMaxLength(64);
        builder.HasIndex(l => l.LicenseKeyValue).IsUnique().HasFilter("\"LicenseKeyValue\" IS NOT NULL");
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(16);

        builder.HasOne(l => l.Customer)
            .WithMany(c => c.Licenses)
            .HasForeignKey(l => l.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
