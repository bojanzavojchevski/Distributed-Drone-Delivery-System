using Shared.Contracts.Common;

namespace Shared.Contracts.Telemetry;

public sealed record DroneTelemetry(
    Guid DroneId,
    PositionDto Position,
    int BatteryPercentage,
    DroneReportedStatusDto Status,
    Guid? CurrentAssignmentId,
    int? AssignmentNumber,
    long TelemetryNumber);