using DroneWorker.Domain.Constants;
using DroneWorker.Domain.Enums;
using DroneWorker.Domain.ValueObjects;

namespace DroneWorker.Domain.Entities;

public class DroneState
{
    public Guid DroneId { get; private set; }
    public Position Position { get; private set; }
    public int BatteryPercentage { get; private set; }
    public DroneStatus Status { get; private set; }
    public long TelemetryNumber { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public DroneState(Guid droneId, Position position, int batteryPercentage, DateTimeOffset createdAt)
    {
        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        ValidateBatteryPercentage(batteryPercentage);

        DroneId = droneId;
        Position = position;
        BatteryPercentage = batteryPercentage;
        Status = DroneStatus.Idle;
        TelemetryNumber = 0;
        UpdatedAt = createdAt;
    }

    public void StartMission(DateTimeOffset startedAt)
    {
        if (Status != DroneStatus.Idle)
        {
            throw new InvalidOperationException(
                "Only idle drones can start a mission.");
        }

        ValidateTimestamp(startedAt);

        Status = DroneStatus.ToPickup;
        UpdatedAt = startedAt;
    }

    public void StartDelivery(DateTimeOffset startedAt)
    {
        if (Status != DroneStatus.ToPickup)
        {
            throw new InvalidOperationException(
                "The drone must be in the pickup phase.");
        }

        ValidateTimestamp(startedAt);

        Status = DroneStatus.ToDestination;
        UpdatedAt = startedAt;
    }

    public void MoveTowards(Position destination, DateTimeOffset movedAt)
    {
        if (Status != DroneStatus.ToPickup &&
            Status != DroneStatus.ToDestination &&
            Status != DroneStatus.Returning)
        {
            throw new InvalidOperationException(
                "The drone cannot move in its current state.");
        }

        ValidateTimestamp(movedAt);

        if (Position == destination)
        {
            return;
        }

        if (BatteryPercentage <
            SimulationSettings.BatteryConsumptionPerStep)
        {
            throw new InvalidOperationException(
                "The drone does not have enough battery to move.");
        }

        Position = Position.MoveTowards(destination);

        BatteryPercentage -=
            SimulationSettings.BatteryConsumptionPerStep;

        UpdatedAt = movedAt;
    }

    public void StartReturning(DateTimeOffset startedAt)
    {
        if (Status != DroneStatus.Idle &&
            Status != DroneStatus.ToPickup &&
            Status != DroneStatus.ToDestination)
        {
            throw new InvalidOperationException(
                "The drone cannot start returning in its current state.");
        }

        ValidateTimestamp(startedAt);

        Status = DroneStatus.Returning;
        UpdatedAt = startedAt;
    }

    public void StartCharging(Position chargingStation, DateTimeOffset startedAt)
    {
        if (Status != DroneStatus.Returning)
        {
            throw new InvalidOperationException(
                "Only returning drones can start charging.");
        }

        if (Position != chargingStation)
        {
            throw new InvalidOperationException(
                "The drone must be at the charging station.");
        }

        ValidateTimestamp(startedAt);

        Status = DroneStatus.Charging;
        UpdatedAt = startedAt;
    }

    public void Charge(DateTimeOffset chargedAt)
    {
        if (Status != DroneStatus.Charging)
        {
            throw new InvalidOperationException(
                "The drone must be charging.");
        }

        ValidateTimestamp(chargedAt);

        BatteryPercentage = Math.Min(
            SimulationSettings.MaximumBatteryPercentage, 
            BatteryPercentage +
            SimulationSettings.BatteryChargePerSecond);

        UpdatedAt = chargedAt;
    }

    public void CompleteCharging(DateTimeOffset completedAt)
    {
        if (Status != DroneStatus.Charging)
        {
            throw new InvalidOperationException(
                "The drone must be charging.");
        }

        if (BatteryPercentage !=
            SimulationSettings.MaximumBatteryPercentage)
        {
            throw new InvalidOperationException(
                "The battery must be fully charged.");
        }

        ValidateTimestamp(completedAt);

        Status = DroneStatus.Idle;
        UpdatedAt = completedAt;
    }

    public void Stop(DateTimeOffset stoppedAt)
    {
        if (Status == DroneStatus.Error)
        {
            throw new InvalidOperationException(
                "A drone in an error state requires recovery.");
        }

        ValidateTimestamp(stoppedAt);

        Status = DroneStatus.Stopped;
        UpdatedAt = stoppedAt;
    }

    public void MarkError(DateTimeOffset errorAt)
    {
        ValidateTimestamp(errorAt);

        Status = DroneStatus.Error;
        UpdatedAt = errorAt;
    }

    public void RestoreOperationalStatus(DroneStatus status, DateTimeOffset restoredAt)
    {
        if (Status != DroneStatus.Stopped &&
            Status != DroneStatus.Error)
        {
            throw new InvalidOperationException(
                "Only stopped drones or drones in an error state can be restored.");
        }

        if (status != DroneStatus.Idle &&
            status != DroneStatus.ToPickup &&
            status != DroneStatus.ToDestination &&
            status != DroneStatus.Returning &&
            status != DroneStatus.Charging)
        {
            throw new ArgumentException(
                "A valid operational status is required.",
                nameof(status));
        }

        ValidateTimestamp(restoredAt);

        Status = status;
        UpdatedAt = restoredAt;
    }

    public void InjectLowBattery(int batteryPercentage, DateTimeOffset injectedAt)
    {
        ValidateBatteryPercentage(batteryPercentage);

        if (batteryPercentage > BatteryPercentage)
        {
            throw new ArgumentOutOfRangeException(
                nameof(batteryPercentage),
                "Low battery injection cannot increase the battery percentage.");
        }

        ValidateTimestamp(injectedAt);

        BatteryPercentage = batteryPercentage;
        UpdatedAt = injectedAt;
    }

    public long IncrementTelemetryNumber(
        DateTimeOffset measuredAt)
    {
        ValidateTimestamp(measuredAt);

        TelemetryNumber = checked(TelemetryNumber + 1);
        UpdatedAt = measuredAt;

        return TelemetryNumber;
    }

    private static void ValidateBatteryPercentage(int batteryPercentage)
    {
        if (batteryPercentage < SimulationSettings.MinimumBatteryPercentage ||
            batteryPercentage > SimulationSettings.MaximumBatteryPercentage)
        {
            throw new ArgumentOutOfRangeException(
                nameof(batteryPercentage),
                "Battery percentage must be between 0 and 100.");
        }
    }

    private void ValidateTimestamp(DateTimeOffset timestamp)
    {
        if (timestamp < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timestamp),
                "Timestamp cannot be older than the last update.");
        }
    }
}