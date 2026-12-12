namespace DroneWorker.Domain.Constants;

public static class SimulationSettings
{
    public const int MaximumBatteryPercentage = 100;
    public const int MinimumBatteryPercentage = 0;
    public const int BatteryConsumptionPerStep = 2;
    public const int BatteryChargePerSecond = 5;
    public const int BatteryReservePercentage = 10;

    public static readonly TimeSpan MovementInterval =
        TimeSpan.FromSeconds(1);

    public static readonly TimeSpan TelemetryInterval =
        TimeSpan.FromSeconds(1);
}