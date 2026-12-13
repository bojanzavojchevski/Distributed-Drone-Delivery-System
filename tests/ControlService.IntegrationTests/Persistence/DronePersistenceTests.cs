using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace ControlService.IntegrationTests.Persistence;

[Collection("PostgreSQL")]
public class DronePersistenceTests
{
    private readonly PostgreSqlFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public DronePersistenceTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveDrone_ShouldPersistAllProperties()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Drones
            .SingleAsync(d => d.Id == drone.Id);

        Assert.Equal(drone.Id, result.Id);
        Assert.Equal(DroneAvailabilityStatus.Available,
            result.AvailabilityStatus);
        Assert.Equal(Now, result.LastReadyAt);
        Assert.Null(result.LastFreshTelemetryAt);
    }

    [Fact]
    public async Task UpdateDrone_ShouldPersistAvailabilityStatus()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            await context.SaveChangesAsync();
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.Drones
                .SingleAsync(d => d.Id == drone.Id);

            existing.Reserve();

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Drones
            .SingleAsync(d => d.Id == drone.Id);

        Assert.Equal(DroneAvailabilityStatus.Reserved,
            result.AvailabilityStatus);
    }

    [Fact]
    public async Task UpdateDrone_ShouldPersistTelemetryTimestamp()
    {
        var drone = new Drone(Guid.NewGuid(), Now);
        var telemetryAt = Now.AddSeconds(5);

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            await context.SaveChangesAsync();

            drone.RecordFreshTelemetry(telemetryAt);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.Drones
            .SingleAsync(d => d.Id == drone.Id);

        Assert.Equal(telemetryAt, result.LastFreshTelemetryAt);
    }
}