using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Drones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AvailabilityStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LastReadyAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastFreshTelemetryAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drones", x => x.Id);
                    table.CheckConstraint("CK_Drones_AvailabilityStatus", "\"AvailabilityStatus\" IN (\r\n    'Available',\r\n    'Reserved',\r\n    'Busy',\r\n    'Returning',\r\n    'Charging',\r\n    'SuspectedOffline',\r\n    'RecoveryRequired'\r\n)");
                });

            migrationBuilder.CreateTable(
                name: "Deliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AssignmentNumber = table.Column<int>(type: "integer", nullable: false),
                    PackageState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CarryingDroneId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DestinationX = table.Column<int>(type: "integer", nullable: false),
                    DestinationY = table.Column<int>(type: "integer", nullable: false),
                    PackageX = table.Column<int>(type: "integer", nullable: true),
                    PackageY = table.Column<int>(type: "integer", nullable: true),
                    PickupX = table.Column<int>(type: "integer", nullable: false),
                    PickupY = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Deliveries", x => x.Id);
                    table.CheckConstraint("CK_Deliveries_AssignmentNumber", "\"AssignmentNumber\" >= 0");
                    table.CheckConstraint("CK_Deliveries_DestinationPosition", "\"DestinationX\" BETWEEN 0 AND 9\r\nAND \"DestinationY\" BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_Deliveries_DifferentPositions", "\"PickupX\" <> \"DestinationX\"\r\nOR \"PickupY\" <> \"DestinationY\"");
                    table.CheckConstraint("CK_Deliveries_PackageCustody", "(\r\n    \"PackageState\" = 'AtLocation'\r\n    AND \"PackageX\" IS NOT NULL\r\n    AND \"PackageY\" IS NOT NULL\r\n    AND \"CarryingDroneId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"PackageState\" = 'OnDrone'\r\n    AND \"PackageX\" IS NULL\r\n    AND \"PackageY\" IS NULL\r\n    AND \"CarryingDroneId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"PackageState\" = 'Unknown'\r\n    AND \"PackageX\" IS NULL\r\n    AND \"PackageY\" IS NULL\r\n    AND \"CarryingDroneId\" IS NULL\r\n)");
                    table.CheckConstraint("CK_Deliveries_PackagePosition", "(\r\n    \"PackageX\" IS NULL\r\n    AND \"PackageY\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"PackageX\" IS NOT NULL\r\n    AND \"PackageY\" IS NOT NULL\r\n    AND \"PackageX\" BETWEEN 0 AND 9\r\n    AND \"PackageY\" BETWEEN 0 AND 9\r\n)");
                    table.CheckConstraint("CK_Deliveries_PickupPosition", "\"PickupX\" BETWEEN 0 AND 9\r\nAND \"PickupY\" BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_Deliveries_Status", "\"Status\" IN (\r\n    'Pending',\r\n    'Assigned',\r\n    'PickedUp',\r\n    'InTransit',\r\n    'Delivered',\r\n    'AtTransferPoint',\r\n    'RecoveryRequired',\r\n    'Failed'\r\n)");
                    table.CheckConstraint("CK_Deliveries_Timestamps", "\"UpdatedAt\" >= \"CreatedAt\"");
                    table.ForeignKey(
                        name: "FK_Deliveries_Drones_CarryingDroneId",
                        column: x => x.CarryingDroneId,
                        principalTable: "Drones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DroneTelemetries",
                columns: table => new
                {
                    DroneId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatteryPercentage = table.Column<int>(type: "integer", nullable: false),
                    ReportedStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CurrentAssignmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    TelemetryNumber = table.Column<long>(type: "bigint", nullable: false),
                    MeasuredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    X = table.Column<int>(type: "integer", nullable: false),
                    Y = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DroneTelemetries", x => x.DroneId);
                    table.CheckConstraint("CK_DroneTelemetries_BatteryPercentage", "\"BatteryPercentage\" BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_DroneTelemetries_Position", "\"X\" BETWEEN 0 AND 9\r\nAND \"Y\" BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_DroneTelemetries_ReportedStatus", "\"ReportedStatus\" IN (\r\n    'Idle',\r\n    'ToPickup',\r\n    'ToDestination',\r\n    'Returning',\r\n    'Charging',\r\n    'Stopped',\r\n    'Error'\r\n)");
                    table.CheckConstraint("CK_DroneTelemetries_TelemetryNumber", "\"TelemetryNumber\" > 0");
                    table.ForeignKey(
                        name: "FK_DroneTelemetries_Drones_DroneId",
                        column: x => x.DroneId,
                        principalTable: "Drones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DroneId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentNumber = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LastProcessedEventNumber = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DestinationX = table.Column<int>(type: "integer", nullable: false),
                    DestinationY = table.Column<int>(type: "integer", nullable: false),
                    PickupX = table.Column<int>(type: "integer", nullable: false),
                    PickupY = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryAssignments", x => x.Id);
                    table.CheckConstraint("CK_DeliveryAssignments_AssignmentNumber", "\"AssignmentNumber\" >= 1");
                    table.CheckConstraint("CK_DeliveryAssignments_DestinationPosition", "\"DestinationX\" BETWEEN 0 AND 9\r\nAND \"DestinationY\" BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_DeliveryAssignments_EventNumber", "\"LastProcessedEventNumber\" >= 0");
                    table.CheckConstraint("CK_DeliveryAssignments_FinishedAt", "(\r\n    \"Status\" IN (\r\n        'Completed',\r\n        'Released',\r\n        'Rejected'\r\n    )\r\n    AND \"FinishedAt\" IS NOT NULL\r\n    AND \"FinishedAt\" >= \"CreatedAt\"\r\n)\r\nOR\r\n(\r\n    \"Status\" IN (\r\n        'Reserved',\r\n        'Accepted',\r\n        'Active',\r\n        'Uncertain'\r\n    )\r\n    AND \"FinishedAt\" IS NULL\r\n)");
                    table.CheckConstraint("CK_DeliveryAssignments_PickupPosition", "\"PickupX\" BETWEEN 0 AND 9\r\nAND \"PickupY\" BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_DeliveryAssignments_Status", "\"Status\" IN (\r\n    'Reserved',\r\n    'Accepted',\r\n    'Active',\r\n    'Completed',\r\n    'Released',\r\n    'Rejected',\r\n    'Uncertain'\r\n)");
                    table.ForeignKey(
                        name: "FK_DeliveryAssignments_Deliveries_DeliveryId",
                        column: x => x.DeliveryId,
                        principalTable: "Deliveries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeliveryAssignments_Drones_DroneId",
                        column: x => x.DroneId,
                        principalTable: "Drones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_Status_CreatedAt",
                table: "Deliveries",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_Deliveries_CarryingDrone",
                table: "Deliveries",
                column: "CarryingDroneId",
                unique: true,
                filter: "\"CarryingDroneId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_DeliveryAssignments_ActiveDelivery",
                table: "DeliveryAssignments",
                column: "DeliveryId",
                unique: true,
                filter: "\"Status\" IN (\r\n    'Reserved',\r\n    'Accepted',\r\n    'Active',\r\n    'Uncertain'\r\n)");

            migrationBuilder.CreateIndex(
                name: "UX_DeliveryAssignments_ActiveDrone",
                table: "DeliveryAssignments",
                column: "DroneId",
                unique: true,
                filter: "\"Status\" IN (\r\n    'Reserved',\r\n    'Accepted',\r\n    'Active',\r\n    'Uncertain'\r\n)");

            migrationBuilder.CreateIndex(
                name: "UX_DeliveryAssignments_Generation",
                table: "DeliveryAssignments",
                columns: new[] { "DeliveryId", "AssignmentNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Drones_AvailabilityStatus",
                table: "Drones",
                column: "AvailabilityStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Drones_LastFreshTelemetryAt",
                table: "Drones",
                column: "LastFreshTelemetryAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliveryAssignments");

            migrationBuilder.DropTable(
                name: "DroneTelemetries");

            migrationBuilder.DropTable(
                name: "Deliveries");

            migrationBuilder.DropTable(
                name: "Drones");
        }
    }
}
