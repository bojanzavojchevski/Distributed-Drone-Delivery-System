using ControlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlService.Infrastructure.Persistence.Configurations;

public class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("Deliveries", table =>
        {
            table.HasCheckConstraint(
                "CK_Deliveries_Status",
                """
            "Status" IN (
                'Pending',
                'Assigned',
                'PickedUp',
                'InTransit',
                'Delivered',
                'AtTransferPoint',
                'RecoveryRequired',
                'Failed'
            )
            """);

            table.HasCheckConstraint(
                "CK_Deliveries_AssignmentNumber",
                """
        "AssignmentNumber" >= 0
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_PickupPosition",
                """
        "PickupX" BETWEEN 0 AND 9
        AND "PickupY" BETWEEN 0 AND 9
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_DestinationPosition",
                """
        "DestinationX" BETWEEN 0 AND 9
        AND "DestinationY" BETWEEN 0 AND 9
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_DifferentPositions",
                """
        "PickupX" <> "DestinationX"
        OR "PickupY" <> "DestinationY"
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_PackagePosition",
                """
        (
            "PackageX" IS NULL
            AND "PackageY" IS NULL
        )
        OR
        (
            "PackageX" IS NOT NULL
            AND "PackageY" IS NOT NULL
            AND "PackageX" BETWEEN 0 AND 9
            AND "PackageY" BETWEEN 0 AND 9
        )
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_PackageCustody",
                """
        (
            "PackageState" = 'AtLocation'
            AND "PackageX" IS NOT NULL
            AND "PackageY" IS NOT NULL
            AND "CarryingDroneId" IS NULL
        )
        OR
        (
            "PackageState" = 'OnDrone'
            AND "PackageX" IS NULL
            AND "PackageY" IS NULL
            AND "CarryingDroneId" IS NOT NULL
        )
        OR
        (
            "PackageState" = 'Unknown'
            AND "PackageX" IS NULL
            AND "PackageY" IS NULL
            AND "CarryingDroneId" IS NULL
        )
        """);

            table.HasCheckConstraint(
                "CK_Deliveries_Timestamps",
                """
        "UpdatedAt" >= "CreatedAt"
        """);
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .ValueGeneratedNever();

        builder.ComplexProperty(d => d.Pickup, position =>
        {
            position.IsRequired();

            position.Property(p => p.X)
                .HasColumnName("PickupX");

            position.Property(p => p.Y)
                .HasColumnName("PickupY");
        });

        builder.ComplexProperty(d => d.Destination, position =>
        {
            position.IsRequired();

            position.Property(p => p.X)
                .HasColumnName("DestinationX");

            position.Property(p => p.Y)
                .HasColumnName("DestinationY");
        });

        builder.Property(d => d.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(d => d.AssignmentNumber)
            .IsRequired();

        builder.Property(d => d.PackageState)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.ComplexProperty(d => d.PackagePosition, position =>
        {
            position.IsRequired(false);

            position.Property(p => p.X)
                .HasColumnName("PackageX");

            position.Property(p => p.Y)
                .HasColumnName("PackageY");
        });

        builder.Property(d => d.CarryingDroneId)
            .IsRequired(false);

        builder.HasOne<Drone>()
            .WithMany()
            .HasForeignKey(d => d.CarryingDroneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(d => d.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(d => d.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(d => new { d.Status, d.CreatedAt });

        builder.HasIndex(d => d.CarryingDroneId)
            .IsUnique()
            .HasFilter("""
                "CarryingDroneId" IS NOT NULL
                """)
            .HasDatabaseName("UX_Deliveries_CarryingDrone");
    }
}