namespace Shared.Contracts.Messaging;

public static class MessagingTopology
{
    public const string ExchangeName = "amq.topic";

    public const string EventsQueue = "ddd.control.events";
    public const string TelemetryQueue = "ddd.control.telemetry";

    public const string EventsBindingKey = "ddd.drone.*.events";
    public const string TelemetryBindingKey = "ddd.drone.*.telemetry";

    public const int TelemetryTtlMilliseconds = 5000;

    public static string GetCommandRoutingKey(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd.drone.{droneId:D}.commands";
    }

    public static string GetEventRoutingKey(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd.drone.{droneId:D}.events";
    }

    public static string GetTelemetryRoutingKey(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd.drone.{droneId:D}.telemetry";
    }

    public static string GetCommandTopic(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd/drone/{droneId:D}/commands";
    }

    public static string GetEventTopic(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd/drone/{droneId:D}/events";
    }

    public static string GetTelemetryTopic(Guid droneId)
    {
        ValidateDroneId(droneId);

        return $"ddd/drone/{droneId:D}/telemetry";
    }

    private static void ValidateDroneId(Guid droneId)
    {
        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }
    }
}