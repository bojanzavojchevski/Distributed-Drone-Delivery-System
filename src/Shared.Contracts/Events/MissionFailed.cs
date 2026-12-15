using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record MissionFailed(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber,
    string Reason,
    bool PackageLocationKnown,
    PositionDto? PackagePosition);