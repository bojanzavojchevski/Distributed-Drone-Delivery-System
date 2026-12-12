using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.UnitTests;

public class DroneTelemetryTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static DroneTelemetry CreateTelemetry()
    {
        return new DroneTelemetry(
            Guid.NewGuid(),
            new Position(2, 3),
            80,
            DroneReportedStatus.Idle,
            null,
            1,
            Now,
            Now);
    }

    [Fact]
    public void Constructor_ShouldInitializeTelemetry()
    {
        var telemetry = CreateTelemetry();

        Assert.NotEqual(Guid.Empty, telemetry.DroneId);
        Assert.Equal(new Position(2, 3), telemetry.Position);
        Assert.Equal(80, telemetry.BatteryPercentage);
        Assert.Equal(DroneReportedStatus.Idle, telemetry.ReportedStatus);
        Assert.Null(telemetry.CurrentAssignmentId);
        Assert.Equal(1L, telemetry.TelemetryNumber);
        Assert.Equal(Now, telemetry.MeasuredAt);
        Assert.Equal(Now, telemetry.ReceivedAt);
    }

    [Fact]
    public void Constructor_WithEmptyDroneId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new DroneTelemetry(
                Guid.Empty,
                new Position(2, 3),
                80,
                DroneReportedStatus.Idle,
                null,
                1,
                Now,
                Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void Constructor_WithValidBattery_ShouldSucceed(
        int batteryPercentage)
    {
        var telemetry = new DroneTelemetry(
            Guid.NewGuid(),
            new Position(2, 3),
            batteryPercentage,
            DroneReportedStatus.Idle,
            null,
            1,
            Now,
            Now);

        Assert.Equal(batteryPercentage, telemetry.BatteryPercentage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_WithInvalidBattery_ShouldThrowException(
        int batteryPercentage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DroneTelemetry(
                Guid.NewGuid(),
                new Position(2, 3),
                batteryPercentage,
                DroneReportedStatus.Idle,
                null,
                1,
                Now,
                Now));
    }

    [Fact]
    public void Constructor_WithInvalidStatus_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new DroneTelemetry(
                Guid.NewGuid(),
                new Position(2, 3),
                80,
                (DroneReportedStatus)999,
                null,
                1,
                Now,
                Now));
    }

    [Fact]
    public void Constructor_WithEmptyAssignmentId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new DroneTelemetry(
                Guid.NewGuid(),
                new Position(2, 3),
                80,
                DroneReportedStatus.Idle,
                Guid.Empty,
                1,
                Now,
                Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidTelemetryNumber_ShouldThrowException(
        long telemetryNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DroneTelemetry(
                Guid.NewGuid(),
                new Position(2, 3),
                80,
                DroneReportedStatus.Idle,
                null,
                telemetryNumber,
                Now,
                Now));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(10, true)]
    public void IsNewerTelemetry_ShouldCompareSequenceNumbers(
        long telemetryNumber,
        bool expected)
    {
        var telemetry = CreateTelemetry();

        Assert.Equal(expected,
            telemetry.IsNewerTelemetry(telemetryNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IsNewerTelemetry_WithInvalidNumber_ShouldThrowException(
        long telemetryNumber)
    {
        var telemetry = CreateTelemetry();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => telemetry.IsNewerTelemetry(telemetryNumber));
    }

    [Fact]
    public void Update_ShouldReplaceTelemetrySnapshot()
    {
        var telemetry = CreateTelemetry();
        var assignmentId = Guid.NewGuid();
        var droneId = telemetry.DroneId;

        telemetry.Update(
            new Position(3, 3),
            78,
            DroneReportedStatus.ToPickup,
            assignmentId,
            2,
            Now.AddSeconds(1),
            Now.AddSeconds(2));

        Assert.Equal(droneId, telemetry.DroneId);
        Assert.Equal(new Position(3, 3), telemetry.Position);
        Assert.Equal(78, telemetry.BatteryPercentage);
        Assert.Equal(DroneReportedStatus.ToPickup,
            telemetry.ReportedStatus);
        Assert.Equal(assignmentId, telemetry.CurrentAssignmentId);
        Assert.Equal(2L, telemetry.TelemetryNumber);
        Assert.Equal(Now.AddSeconds(1), telemetry.MeasuredAt);
        Assert.Equal(Now.AddSeconds(2), telemetry.ReceivedAt);
    }

    [Fact]
    public void Update_WithSequenceGap_ShouldSucceed()
    {
        var telemetry = CreateTelemetry();

        telemetry.Update(
            new Position(4, 3),
            76,
            DroneReportedStatus.ToPickup,
            Guid.NewGuid(),
            5,
            Now.AddSeconds(5),
            Now.AddSeconds(5));

        Assert.Equal(5L, telemetry.TelemetryNumber);
        Assert.Equal(76, telemetry.BatteryPercentage);
    }

    [Fact]
    public void Update_WithDuplicateNumber_ShouldThrowException()
    {
        var telemetry = CreateTelemetry();

        Assert.Throws<InvalidOperationException>(
            () => telemetry.Update(
                new Position(3, 3),
                78,
                DroneReportedStatus.ToPickup,
                Guid.NewGuid(),
                1,
                Now,
                Now));

        Assert.Equal(1L, telemetry.TelemetryNumber);
        Assert.Equal(80, telemetry.BatteryPercentage);
        Assert.Equal(new Position(2, 3), telemetry.Position);
    }

    [Fact]
    public void Update_WithOlderNumber_ShouldThrowException()
    {
        var telemetry = CreateTelemetry();

        telemetry.Update(
            new Position(3, 3),
            78,
            DroneReportedStatus.ToPickup,
            Guid.NewGuid(),
            5,
            Now,
            Now);

        Assert.Throws<InvalidOperationException>(
            () => telemetry.Update(
                new Position(2, 3),
                80,
                DroneReportedStatus.Idle,
                null,
                3,
                Now,
                Now));

        Assert.Equal(5L, telemetry.TelemetryNumber);
        Assert.Equal(78, telemetry.BatteryPercentage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Update_WithInvalidBattery_ShouldPreserveSnapshot(
        int batteryPercentage)
    {
        var telemetry = CreateTelemetry();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => telemetry.Update(
                new Position(3, 3),
                batteryPercentage,
                DroneReportedStatus.ToPickup,
                Guid.NewGuid(),
                2,
                Now,
                Now));

        Assert.Equal(80, telemetry.BatteryPercentage);
        Assert.Equal(1L, telemetry.TelemetryNumber);
        Assert.Equal(new Position(2, 3), telemetry.Position);
    }

    [Fact]
    public void Update_ShouldAllowClearingCurrentAssignment()
    {
        var telemetry = CreateTelemetry();

        telemetry.Update(
            new Position(3, 3),
            78,
            DroneReportedStatus.ToPickup,
            Guid.NewGuid(),
            2,
            Now,
            Now);

        telemetry.Update(
            new Position(3, 3),
            78,
            DroneReportedStatus.Idle,
            null,
            3,
            Now,
            Now);

        Assert.Null(telemetry.CurrentAssignmentId);
        Assert.Equal(DroneReportedStatus.Idle, telemetry.ReportedStatus);
    }
}