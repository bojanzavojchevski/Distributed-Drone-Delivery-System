using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ControlService.IntegrationTests.Persistence;

[Collection("PostgreSQL")]
public class DatabaseConstraintTests
{
    private readonly PostgreSqlFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public DatabaseConstraintTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task DuplicateActiveDroneAssignment_ShouldBeRejected()
    {
        var drone = CreateDrone();
        var firstDelivery = CreateDelivery();
        var secondDelivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            firstDelivery, drone);

        var secondAssignment = CreateAssignment(
            secondDelivery, drone);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);

            context.Deliveries.AddRange(
                firstDelivery, secondDelivery);

            context.DeliveryAssignments.Add(firstAssignment);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.DeliveryAssignments.Add(secondAssignment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.UniqueViolation,
            "UX_DeliveryAssignments_ActiveDrone");
    }

    [Fact]
    public async Task DuplicateActiveDeliveryAssignment_ShouldBeRejected()
    {
        var firstDrone = CreateDrone();
        var secondDrone = CreateDrone();
        var delivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            delivery, firstDrone, 1);

        var secondAssignment = CreateAssignment(
            delivery, secondDrone, 2);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.AddRange(firstDrone, secondDrone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(firstAssignment);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.DeliveryAssignments.Add(secondAssignment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.UniqueViolation,
            "UX_DeliveryAssignments_ActiveDelivery");
    }

    [Fact]
    public async Task DuplicateAssignmentGeneration_ShouldBeRejected()
    {
        var firstDrone = CreateDrone();
        var secondDrone = CreateDrone();
        var delivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            delivery, firstDrone, 1);

        firstAssignment.Release(Now.AddSeconds(1));

        var secondAssignment = CreateAssignment(
            delivery, secondDrone, 1);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.AddRange(firstDrone, secondDrone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(firstAssignment);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.DeliveryAssignments.Add(secondAssignment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.UniqueViolation,
            "UX_DeliveryAssignments_Generation");
    }

    [Fact]
    public async Task ReleasedAssignment_ShouldAllowNewAssignment()
    {
        var drone = CreateDrone();
        var delivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            delivery, drone, 1);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(firstAssignment);

            await context.SaveChangesAsync();
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.DeliveryAssignments
                .SingleAsync(a => a.Id == firstAssignment.Id);

            existing.Release(Now.AddSeconds(1));

            await context.SaveChangesAsync();
        }

        var secondAssignment = CreateAssignment(
            delivery, drone, 2);

        await using (var context = _fixture.CreateDbContext())
        {
            context.DeliveryAssignments.Add(secondAssignment);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var assignments = await readContext.DeliveryAssignments
            .Where(a => a.DeliveryId == delivery.Id)
            .OrderBy(a => a.AssignmentNumber)
            .ToListAsync();

        Assert.Equal(2, assignments.Count);
        Assert.Equal(AssignmentStatus.Released, assignments[0].Status);
        Assert.Equal(AssignmentStatus.Reserved, assignments[1].Status);
    }

    [Fact]
    public async Task UncertainAssignment_ShouldBlockReassignment()
    {
        var firstDrone = CreateDrone();
        var secondDrone = CreateDrone();
        var delivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            delivery, firstDrone, 1);

        firstAssignment.MarkUncertain();

        var secondAssignment = CreateAssignment(
            delivery, secondDrone, 2);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.AddRange(firstDrone, secondDrone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(firstAssignment);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.DeliveryAssignments.Add(secondAssignment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.UniqueViolation,
            "UX_DeliveryAssignments_ActiveDelivery");
    }

    [Fact]
    public async Task AssignmentWithUnknownDrone_ShouldBeRejected()
    {
        var delivery = CreateDelivery();

        await using (var context = _fixture.CreateDbContext())
        {
            context.Deliveries.Add(delivery);

            await context.SaveChangesAsync();
        }

        var assignment = new DeliveryAssignment(
            Guid.NewGuid(),
            delivery.Id,
            Guid.NewGuid(),
            1,
            delivery.Pickup,
            delivery.Destination,
            Now);

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.DeliveryAssignments.Add(assignment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.ForeignKeyViolation,
            "FK_DeliveryAssignments_Drones_DroneId");
    }

    [Fact]
    public async Task InvalidBatteryPercentage_ShouldBeRejected()
    {
        var drone = CreateDrone();

        var telemetry = new DroneTelemetry(
            drone.Id,
            new Position(3, 3),
            80,
            DroneReportedStatus.Idle,
            null,
            1,
            Now,
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.DroneTelemetries.Add(telemetry);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => writeContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE "DroneTelemetries"
                SET "BatteryPercentage" = 150
                WHERE "DroneId" = {drone.Id}
                """));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);

        Assert.Equal(
            "CK_DroneTelemetries_BatteryPercentage",
            exception.ConstraintName);
    }

    [Fact]
    public async Task InvalidPackageCustody_ShouldBeRejected()
    {
        var delivery = CreateDelivery();

        await using (var context = _fixture.CreateDbContext())
        {
            context.Deliveries.Add(delivery);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => writeContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE "Deliveries"
                SET "PackageState" = 'OnDrone'
                WHERE "Id" = {delivery.Id}
                """));

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            exception.SqlState);

        Assert.Equal(
            "CK_Deliveries_PackageCustody",
            exception.ConstraintName);
    }

    [Fact]
    public async Task TwoDeliveriesOnSameDrone_ShouldBeRejected()
    {
        var drone = CreateDrone();

        var firstDelivery = CreateDelivery();
        var secondDelivery = CreateDelivery();

        firstDelivery.Assign(Now);
        firstDelivery.ConfirmPackagePickup(
            drone.Id,
            firstDelivery.Pickup,
            Now.AddSeconds(1));

        secondDelivery.Assign(Now);
        secondDelivery.ConfirmPackagePickup(
            drone.Id,
            secondDelivery.Pickup,
            Now.AddSeconds(1));

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(firstDelivery);

            await context.SaveChangesAsync();
        }

        await using var writeContext = _fixture.CreateDbContext();

        writeContext.Deliveries.Add(secondDelivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => writeContext.SaveChangesAsync());

        AssertPostgresError(
            exception,
            PostgresErrorCodes.UniqueViolation,
            "UX_Deliveries_CarryingDrone");
    }

    [Fact]
    public async Task ConcurrentAssignments_ShouldAllowOnlyOne()
    {
        var drone = CreateDrone();

        var firstDelivery = CreateDelivery();
        var secondDelivery = CreateDelivery();

        var firstAssignment = CreateAssignment(
            firstDelivery, drone);

        var secondAssignment = CreateAssignment(
            secondDelivery, drone);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);

            context.Deliveries.AddRange(
                firstDelivery,
                secondDelivery);

            await context.SaveChangesAsync();
        }

        var start = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<bool> TrySaveAssignment(
            DeliveryAssignment assignment)
        {
            await using var context = _fixture.CreateDbContext();

            context.DeliveryAssignments.Add(assignment);

            await start.Task;

            try
            {
                await context.SaveChangesAsync();

                return true;
            }
            catch (DbUpdateException exception)
            {
                AssertPostgresError(
                    exception,
                    PostgresErrorCodes.UniqueViolation,
                    "UX_DeliveryAssignments_ActiveDrone");

                return false;
            }
        }

        var firstTask = TrySaveAssignment(firstAssignment);
        var secondTask = TrySaveAssignment(secondAssignment);

        start.SetResult(true);

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results.Where(result => result));
        Assert.Single(results.Where(result => !result));

        await using var readContext = _fixture.CreateDbContext();

        var count = await readContext.DeliveryAssignments
            .CountAsync(a => a.DroneId == drone.Id);

        Assert.Equal(1, count);
    }

    private static Drone CreateDrone()
    {
        return new Drone(Guid.NewGuid(), Now);
    }

    private static Delivery CreateDelivery()
    {
        return new Delivery(
            Guid.NewGuid(),
            new Position(1, 1),
            new Position(8, 8),
            Now);
    }

    private static DeliveryAssignment CreateAssignment(
        Delivery delivery,
        Drone drone,
        int assignmentNumber = 1)
    {
        return new DeliveryAssignment(
            Guid.NewGuid(),
            delivery.Id,
            drone.Id,
            assignmentNumber,
            delivery.Pickup,
            delivery.Destination,
            Now);
    }

    private static void AssertPostgresError(
        DbUpdateException exception,
        string expectedSqlState,
        string expectedConstraintName)
    {
        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            expectedSqlState,
            postgresException.SqlState);

        Assert.Equal(
            expectedConstraintName,
            postgresException.ConstraintName);
    }
}