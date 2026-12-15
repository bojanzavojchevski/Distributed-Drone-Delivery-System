using Shared.Contracts.Common;

namespace Shared.Contracts.Events;

public sealed record PackageReleased(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber,
    long EventNumber,
    PositionDto Position,
    string Reason);