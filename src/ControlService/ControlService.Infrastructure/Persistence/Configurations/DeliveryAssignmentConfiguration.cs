using ControlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlService.Infrastructure.Persistence.Configurations;

public class DeliveryAssignmentConfiguration : IEntityTypeConfiguration<DeliveryAssignment>
{
    public void Configure(EntityTypeBuilder<DeliveryAssignment> builder)
    {
        builder.ToTable("DeliveryAssignments", table =>
        {
            table.HasCheckConstraint(
                "CK_DeliveryAssignments_Status",
                """
        "Status" IN (
            'Reserved',
            'Accepted',
            'Active',
            'Completed',
            'Released',
            'Rejected',
            'Uncertain'
        )
        """);

            table.HasCheckConstraint(
                "CK_DeliveryAssignments_AssignmentNumber",
                """
        "AssignmentNumber" >= 1
        """);

            table.HasCheckConstraint(
                "CK_DeliveryAssignments_EventNumber",
                """
        "LastProcessedEventNumber" >= 0
        """);

            table.HasCheckConstraint(
                "CK_DeliveryAssignments_PickupPosition",
                """
        "PickupX" BETWEEN 0 AND 9
        AND "PickupY" BETWEEN 0 AND 9
        """);

            table.HasCheckConstraint(
                "CK_DeliveryAssignments_DestinationPosition",
                """
        "DestinationX" BETWEEN 0 AND 9
        AND "DestinationY" BETWEEN 0 AND 9
        """);

            table.HasCheckConstraint(
                "CK_DeliveryAssignments_FinishedAt",
                """
        (
            "Status" IN (
                'Completed',
                'Released',
                'Rejected'
            )
            AND "FinishedAt" IS NOT NULL
            AND "FinishedAt" >= "CreatedAt"
        )
        OR
        (
            "Status" IN (
                'Reserved',
                'Accepted',
                'Active',
                'Uncertain'
            )
            AND "FinishedAt" IS NULL
        )
        """);
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.DeliveryId)
            .IsRequired();

        builder.Property(a => a.DroneId)
            .IsRequired();

        builder.Property(a => a.AssignmentNumber)
            .IsRequired();

        builder.ComplexProperty(a => a.Pickup, position =>
        {
            position.IsRequired();

            position.Property(p => p.X)
                .HasColumnName("PickupX");

            position.Property(p => p.Y)
                .HasColumnName("PickupY");
        });

        builder.ComplexProperty(a => a.Destination, position =>
        {
            position.IsRequired();

            position.Property(p => p.X)
                .HasColumnName("DestinationX");

            position.Property(p => p.Y)
                .HasColumnName("DestinationY");
        });

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.LastProcessedEventNumber)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(a => a.FinishedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.HasOne<Delivery>()
            .WithMany()
            .HasForeignKey(a => a.DeliveryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Drone>()
            .WithMany()
            .HasForeignKey(a => a.DroneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new
        {
            a.DeliveryId,
            a.AssignmentNumber
        })
        .IsUnique()
        .HasDatabaseName("UX_DeliveryAssignments_Generation");

        builder.HasIndex(a => a.DeliveryId)
            .IsUnique()
            .HasFilter("""
                "Status" IN (
                    'Reserved',
                    'Accepted',
                    'Active',
                    'Uncertain'
                )
                """)
            .HasDatabaseName("UX_DeliveryAssignments_ActiveDelivery");

        builder.HasIndex(a => a.DroneId)
            .IsUnique()
            .HasFilter("""
                "Status" IN (
                    'Reserved',
                    'Accepted',
                    'Active',
                    'Uncertain'
                )
                """)
            .HasDatabaseName("UX_DeliveryAssignments_ActiveDrone");
    }
}