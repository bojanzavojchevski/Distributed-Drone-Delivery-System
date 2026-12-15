using System.Text.Json;
using Shared.Contracts.Commands;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Contracts.Telemetry;

namespace Shared.Contracts.Messaging;

public static class MessageValidator
{
    public static void Validate(object payload)
    {
        switch (payload)
        {
            case AssignMission command:
                ValidateAssignment(
                    command.DroneId,
                    command.DeliveryId,
                    command.AssignmentId,
                    command.AssignmentNumber);

                ValidatePosition(command.Pickup);
                ValidatePosition(command.Destination);
                break;

            case RequestStatus command:
                ValidateId(command.DroneId, nameof(command.DroneId));
                break;

            case ResumeMission command:
                ValidateAssignment(
                    command.DroneId,
                    command.DeliveryId,
                    command.AssignmentId,
                    command.AssignmentNumber);
                break;

            case InjectLowBattery command:
                ValidateId(command.DroneId, nameof(command.DroneId));
                ValidateBattery(command.BatteryPercentage);
                break;

            case DroneReady message:
                ValidateId(message.DroneId, nameof(message.DroneId));
                ValidatePosition(message.Position);
                ValidateBattery(message.BatteryPercentage);
                ValidateSequenceNumber(message.TelemetryNumber);
                break;

            case MissionAccepted message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                break;

            case MissionRejected message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                ValidateReason(message.Reason);
                break;

            case PackagePickedUp message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                ValidatePosition(message.Position);
                break;

            case DeliveryCompleted message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                ValidatePosition(message.Position);
                break;

            case PackageReleased message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                ValidatePosition(message.Position);
                ValidateReason(message.Reason);
                break;

            case MissionFailed message:
                ValidateAssignment(
                    message.DroneId,
                    message.DeliveryId,
                    message.AssignmentId,
                    message.AssignmentNumber);

                ValidateSequenceNumber(message.EventNumber);
                ValidateReason(message.Reason);

                if (message.PackageLocationKnown !=
                    (message.PackagePosition is not null))
                {
                    throw new JsonException(
                        "Package location information is inconsistent.");
                }

                if (message.PackagePosition is not null)
                {
                    ValidatePosition(message.PackagePosition);
                }

                break;

            case DroneStatusReported message:
                ValidateStatusReport(message);
                break;

            case DroneTelemetry message:
                ValidateId(message.DroneId, nameof(message.DroneId));
                ValidatePosition(message.Position);
                ValidateBattery(message.BatteryPercentage);
                ValidateSequenceNumber(message.TelemetryNumber);
                ValidateDroneStatus(message.Status);

                if (message.CurrentAssignmentId.HasValue !=
                    message.AssignmentNumber.HasValue)
                {
                    throw new JsonException(
                        "Assignment information is incomplete.");
                }

                if (message.CurrentAssignmentId.HasValue)
                {
                    ValidateId(
                        message.CurrentAssignmentId.Value,
                        nameof(message.CurrentAssignmentId));

                    ValidateAssignmentNumber(
                        message.AssignmentNumber!.Value);
                }

                break;

            default:
                throw new JsonException("Unsupported message payload.");
        }
    }

    private static void ValidateId(Guid id, string propertyName)
    {
        if (id == Guid.Empty)
        {
            throw new JsonException($"{propertyName} cannot be empty.");
        }
    }

    private static void ValidateAssignment(
        Guid droneId,
        Guid deliveryId,
        Guid assignmentId,
        int assignmentNumber)
    {
        ValidateId(droneId, nameof(droneId));
        ValidateId(deliveryId, nameof(deliveryId));
        ValidateId(assignmentId, nameof(assignmentId));
        ValidateAssignmentNumber(assignmentNumber);
    }

    private static void ValidateAssignmentNumber(int assignmentNumber)
    {
        if (assignmentNumber <= 0)
        {
            throw new JsonException(
                "Assignment number must be positive.");
        }
    }

    private static void ValidatePosition(PositionDto? position)
    {
        if (position is null ||
            position.X < 0 || position.X >= 10 ||
            position.Y < 0 || position.Y >= 10)
        {
            throw new JsonException("Position is outside the city grid.");
        }
    }

    private static void ValidateBattery(int batteryPercentage)
    {
        if (batteryPercentage < 0 || batteryPercentage > 100)
        {
            throw new JsonException(
                "Battery percentage must be between 0 and 100.");
        }
    }

    private static void ValidateSequenceNumber(long sequenceNumber)
    {
        if (sequenceNumber <= 0)
        {
            throw new JsonException(
                "Sequence number must be positive.");
        }
    }

    private static void ValidateReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new JsonException("Reason cannot be empty.");
        }
    }

    private static void ValidateDroneStatus(DroneReportedStatusDto status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new JsonException("Invalid drone status.");
        }
    }

    private static void ValidateStatusReport(DroneStatusReported message)
    {
        ValidateId(message.DroneId, nameof(message.DroneId));
        ValidatePosition(message.Position);
        ValidateBattery(message.BatteryPercentage);
        ValidateSequenceNumber(message.TelemetryNumber);
        ValidateDroneStatus(message.Status);

        bool hasMission =
            message.DeliveryId.HasValue ||
            message.AssignmentId.HasValue ||
            message.AssignmentNumber.HasValue ||
            message.MissionStatus.HasValue ||
            message.PackageState.HasValue ||
            message.PackagePosition is not null ||
            message.LastEventNumber.HasValue;

        if (!hasMission)
        {
            return;
        }

        if (message.DeliveryId is not Guid deliveryId ||
            message.AssignmentId is not Guid assignmentId ||
            message.AssignmentNumber is not int assignmentNumber ||
            message.MissionStatus is not MissionStatusDto missionStatus ||
            message.PackageState is not PackageStateDto packageState ||
            message.LastEventNumber is not long lastEventNumber)
        {
            throw new JsonException(
                "Mission checkpoint information is incomplete.");
        }

        ValidateAssignment(
            message.DroneId,
            deliveryId,
            assignmentId,
            assignmentNumber);

        if (!Enum.IsDefined(missionStatus) ||
            !Enum.IsDefined(packageState))
        {
            throw new JsonException("Invalid mission or package state.");
        }

        if (lastEventNumber < 0)
        {
            throw new JsonException(
                "Last event number cannot be negative.");
        }

        if (packageState == PackageStateDto.OnDrone)
        {
            if (message.PackagePosition is not null)
            {
                throw new JsonException(
                    "A carried package cannot have a separate position.");
            }
        }
        else
        {
            ValidatePosition(message.PackagePosition);
        }
    }


}