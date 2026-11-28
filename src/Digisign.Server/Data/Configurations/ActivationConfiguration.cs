using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Digisign.Server.Data.Configurations;

public class ActivationConfiguration : IEntityTypeConfiguration<Activation>
{
    public void Configure(EntityTypeBuilder<Activation> builder)
    {
        builder.HasKey(a => a.Id);

        // At most one currently-open (DeactivatedAt IS NULL) activation per license -
        // this is the DB-level, race-proof enforcement of "one active device per license."
        // The app layer still pre-checks for a friendly error message before relying on this.
        builder.HasIndex(a => a.LicenseId)
            .HasDatabaseName("IX_Activations_OneActivePerLicense")
            .HasFilter("\"DeactivatedAt\" IS NULL")
            .IsUnique();

        builder.HasOne(a => a.License)
            .WithMany(l => l.Activations)
            .HasForeignKey(a => a.LicenseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Device)
            .WithMany(d => d.Activations)
            .HasForeignKey(a => a.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
