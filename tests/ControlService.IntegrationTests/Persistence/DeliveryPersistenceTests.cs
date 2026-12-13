using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace ControlService.IntegrationTests.Persistence;

[Collection("PostgreSQL")]
public class DeliveryPersistenceTests
{
    private readonly PostgreSqlFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public DeliveryPersistenceTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveDelivery_ShouldPersistAllProperties()
    {
        var pickup = new Position(2, 3);
        var destination = new Position(8, 7);

        var delivery = new Delivery(
            Guid.NewGuid(),
            pickup,
            destination,
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Deliveries
            .SingleAsync(d => d.Id == delivery.Id);

        Assert.Equal(delivery.Id, result.Id);
        Assert.Equal(pickup, result.Pickup);
        Assert.Equal(destination, result.Destination);
        Assert.Equal(DeliveryStatus.Pending, result.Status);
        Assert.Equal(0, result.AssignmentNumber);
        Assert.Equal(PackageState.AtLocation, result.PackageState);
        Assert.Equal<Position?>(pickup, result.PackagePosition);
        Assert.Null(result.CarryingDroneId);
        Assert.Equal(Now, result.CreatedAt);
        Assert.Equal(Now, result.UpdatedAt);
    }

    [Fact]
    public async Task PackagePickup_ShouldPersistNullPackagePosition()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(2, 3),
            new Position(8, 7),
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);

            await context.SaveChangesAsync();
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.Deliveries
                .SingleAsync(d => d.Id == delivery.Id);

            existing.Assign(Now.AddSeconds(1));

            existing.ConfirmPackagePickup(
                drone.Id,
                existing.Pickup,
                Now.AddSeconds(2));

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Deliveries
            .SingleAsync(d => d.Id == delivery.Id);

        Assert.Equal(DeliveryStatus.PickedUp, result.Status);
        Assert.Equal(PackageState.OnDrone, result.PackageState);
        Assert.Equal<Guid?>(drone.Id, result.CarryingDroneId);
        Assert.Null(result.PackagePosition);
        Assert.Equal(1, result.AssignmentNumber);
    }

    [Fact]
    public async Task CompleteDelivery_ShouldRestorePackagePosition()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var destination = new Position(8, 7);

        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(2, 3),
            destination,
            Now);

        delivery.Assign(Now.AddSeconds(1));

        delivery.ConfirmPackagePickup(
            drone.Id,
            delivery.Pickup,
            Now.AddSeconds(2));

        delivery.MarkInTransit(
            drone.Id,
            Now.AddSeconds(3));

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.Deliveries.Add(delivery);

            await context.SaveChangesAsync();
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.Deliveries
                .SingleAsync(d => d.Id == delivery.Id);

            existing.ConfirmDelivery(
                drone.Id,
                destination,
                Now.AddSeconds(10));

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Deliveries
            .SingleAsync(d => d.Id == delivery.Id);

        Assert.Equal(DeliveryStatus.Delivered, result.Status);
        Assert.Equal(PackageState.AtLocation, result.PackageState);
        Assert.Equal<Position?>(destination, result.PackagePosition);
        Assert.Null(result.CarryingDroneId);
        Assert.Equal(Now.AddSeconds(10), result.UpdatedAt);
    }

    [Fact]
    public async Task QueryDeliveryByPickupPosition_ShouldReturnDelivery()
    {
        var delivery = new Delivery(
            Guid.NewGuid(),
            new Position(4, 6),
            new Position(9, 9),
            Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Deliveries
            .AsNoTracking()
            .SingleAsync(d =>
                d.Id == delivery.Id &&
                d.Pickup.X == 4 &&
                d.Pickup.Y == 6);

        Assert.Equal(delivery.Id, result.Id);
        Assert.Equal(new Position(4, 6), result.Pickup);
    }
}