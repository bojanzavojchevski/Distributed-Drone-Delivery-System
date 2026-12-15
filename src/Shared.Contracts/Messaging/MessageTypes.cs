namespace Shared.Contracts.Messaging;

public static class MessageTypes
{
    // Commands
    public const string AssignMission = "AssignMission";
    public const string RequestStatus = "RequestStatus";
    public const string ResumeMission = "ResumeMission";
    public const string InjectLowBattery = "InjectLowBattery";

    // Events
    public const string DroneReady = "DroneReady";
    public const string MissionAccepted = "MissionAccepted";
    public const string MissionRejected = "MissionRejected";
    public const string PackagePickedUp = "PackagePickedUp";
    public const string DeliveryCompleted = "DeliveryCompleted";
    public const string PackageReleased = "PackageReleased";
    public const string MissionFailed = "MissionFailed";
    public const string DroneStatusReported = "DroneStatusReported";

    // Telemetry
    public const string DroneTelemetry = "DroneTelemetry";
}