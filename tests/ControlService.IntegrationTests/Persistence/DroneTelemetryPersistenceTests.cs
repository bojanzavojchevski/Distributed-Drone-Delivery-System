using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;
using ControlService.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace ControlService.IntegrationTests.Persistence;

[Collection("PostgreSQL")]
public class DroneTelemetryPersistenceTests
{
    private readonly PostgreSqlFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public DroneTelemetryPersistenceTests(
        PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveTelemetry_ShouldPersistAllProperties()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var telemetry = new DroneTelemetry(
            drone.Id,
            new Position(3, 4),
            85,
            DroneReportedStatus.Idle,
            null,
            1,
            Now,
            Now.AddSeconds(1));

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.DroneTelemetries.Add(telemetry);

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.DroneTelemetries
            .SingleAsync(t => t.DroneId == drone.Id);

        Assert.Equal(drone.Id, result.DroneId);
        Assert.Equal(new Position(3, 4), result.Position);
        Assert.Equal(85, result.BatteryPercentage);
        Assert.Equal(DroneReportedStatus.Idle, result.ReportedStatus);
        Assert.Null(result.CurrentAssignmentId);
        Assert.Equal(1L, result.TelemetryNumber);
        Assert.Equal(Now, result.MeasuredAt);
        Assert.Equal(Now.AddSeconds(1), result.ReceivedAt);
    }

    [Fact]
    public async Task UpdateTelemetry_ShouldPersistLatestSnapshot()
    {
        var drone = new Drone(Guid.NewGuid(), Now);

        var telemetry = new DroneTelemetry(
            drone.Id,
            new Position(3, 4),
            85,
            DroneReportedStatus.Idle,
            null,
            1,
            Now,
            Now.AddSeconds(1));

        await using (var context = _fixture.CreateDbContext())
        {
            context.Drones.Add(drone);
            context.DroneTelemetries.Add(telemetry);

            await context.SaveChangesAsync();
        }

        var assignmentId = Guid.NewGuid();

        await using (var context = _fixture.CreateDbContext())
        {
            var existing = await context.DroneTelemetries
                .SingleAsync(t => t.DroneId == drone.Id);

            existing.Update(
                new Position(4, 4),
                83,
                DroneReportedStatus.ToPickup,
                assignmentId,
                2,
                Now.AddSeconds(2),
                Now.AddSeconds(3));

            await context.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateDbContext();

        var result = await readContext.DroneTelemetries
            .SingleAsync(t => t.DroneId == drone.Id);

        Assert.Equal(new Position(4, 4), result.Position);
        Assert.Equal(83, result.BatteryPercentage);
        Assert.Equal(DroneReportedStatus.ToPickup,
            result.ReportedStatus);
        Assert.Equal<Guid?>(assignmentId, result.CurrentAssignmentId);
        Assert.Equal(2L, result.TelemetryNumber);
        Assert.Equal(Now.AddSeconds(2), result.MeasuredAt);
        Assert.Equal(Now.AddSeconds(3), result.ReceivedAt);

        var count = await readContext.DroneTelemetries
            .CountAsync(t => t.DroneId == drone.Id);

        Assert.Equal(1, count);
    }
}