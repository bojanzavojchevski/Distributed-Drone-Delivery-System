using Shared.Contracts.Common;

namespace Shared.Contracts.Commands;

public sealed record AssignMission(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    PositionDto Pickup,
    PositionDto Destination);