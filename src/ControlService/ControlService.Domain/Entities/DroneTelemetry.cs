using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.Domain.Entities;

public class DroneTelemetry
{
    public Guid DroneId { get; private set; }
    public Position Position { get; private set; }
    public int BatteryPercentage { get; private set; }
    public DroneReportedStatus ReportedStatus { get; private set; }
    public Guid? CurrentAssignmentId { get; private set; }
    public long TelemetryNumber { get; private set; }
    public DateTimeOffset MeasuredAt { get; private set; }
    public DateTimeOffset ReceivedAt { get; private set; }


    private DroneTelemetry()
    {
    }

    public DroneTelemetry(
        Guid droneId,
        Position position,
        int batteryPercentage,
        DroneReportedStatus reportedStatus,
        Guid? currentAssignmentId,
        long telemetryNumber,
        DateTimeOffset measuredAt,
        DateTimeOffset receivedAt)
    {
        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        ValidateTelemetry(batteryPercentage,reportedStatus,currentAssignmentId,telemetryNumber);

        DroneId = droneId;
        Position = position;
        BatteryPercentage = batteryPercentage;
        ReportedStatus = reportedStatus;
        CurrentAssignmentId = currentAssignmentId;
        TelemetryNumber = telemetryNumber;
        MeasuredAt = measuredAt;
        ReceivedAt = receivedAt;
    }

    public bool IsNewerTelemetry(long telemetryNumber)
    {
        if (telemetryNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(telemetryNumber),
                "Telemetry number must be greater than zero.");
        }

        return telemetryNumber > TelemetryNumber;
    }

    public void Update(
        Position position,
        int batteryPercentage,
        DroneReportedStatus reportedStatus,
        Guid? currentAssignmentId,
        long telemetryNumber,
        DateTimeOffset measuredAt,
        DateTimeOffset receivedAt)
    {
        ValidateTelemetry(
            batteryPercentage,
            reportedStatus,
            currentAssignmentId,
            telemetryNumber);

        if (!IsNewerTelemetry(telemetryNumber))
        {
            throw new InvalidOperationException(
                "Cannot update telemetry with an older or duplicate telemetry number.");
        }

        Position = position;
        BatteryPercentage = batteryPercentage;
        ReportedStatus = reportedStatus;
        CurrentAssignmentId = currentAssignmentId;
        TelemetryNumber = telemetryNumber;
        MeasuredAt = measuredAt;
        ReceivedAt = receivedAt;
    }

    private static void ValidateTelemetry(
        int batteryPercentage,
        DroneReportedStatus reportedStatus,
        Guid? currentAssignmentId,
        long telemetryNumber)
    {
        if (batteryPercentage < 0 || batteryPercentage > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(batteryPercentage),
                "Battery percentage must be between 0 and 100.");
        }

        if (!Enum.IsDefined(reportedStatus))
        {
            throw new ArgumentException(
                "Invalid drone reported status.",
                nameof(reportedStatus));
        }

        if (currentAssignmentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Current assignment ID cannot be empty.",
                nameof(currentAssignmentId));
        }

        if (telemetryNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(telemetryNumber),
                "Telemetry number must be greater than zero.");
        }
    }
}