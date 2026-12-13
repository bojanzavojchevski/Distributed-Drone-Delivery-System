using ControlService.Domain.Enums;

namespace ControlService.Domain.Entities;

public class Drone
{
    public Guid Id { get; private set; }
    public DroneAvailabilityStatus AvailabilityStatus { get; private set; }
    public DateTimeOffset? LastReadyAt { get; private set; }
    public DateTimeOffset? LastFreshTelemetryAt { get; private set; }

    private Drone()
    {
    }

    public Drone(Guid id, DateTimeOffset readyAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(id));
        }

        Id = id;
        AvailabilityStatus = DroneAvailabilityStatus.Available;
        LastReadyAt = readyAt;
        LastFreshTelemetryAt = null;
    }

    public void Reserve()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Available)
        {
            throw new InvalidOperationException(
                "Only available drones can be reserved.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Reserved;
    }

    public void MarkBusy()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Reserved)
        {
            throw new InvalidOperationException(
                "Only reserved drones can transition to busy.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Busy;
    }

    public void ReleaseReservation()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Reserved)
        {
            throw new InvalidOperationException(
                "Only reserved drones can have their reservation released.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Available;
    }

    public void MarkCharging()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Returning)
        {
            throw new InvalidOperationException(
                "Only returning drones can charge.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Charging;
    }

    public void MarkReturning()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Busy &&
            AvailabilityStatus != DroneAvailabilityStatus.Available)
        {
            throw new InvalidOperationException(
                "Only busy or available drones can transition to returning.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Returning;
    }

    public void CompleteCharging()
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.Charging)
        {
            throw new InvalidOperationException(
                "Only charging drones can complete charging.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.Available;
    }

    public void MarkSuspectedOffline()
    {
        if (AvailabilityStatus == DroneAvailabilityStatus.RecoveryRequired)
        {
            throw new InvalidOperationException(
                "A drone requiring recovery cannot transition to suspected offline.");
        }

        AvailabilityStatus = DroneAvailabilityStatus.SuspectedOffline;
    }

    public void MarkRecoveryRequired()
    {
        AvailabilityStatus = DroneAvailabilityStatus.RecoveryRequired;
    }


    public void RecordReady(DateTimeOffset readyAt)
    {
        if (LastReadyAt.HasValue && readyAt <= LastReadyAt.Value)
        {
            return;
        }

        LastReadyAt = readyAt;
    }

    public void RecordFreshTelemetry(DateTimeOffset receivedAt)
    {
        if (LastFreshTelemetryAt.HasValue && receivedAt <= LastFreshTelemetryAt.Value)
        {
            return;
        }

        LastFreshTelemetryAt = receivedAt;
    }


    public void RestoreOperationalStatus(DroneAvailabilityStatus status)
    {
        if (AvailabilityStatus != DroneAvailabilityStatus.SuspectedOffline &&
            AvailabilityStatus != DroneAvailabilityStatus.RecoveryRequired)
        {
            throw new InvalidOperationException(
                "Only drones undergoing recovery can have their operational status restored.");
        }

        if (!Enum.IsDefined(status) ||
            status == DroneAvailabilityStatus.SuspectedOffline ||
            status == DroneAvailabilityStatus.RecoveryRequired)
        {
            throw new ArgumentException(
                "A valid operational status is required.",
                nameof(status));
        }

        AvailabilityStatus = status;
    }
}