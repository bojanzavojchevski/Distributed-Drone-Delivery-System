using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace ControlService.IntegrationTests.Persistence;

[Collection("PostgreSQL")]
public class DeliveryAssignmentPersistenceTests
{
    private readonly PostgreSqlFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public DeliveryAssignmentPersistenceTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveAssignment_ShouldPersistAllProperties()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(1, 2),
            new Position(7, 8),
            Now);

        delivery.Assign(Now);

        var assignment = new DeliveryAssignment(
            Guid.NewGuid(),
            delivery.Id,
            drone.Id,
            delivery.AssignmentNumber,
            delivery.Pickup,
            delivery.Destination,
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(assignment);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.DeliveryAssignments
            .SingleAsync(a => a.Id == assignment.Id);

        Assert.Equal(assignment.Id, result.Id);
        Assert.Equal(delivery.Id, result.DeliveryId);
        Assert.Equal(drone.Id, result.DroneId);
        Assert.Equal(1, result.AssignmentNumber);
        Assert.Equal(delivery.Pickup, result.Pickup);
        Assert.Equal(delivery.Destination, result.Destination);
        Assert.Equal(AssignmentStatus.Reserved, result.Status);
        Assert.Equal(0L, result.LastProcessedEventNumber);
        Assert.Equal(Now, result.CreatedAt);
        Assert.Null(result.FinishedAt);
    }

    [Fact]
    public async Task ProcessEvents_ShouldPersistEventNumber()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(1, 1),
            new Position(6, 6),
            Now);

        delivery.Assign(Now);

        var assignment = new DeliveryAssignment(
            Guid.NewGuid(),
            delivery.Id,
            drone.Id,
            delivery.AssignmentNumber,
            delivery.Pickup,
            delivery.Destination,
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(assignment);

            await context.SaveChangesAsync();
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.DeliveryAssignments
                .SingleAsync(a => a.Id == assignment.Id);

            existing.Accept();
            existing.RecordProcessedEvent(1);

            existing.Activate();
            existing.RecordProcessedEvent(2);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.DeliveryAssignments
            .SingleAsync(a => a.Id == assignment.Id);

        Assert.Equal(AssignmentStatus.Active, result.Status);
        Assert.Equal(2L, result.LastProcessedEventNumber);
        Assert.True(result.IsEventAlreadyProcessed(1));
        Assert.True(result.IsEventAlreadyProcessed(2));
        Assert.False(result.IsEventAlreadyProcessed(3));
    }

    [Fact]
    public async Task CompleteAssignment_ShouldPersistFinishedAt()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(0, 0),
            new Position(5, 5),
            Now);

        delivery.Assign(Now);

        var assignment = new DeliveryAssignment(
            Guid.NewGuid(),
            delivery.Id,
            drone.Id,
            delivery.AssignmentNumber,
            delivery.Pickup,
            delivery.Destination,
            Now);

        assignment.Accept();
        assignment.Activate();

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);
            context.DeliveryAssignments.Add(assignment);

            await context.SaveChangesAsync();
        }

        var finishedAt = Now.AddMinutes(1);

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.DeliveryAssignments
                .SingleAsync(a => a.Id == assignment.Id);

            existing.Complete(finishedAt);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.DeliveryAssignments
            .SingleAsync(a => a.Id == assignment.Id);

        Assert.Equal(AssignmentStatus.Completed, result.Status);
        Assert.Equal(finishedAt, result.FinishedAt);
    }
}