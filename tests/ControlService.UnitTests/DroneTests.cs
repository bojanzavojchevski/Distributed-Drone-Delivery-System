using ControlService.Domain.Entities;
using ControlService.Domain.Enums;

namespace ControlService.UnitTests;

public class DroneTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static Drone CreateDrone()
    {
        return new Drone(Guid.NewGuid(), Now);
    }

    [Fact]
    public void Constructor_ShouldInitializeAvailableDrone()
    {
        var id = Guid.NewGuid();

        var drone = new Drone(id, Now);

        Assert.Equal(id, drone.Id);
        Assert.Equal(DroneAvailabilityStatus.Available,
            drone.AvailabilityStatus);
        Assert.Equal(Now, drone.LastReadyAt);
        Assert.Null(drone.LastFreshTelemetryAt);
    }

    [Fact]
    public void Constructor_WithEmptyId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new Drone(Guid.Empty, Now));
    }

    [Fact]
    public void Drone_ShouldCompleteNormalOperationalLifecycle()
    {
        var drone = CreateDrone();

        drone.Reserve();
        Assert.Equal(DroneAvailabilityStatus.Reserved,
            drone.AvailabilityStatus);

        drone.MarkBusy();
        Assert.Equal(DroneAvailabilityStatus.Busy,
            drone.AvailabilityStatus);

        drone.MarkReturning();
        Assert.Equal(DroneAvailabilityStatus.Returning,
            drone.AvailabilityStatus);

        drone.MarkCharging();
        Assert.Equal(DroneAvailabilityStatus.Charging,
            drone.AvailabilityStatus);

        drone.CompleteCharging();
        Assert.Equal(DroneAvailabilityStatus.Available,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void ReleaseReservation_ShouldMakeDroneAvailable()
    {
        var drone = CreateDrone();
        drone.Reserve();

        drone.ReleaseReservation();

        Assert.Equal(DroneAvailabilityStatus.Available,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void Reserve_WhenAlreadyReserved_ShouldThrowException()
    {
        var drone = CreateDrone();
        drone.Reserve();

        Assert.Throws<InvalidOperationException>(
            () => drone.Reserve());

        Assert.Equal(DroneAvailabilityStatus.Reserved,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void MarkBusy_WhenNotReserved_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.MarkBusy());
    }

    [Fact]
    public void MarkCharging_WhenNotReturning_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.MarkCharging());
    }

    [Fact]
    public void MarkReturning_WhenAvailable_ShouldSucceed()
    {
        var drone = CreateDrone();

        drone.MarkReturning();

        Assert.Equal(DroneAvailabilityStatus.Returning,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void ReleaseReservation_WhenNotReserved_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.ReleaseReservation());
    }

    [Fact]
    public void CompleteCharging_WhenNotCharging_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.CompleteCharging());
    }

    [Theory]
    [InlineData(DroneAvailabilityStatus.Available)]
    [InlineData(DroneAvailabilityStatus.Busy)]
    public void RestoreOperationalStatus_ShouldRestoreDrone(
        DroneAvailabilityStatus status)
    {
        var drone = CreateDrone();
        drone.MarkSuspectedOffline();

        drone.RestoreOperationalStatus(status);

        Assert.Equal(status, drone.AvailabilityStatus);
    }

    [Fact]
    public void MarkRecoveryRequired_ShouldPreventOfflineTransition()
    {
        var drone = CreateDrone();
        drone.MarkRecoveryRequired();

        Assert.Throws<InvalidOperationException>(
            () => drone.MarkSuspectedOffline());

        Assert.Equal(DroneAvailabilityStatus.RecoveryRequired,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void RecordReady_ShouldIgnoreOlderTimestampAndPreserveStatus()
    {
        var drone = CreateDrone();
        drone.Reserve();

        drone.RecordReady(Now.AddSeconds(10));
        drone.RecordReady(Now.AddSeconds(5));

        Assert.Equal(Now.AddSeconds(10), drone.LastReadyAt);
        Assert.Equal(DroneAvailabilityStatus.Reserved,
            drone.AvailabilityStatus);
    }

    [Fact]
    public void RecordFreshTelemetry_ShouldIgnoreOlderTimestamp()
    {
        var drone = CreateDrone();

        drone.RecordFreshTelemetry(Now.AddSeconds(10));
        drone.RecordFreshTelemetry(Now.AddSeconds(5));

        Assert.Equal(Now.AddSeconds(10),
            drone.LastFreshTelemetryAt);
    }

    [Fact]
    public void RestoreOperationalStatus_WhenNotRecovering_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.RestoreOperationalStatus(
                DroneAvailabilityStatus.Busy));
    }

    [Theory]
    [InlineData(DroneAvailabilityStatus.SuspectedOffline)]
    [InlineData(DroneAvailabilityStatus.RecoveryRequired)]
    [InlineData((DroneAvailabilityStatus)999)]
    public void RestoreOperationalStatus_WithInvalidStatus_ShouldThrowException(
        DroneAvailabilityStatus status)
    {
        var drone = CreateDrone();
        drone.MarkRecoveryRequired();

        Assert.Throws<ArgumentException>(
            () => drone.RestoreOperationalStatus(status));

        Assert.Equal(DroneAvailabilityStatus.RecoveryRequired,
            drone.AvailabilityStatus);
    }
}