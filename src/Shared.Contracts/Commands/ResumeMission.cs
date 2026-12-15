namespace Shared.Contracts.Commands;

public sealed record ResumeMission(
    Guid DroneId,
    Guid DeliveryId,
    Guid AssignmentId,
    int AssignmentNumber);