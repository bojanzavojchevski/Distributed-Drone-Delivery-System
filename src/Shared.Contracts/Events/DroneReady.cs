using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record DroneReady(
    Guid DroneId,
    PositionDto Position,
    int BatteryPercentage,
    long TelemetryNumber);