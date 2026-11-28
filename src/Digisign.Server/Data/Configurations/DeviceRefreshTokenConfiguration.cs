using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Digisign.Server.Data.Configurations;

public class DeviceRefreshTokenConfiguration : IEntityTypeConfiguration<DeviceRefreshToken>
{
    public void Configure(EntityTypeBuilder<DeviceRefreshToken> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.HasOne(t => t.License)
            .WithMany()
            .HasForeignKey(t => t.LicenseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.Device)
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
