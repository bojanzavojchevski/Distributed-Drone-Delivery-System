using ControlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlService.Infrastructure.Persistence.Configurations;

public class DroneConfiguration : IEntityTypeConfiguration<Drone>
{
    public void Configure(EntityTypeBuilder<Drone> builder)
    {
        builder.ToTable("Drones", table =>
        {
            table.HasCheckConstraint(
                "CK_Drones_AvailabilityStatus",
                """
        "AvailabilityStatus" IN (
            'Available',
            'Reserved',
            'Busy',
            'Returning',
            'Charging',
            'SuspectedOffline',
            'RecoveryRequired'
        )
        """);
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.AvailabilityStatus)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();


        builder.Property(d => d.LastReadyAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.Property(d => d.LastFreshTelemetryAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.HasIndex(d => d.AvailabilityStatus);

        builder.HasIndex(d => d.LastFreshTelemetryAt);
    }
}
