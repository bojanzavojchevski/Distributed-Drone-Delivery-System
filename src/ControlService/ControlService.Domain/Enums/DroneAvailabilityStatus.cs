namespace ControlService.Domain.Enums;

public enum DroneAvailabilityStatus
{
    Available,
    Reserved,
    Busy,
    Returning,
    Charging,
    SuspectedOffline,
    RecoveryRequired,
}
