namespace DroneWorker.Domain.Enums;

public enum DroneStatus
{
    Idle,
    ToPickup,
    ToDestination,
    Returning,
    Charging,
    Stopped,
    Error,
}