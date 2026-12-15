namespace Shared.Contracts.Commands;

public sealed record InjectLowBattery(
    Guid DroneId,
    int BatteryPercentage);