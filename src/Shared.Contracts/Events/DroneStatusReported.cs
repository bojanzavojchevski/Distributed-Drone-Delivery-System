using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record DroneStatusReported(
    Guid DroneId,
    PositionDto Position,
    int BatteryPercentage,
    DroneReportedStatusDto Status,
    long TelemetryNumber,
    Guid? DeliveryId,
    Guid? AssignmentId,
    int? AssignmentNumber,
    MissionStatusDto? MissionStatus,
    PackageStateDto? PackageState,
    PositionDto? PackagePosition,
    long? LastEventNumber);