using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record PackagePickedUp(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber,
    PositionDto Position);