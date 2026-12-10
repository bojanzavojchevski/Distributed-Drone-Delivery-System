namespace ControlService.Domain.Enums;

public enum DroneReportedStatus
{
    Idle,
    ToPickup,
    ToDestination,
    Returning,
    Charging,
    Stopped,
    Error,
}
