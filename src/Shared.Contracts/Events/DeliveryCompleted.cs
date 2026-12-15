using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record DeliveryCompleted(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber,
    PositionDto Position);