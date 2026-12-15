using System.Text.Json;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.UnitTests.Messaging;

public class MessageValidatorTests
{
    private readonly Guid _droneId = Guid.NewGuid();
    private readonly Guid _deliveryId = Guid.NewGuid();
    private readonly Guid _assignmentId = Guid.NewGuid();

    private readonly PositionDto _position = new(2, 3);

    [Fact]
    public void RequestStatus_WithEmptyDroneId_Throws()
    {
        var command = new RequestStatus(Guid.Empty);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(150)]
    public void InjectLowBattery_WithInvalidBattery_Throws(int battery)
    {
        var command = new InjectLowBattery(_droneId, battery);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void InjectLowBattery_WithValidBattery_Succeeds(int battery)
    {
        var command = new InjectLowBattery(_droneId, battery);

        MessageValidator.Validate(command);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(10, 0)]
    [InlineData(0, 10)]
    public void AssignMission_WithInvalidPosition_Throws(int x, int y)
    {
        var command = new AssignMission(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            new PositionDto(x, y),
            new PositionDto(8, 8));

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(9, 9)]
    public void AssignMission_WithValidPosition_Succeeds(int x, int y)
    {
        var command = new AssignMission(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            new PositionDto(x, y),
            new PositionDto(5, 5));

        MessageValidator.Validate(command);
    }

    [Fact]
    public void AssignMission_WithEmptyDeliveryId_Throws()
    {
        var command = new AssignMission(
            _droneId,
            Guid.Empty,
            _assignmentId,
            1,
            _position,
            new PositionDto(8, 8));

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Fact]
    public void AssignMission_WithEmptyAssignmentId_Throws()
    {
        var command = new AssignMission(
            _droneId,
            _deliveryId,
            Guid.Empty,
            1,
            _position,
            new PositionDto(8, 8));

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AssignMission_WithInvalidAssignmentNumber_Throws(
        int assignmentNumber)
    {
        var command = new AssignMission(
            _droneId,
            _deliveryId,
            _assignmentId,
            assignmentNumber,
            _position,
            new PositionDto(8, 8));

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(command));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MissionAccepted_WithInvalidEventNumber_Throws(
        long eventNumber)
    {
        var message = new MissionAccepted(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            eventNumber);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissionRejected_WithEmptyReason_Throws(string reason)
    {
        var message = new MissionRejected(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            1,
            reason);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void MissionFailed_WithKnownLocationButNoPosition_Throws()
    {
        var message = new MissionFailed(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            2,
            "Unexpected failure.",
            true,
            null);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void MissionFailed_WithUnknownLocationButPosition_Throws()
    {
        var message = new MissionFailed(
            _droneId,
            _deliveryId,
            _assignmentId,
            1,
            2,
            "Unexpected failure.",
            false,
            _position);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DroneTelemetry_WithInvalidTelemetryNumber_Throws(
        long telemetryNumber)
    {
        var message = new DroneTelemetry(
            _droneId,
            _position,
            80,
            DroneReportedStatusDto.Idle,
            null,
            null,
            telemetryNumber);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneTelemetry_WithInvalidStatus_Throws()
    {
        var message = new DroneTelemetry(
            _droneId,
            _position,
            80,
            (DroneReportedStatusDto)999,
            null,
            null,
            1);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneTelemetry_WithMissingAssignmentNumber_Throws()
    {
        var message = new DroneTelemetry(
            _droneId,
            _position,
            80,
            DroneReportedStatusDto.ToDestination,
            _assignmentId,
            null,
            1);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneTelemetry_WithMissingAssignmentId_Throws()
    {
        var message = new DroneTelemetry(
            _droneId,
            _position,
            80,
            DroneReportedStatusDto.ToDestination,
            null,
            1,
            1);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneTelemetry_WithoutAssignment_Succeeds()
    {
        var message = new DroneTelemetry(
            _droneId,
            _position,
            100,
            DroneReportedStatusDto.Idle,
            null,
            null,
            1);

        MessageValidator.Validate(message);
    }

    [Fact]
    public void DroneStatusReported_WithIncompleteMission_Throws()
    {
        var message = new DroneStatusReported(
            _droneId,
            _position,
            80,
            DroneReportedStatusDto.Stopped,
            1,
            _deliveryId,
            null,
            null,
            null,
            null,
            null,
            null);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneStatusReported_WithCarriedPackagePosition_Throws()
    {
        var message = new DroneStatusReported(
            _droneId,
            _position,
            60,
            DroneReportedStatusDto.Stopped,
            10,
            _deliveryId,
            _assignmentId,
            1,
            MissionStatusDto.Stopped,
            PackageStateDto.OnDrone,
            _position,
            2);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneStatusReported_WithReleasedPackageAndNoPosition_Throws()
    {
        var message = new DroneStatusReported(
            _droneId,
            _position,
            15,
            DroneReportedStatusDto.Stopped,
            10,
            _deliveryId,
            _assignmentId,
            1,
            MissionStatusDto.Released,
            PackageStateDto.Released,
            null,
            3);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void DroneStatusReported_WithNegativeEventNumber_Throws()
    {
        var message = new DroneStatusReported(
            _droneId,
            _position,
            60,
            DroneReportedStatusDto.Stopped,
            10,
            _deliveryId,
            _assignmentId,
            1,
            MissionStatusDto.Stopped,
            PackageStateDto.OnDrone,
            null,
            -1);

        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(message));
    }

    [Fact]
    public void Validate_WithUnsupportedPayload_Throws()
    {
        Assert.Throws<JsonException>(() =>
            MessageValidator.Validate(new object()));
    }
}