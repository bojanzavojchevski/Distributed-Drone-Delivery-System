using ControlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlService.Infrastructure.Persistence.Configurations;

public class DroneTelemetryConfiguration
    : IEntityTypeConfiguration<DroneTelemetry>
{
    public void Configure(EntityTypeBuilder<DroneTelemetry> builder)
    {
        builder.ToTable("DroneTelemetries", table =>
        {
            table.HasCheckConstraint(
                "CK_DroneTelemetries_Position",
                """
        "X" BETWEEN 0 AND 9
        AND "Y" BETWEEN 0 AND 9
        """);

            table.HasCheckConstraint(
                "CK_DroneTelemetries_BatteryPercentage",
                """
        "BatteryPercentage" BETWEEN 0 AND 100
        """);

            table.HasCheckConstraint(
                "CK_DroneTelemetries_TelemetryNumber",
                """
        "TelemetryNumber" > 0
        """);

            table.HasCheckConstraint(
                "CK_DroneTelemetries_ReportedStatus",
                """
        "ReportedStatus" IN (
            'Idle',
            'ToPickup',
            'ToDestination',
            'Returning',
            'Charging',
            'Stopped',
            'Error'
        )
        """);
        });

        builder.HasKey(t => t.DroneId);

        builder.Property(t => t.DroneId)
            .ValueGeneratedNever();

        builder.ComplexProperty(t => t.Position, position =>
        {
            position.IsRequired();

            position.Property(p => p.X)
                .HasColumnName("X");

            position.Property(p => p.Y)
                .HasColumnName("Y");
        });

        builder.Property(t => t.BatteryPercentage)
            .IsRequired();

        builder.Property(t => t.ReportedStatus)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(t => t.CurrentAssignmentId)
            .IsRequired(false);

        builder.Property(t => t.TelemetryNumber)
            .IsRequired();

        builder.Property(t => t.MeasuredAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(t => t.ReceivedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<Drone>()
            .WithOne()
            .HasForeignKey<DroneTelemetry>(t => t.DroneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}