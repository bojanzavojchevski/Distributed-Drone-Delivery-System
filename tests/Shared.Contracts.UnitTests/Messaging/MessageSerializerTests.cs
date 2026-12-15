using System.Text.Json;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Messaging;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.UnitTests.Messaging;

public class MessageSerializerTests
{
    private readonly Guid _droneId = Guid.NewGuid();
    private readonly Guid _deliveryId = Guid.NewGuid();
    private readonly Guid _assignmentId = Guid.NewGuid();

    private readonly PositionDto _pickup = new(2, 3);
    private readonly PositionDto _destination = new(8, 7);

    [Fact]
    public void AssignMission_RoundTrip()
    {
        AssertRoundTrip(new AssignMission(
            _droneId, _deliveryId, _assignmentId,
            1, _pickup, _destination));
    }

    [Fact]
    public void RequestStatus_RoundTrip()
    {
        AssertRoundTrip(new RequestStatus(_droneId));
    }

    [Fact]
    public void ResumeMission_RoundTrip()
    {
        AssertRoundTrip(new ResumeMission(
            _droneId, _deliveryId, _assignmentId, 1));
    }

    [Fact]
    public void InjectLowBattery_RoundTrip()
    {
        AssertRoundTrip(new InjectLowBattery(_droneId, 15));
    }

    [Fact]
    public void DroneReady_RoundTrip()
    {
        AssertRoundTrip(new DroneReady(
            _droneId, _pickup, 100, 1));
    }

    [Fact]
    public void MissionAccepted_RoundTrip()
    {
        AssertRoundTrip(new MissionAccepted(
            _droneId, _deliveryId, _assignmentId, 1, 1));
    }

    [Fact]
    public void MissionRejected_RoundTrip()
    {
        AssertRoundTrip(new MissionRejected(
            _droneId, _deliveryId, _assignmentId,
            1, 1, "Insufficient battery."));
    }

    [Fact]
    public void PackagePickedUp_RoundTrip()
    {
        AssertRoundTrip(new PackagePickedUp(
            _droneId, _deliveryId, _assignmentId,
            1, 2, _pickup));
    }

    [Fact]
    public void DeliveryCompleted_RoundTrip()
    {
        AssertRoundTrip(new DeliveryCompleted(
            _droneId, _deliveryId, _assignmentId,
            1, 3, _destination));
    }

    [Fact]
    public void PackageReleased_RoundTrip()
    {
        AssertRoundTrip(new PackageReleased(
            _droneId, _deliveryId, _assignmentId,
            1, 3, new PositionDto(4, 4), "Low battery."));
    }

    [Fact]
    public void MissionFailed_RoundTrip()
    {
        AssertRoundTrip(new MissionFailed(
            _droneId, _deliveryId, _assignmentId,
            1, 3, "Unexpected failure.", false, null));
    }

    [Fact]
    public void DroneStatusReported_WithoutMission_RoundTrip()
    {
        AssertRoundTrip(new DroneStatusReported(
            _droneId, _pickup, 100,
            DroneReportedStatusDto.Idle, 1,
            null, null, null, null, null, null, null));
    }

    [Fact]
    public void DroneStatusReported_WithMission_RoundTrip()
    {
        AssertRoundTrip(new DroneStatusReported(
            _droneId, _pickup, 60,
            DroneReportedStatusDto.Stopped, 10,
            _deliveryId, _assignmentId, 1,
            MissionStatusDto.Stopped,
            PackageStateDto.OnDrone,
            null, 2));
    }

    [Fact]
    public void DroneTelemetry_RoundTrip()
    {
        AssertRoundTrip(new DroneTelemetry(
            _droneId, _pickup, 80,
            DroneReportedStatusDto.ToDestination,
            _assignmentId, 1, 5));
    }

    [Fact]
    public void Serialize_UsesExpectedJsonFormat()
    {
        var telemetry = new DroneTelemetry(
            _droneId, _pickup, 80,
            DroneReportedStatusDto.ToDestination,
            _assignmentId, 1, 5);

        var envelope = MessageSerializer.Create(
            telemetry, DateTimeOffset.UtcNow, _assignmentId);

        var bytes = MessageSerializer.Serialize(envelope);

        using var document = JsonDocument.Parse(bytes);

        var root = document.RootElement;
        var payload = root.GetProperty("payload");

        Assert.Equal(
            MessageTypes.DroneTelemetry,
            root.GetProperty("type").GetString());

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(80, payload.GetProperty("batteryPercentage").GetInt32());
        Assert.Equal("toDestination", payload.GetProperty("status").GetString());

        Assert.False(root.TryGetProperty("MessageType", out _));
    }

    [Fact]
    public void Serialize_WithUnsupportedSchemaVersion_Throws()
    {
        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId),
            DateTimeOffset.UtcNow);

        envelope = envelope with { SchemaVersion = 99 };

        Assert.Throws<JsonException>(() =>
            MessageSerializer.Serialize(envelope));
    }

    [Fact]
    public void Serialize_WithIncorrectMessageType_Throws()
    {
        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId),
            DateTimeOffset.UtcNow);

        envelope = envelope with
        {
            MessageType = MessageTypes.AssignMission
        };

        Assert.Throws<JsonException>(() =>
            MessageSerializer.Serialize(envelope));
    }

    [Fact]
    public void Serialize_WithEmptyMessageId_Throws()
    {
        var envelope = MessageSerializer.Create(
            new RequestStatus(_droneId),
            DateTimeOffset.UtcNow);

        envelope = envelope with { MessageId = Guid.Empty };

        Assert.Throws<JsonException>(() =>
            MessageSerializer.Serialize(envelope));
    }

    [Fact]
    public void Deserialize_WithMalformedJson_Throws()
    {
        Assert.Throws<JsonException>(() =>
            MessageSerializer.Deserialize<RequestStatus>(
                "invalid json"u8));
    }

    private static void AssertRoundTrip<TPayload>(TPayload payload)
        where TPayload : notnull
    {
        var original = MessageSerializer.Create(
            payload, DateTimeOffset.UtcNow, Guid.NewGuid());

        var bytes = MessageSerializer.Serialize(original);

        var deserialized =
            MessageSerializer.Deserialize<TPayload>(bytes);

        Assert.Equal(original, deserialized);
    }
}