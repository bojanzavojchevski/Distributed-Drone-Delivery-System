namespace Shared.Contracts.Common;

public enum DroneReportedStatusDto
{
    Idle,
    ToPickup,
    ToDestination,
    Returning,
    Charging,
    Stopped,
    Error
}