using DroneWorker.Domain.Entities;
using DroneWorker.Domain.Enums;
using DroneWorker.Domain.ValueObjects;

namespace DroneWorker.UnitTests;

public class DroneStateTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static DroneState CreateDrone(int batteryPercentage = 100)
    {
        return new DroneState(
            Guid.NewGuid(),
            new Position(0, 0),
            batteryPercentage,
            Now);
    }

    private static DroneState CreateChargingDrone(int batteryPercentage)
    {
        var drone = CreateDrone(batteryPercentage);

        drone.StartReturning(Now);
        drone.StartCharging(new Position(0, 0), Now);

        return drone;
    }

    [Fact]
    public void Constructor_ShouldInitializeIdleDrone()
    {
        var drone = CreateDrone();

        Assert.NotEqual(Guid.Empty, drone.DroneId);
        Assert.Equal(new Position(0, 0), drone.Position);
        Assert.Equal(100, drone.BatteryPercentage);
        Assert.Equal(DroneStatus.Idle, drone.Status);
        Assert.Equal(0L, drone.TelemetryNumber);
        Assert.Equal(Now, drone.UpdatedAt);
    }

    [Fact]
    public void Constructor_WithEmptyId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new DroneState(
                Guid.Empty,
                new Position(0, 0),
                100,
                Now));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_WithInvalidBattery_ShouldThrowException(
        int batteryPercentage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateDrone(batteryPercentage));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void Constructor_WithValidBattery_ShouldSucceed(
        int batteryPercentage)
    {
        var drone = CreateDrone(batteryPercentage);

        Assert.Equal(batteryPercentage, drone.BatteryPercentage);
    }

    [Fact]
    public void StartMission_ShouldTransitionToPickup()
    {
        var drone = CreateDrone();

        drone.StartMission(Now.AddSeconds(1));

        Assert.Equal(DroneStatus.ToPickup, drone.Status);
        Assert.Equal(Now.AddSeconds(1), drone.UpdatedAt);
    }

    [Fact]
    public void StartMission_WhenNotIdle_ShouldThrowException()
    {
        var drone = CreateDrone();
        drone.StartMission(Now);

        Assert.Throws<InvalidOperationException>(
            () => drone.StartMission(Now));
    }

    [Fact]
    public void StartDelivery_ShouldTransitionToDestination()
    {
        var drone = CreateDrone();
        drone.StartMission(Now);

        drone.StartDelivery(Now);

        Assert.Equal(DroneStatus.ToDestination, drone.Status);
    }

    [Fact]
    public void StartDelivery_WhenNotInPickupPhase_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.StartDelivery(Now));
    }

    [Fact]
    public void MoveTowards_ShouldMoveOneCellAndConsumeBattery()
    {
        var drone = CreateDrone();
        drone.StartMission(Now);

        drone.MoveTowards(
            new Position(5, 0),
            Now.AddSeconds(1));

        Assert.Equal(new Position(1, 0), drone.Position);
        Assert.Equal(98, drone.BatteryPercentage);
        Assert.Equal(Now.AddSeconds(1), drone.UpdatedAt);
    }

    [Fact]
    public void MoveTowards_WhenAlreadyAtDestination_ShouldNotConsumeBattery()
    {
        var drone = CreateDrone();
        drone.StartMission(Now);

        drone.MoveTowards(new Position(0, 0), Now);

        Assert.Equal(new Position(0, 0), drone.Position);
        Assert.Equal(100, drone.BatteryPercentage);
    }

    [Fact]
    public void MoveTowards_WhenIdle_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.MoveTowards(new Position(5, 0), Now));

        Assert.Equal(new Position(0, 0), drone.Position);
        Assert.Equal(100, drone.BatteryPercentage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void MoveTowards_WithInsufficientBattery_ShouldThrowException(
        int batteryPercentage)
    {
        var drone = CreateDrone(batteryPercentage);
        drone.StartMission(Now);

        Assert.Throws<InvalidOperationException>(
            () => drone.MoveTowards(new Position(5, 0), Now));

        Assert.Equal(new Position(0, 0), drone.Position);
        Assert.Equal(batteryPercentage, drone.BatteryPercentage);
    }

    [Fact]
    public void MoveTowards_WithExactlyEnoughBattery_ShouldReachZero()
    {
        var drone = CreateDrone(2);
        drone.StartMission(Now);

        drone.MoveTowards(new Position(1, 0), Now);

        Assert.Equal(new Position(1, 0), drone.Position);
        Assert.Equal(0, drone.BatteryPercentage);
    }

    [Fact]
    public void MoveTowards_ShouldConsumeBatteryForEveryStep()
    {
        var drone = CreateDrone();
        drone.StartMission(Now);

        var destination = new Position(3, 4);

        for (int i = 0; i < 7; i++)
        {
            drone.MoveTowards(
                destination,
                Now.AddSeconds(i + 1));
        }

        Assert.Equal(destination, drone.Position);
        Assert.Equal(86, drone.BatteryPercentage);
    }

    [Fact]
    public void StartReturning_ShouldTransitionToReturning()
    {
        var drone = CreateDrone();

        drone.StartReturning(Now);

        Assert.Equal(DroneStatus.Returning, drone.Status);
    }

    [Fact]
    public void StartCharging_AtChargingStation_ShouldSucceed()
    {
        var drone = CreateDrone(50);
        drone.StartReturning(Now);

        drone.StartCharging(new Position(0, 0), Now);

        Assert.Equal(DroneStatus.Charging, drone.Status);
    }

    [Fact]
    public void StartCharging_AtWrongPosition_ShouldThrowException()
    {
        var drone = CreateDrone(50);
        drone.StartReturning(Now);

        Assert.Throws<InvalidOperationException>(
            () => drone.StartCharging(
                new Position(5, 5), Now));

        Assert.Equal(DroneStatus.Returning, drone.Status);
    }

    [Fact]
    public void StartCharging_WhenNotReturning_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.StartCharging(
                new Position(0, 0), Now));
    }

    [Fact]
    public void Charge_ShouldIncreaseBatteryByFive()
    {
        var drone = CreateChargingDrone(50);

        drone.Charge(Now.AddSeconds(1));

        Assert.Equal(55, drone.BatteryPercentage);
    }

    [Theory]
    [InlineData(96)]
    [InlineData(98)]
    [InlineData(100)]
    public void Charge_ShouldNotExceedMaximumBattery(
        int batteryPercentage)
    {
        var drone = CreateChargingDrone(batteryPercentage);

        drone.Charge(Now);

        Assert.Equal(100, drone.BatteryPercentage);
    }

    [Fact]
    public void Charge_WhenNotCharging_ShouldThrowException()
    {
        var drone = CreateDrone(50);

        Assert.Throws<InvalidOperationException>(
            () => drone.Charge(Now));
    }

    [Fact]
    public void CompleteCharging_WhenFullyCharged_ShouldBecomeIdle()
    {
        var drone = CreateChargingDrone(95);
        drone.Charge(Now);

        drone.CompleteCharging(Now);

        Assert.Equal(DroneStatus.Idle, drone.Status);
        Assert.Equal(100, drone.BatteryPercentage);
    }

    [Fact]
    public void CompleteCharging_WhenNotFullyCharged_ShouldThrowException()
    {
        var drone = CreateChargingDrone(90);

        Assert.Throws<InvalidOperationException>(
            () => drone.CompleteCharging(Now));

        Assert.Equal(DroneStatus.Charging, drone.Status);
    }

    [Fact]
    public void Stop_ShouldPreservePositionAndBattery()
    {
        var drone = CreateDrone(80);
        drone.StartMission(Now);

        drone.Stop(Now);

        Assert.Equal(DroneStatus.Stopped, drone.Status);
        Assert.Equal(new Position(0, 0), drone.Position);
        Assert.Equal(80, drone.BatteryPercentage);
    }

    [Fact]
    public void MoveTowards_WhenStopped_ShouldThrowException()
    {
        var drone = CreateDrone();
        drone.Stop(Now);

        Assert.Throws<InvalidOperationException>(
            () => drone.MoveTowards(
                new Position(5, 0), Now));
    }

    [Fact]
    public void MarkError_ShouldTransitionToError()
    {
        var drone = CreateDrone();

        drone.MarkError(Now);

        Assert.Equal(DroneStatus.Error, drone.Status);
    }

    [Fact]
    public void Stop_WhenInErrorState_ShouldThrowException()
    {
        var drone = CreateDrone();
        drone.MarkError(Now);

        Assert.Throws<InvalidOperationException>(
            () => drone.Stop(Now));

        Assert.Equal(DroneStatus.Error, drone.Status);
    }

    [Theory]
    [InlineData(DroneStatus.Idle)]
    [InlineData(DroneStatus.ToPickup)]
    [InlineData(DroneStatus.ToDestination)]
    [InlineData(DroneStatus.Returning)]
    [InlineData(DroneStatus.Charging)]
    public void RestoreOperationalStatus_ShouldRestoreStoppedDrone(
        DroneStatus status)
    {
        var drone = CreateDrone();
        drone.Stop(Now);

        drone.RestoreOperationalStatus(status, Now);

        Assert.Equal(status, drone.Status);
    }

    [Theory]
    [InlineData(DroneStatus.Stopped)]
    [InlineData(DroneStatus.Error)]
    [InlineData((DroneStatus)999)]
    public void RestoreOperationalStatus_WithInvalidStatus_ShouldThrowException(
        DroneStatus status)
    {
        var drone = CreateDrone();
        drone.MarkError(Now);

        Assert.Throws<ArgumentException>(
            () => drone.RestoreOperationalStatus(status, Now));

        Assert.Equal(DroneStatus.Error, drone.Status);
    }

    [Fact]
    public void RestoreOperationalStatus_WhenNotRecovering_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<InvalidOperationException>(
            () => drone.RestoreOperationalStatus(
                DroneStatus.ToPickup, Now));
    }

    [Fact]
    public void InjectLowBattery_ShouldReduceBattery()
    {
        var drone = CreateDrone(80);

        drone.InjectLowBattery(10, Now);

        Assert.Equal(10, drone.BatteryPercentage);
    }

    [Fact]
    public void InjectLowBattery_ShouldNotIncreaseBattery()
    {
        var drone = CreateDrone(50);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => drone.InjectLowBattery(80, Now));

        Assert.Equal(50, drone.BatteryPercentage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void InjectLowBattery_WithInvalidPercentage_ShouldThrowException(
        int batteryPercentage)
    {
        var drone = CreateDrone();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => drone.InjectLowBattery(
                batteryPercentage, Now));

        Assert.Equal(100, drone.BatteryPercentage);
    }

    [Fact]
    public void IncrementTelemetryNumber_ShouldIncreaseSequentially()
    {
        var drone = CreateDrone();

        Assert.Equal(1L,
            drone.IncrementTelemetryNumber(Now));

        Assert.Equal(2L,
            drone.IncrementTelemetryNumber(Now.AddSeconds(1)));

        Assert.Equal(3L,
            drone.IncrementTelemetryNumber(Now.AddSeconds(2)));

        Assert.Equal(3L, drone.TelemetryNumber);
        Assert.Equal(Now.AddSeconds(2), drone.UpdatedAt);
    }

    [Fact]
    public void StartMission_WithOlderTimestamp_ShouldThrowException()
    {
        var drone = CreateDrone();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => drone.StartMission(Now.AddSeconds(-1)));

        Assert.Equal(DroneStatus.Idle, drone.Status);
        Assert.Equal(Now, drone.UpdatedAt);
    }

    [Fact]
    public void Drone_ShouldCompleteNormalOperationalLifecycle()
    {
        var drone = CreateDrone();

        drone.StartMission(Now);
        drone.MoveTowards(new Position(1, 0), Now);

        drone.StartDelivery(Now);
        drone.MoveTowards(new Position(2, 0), Now);

        drone.StartReturning(Now);
        drone.MoveTowards(new Position(1, 0), Now);
        drone.MoveTowards(new Position(0, 0), Now);

        Assert.Equal(92, drone.BatteryPercentage);

        drone.StartCharging(new Position(0, 0), Now);

        drone.Charge(Now.AddSeconds(1));
        drone.Charge(Now.AddSeconds(2));

        drone.CompleteCharging(Now.AddSeconds(2));

        Assert.Equal(DroneStatus.Idle, drone.Status);
        Assert.Equal(100, drone.BatteryPercentage);
        Assert.Equal(new Position(0, 0), drone.Position);
    }
}