using DroneWorker.Domain.Enums;
using DroneWorker.Domain.ValueObjects;

namespace DroneWorker.Domain.Entities;

public class MissionCheckpoint
{
    public Guid DroneId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid DeliveryId { get; private set; }
    public int AssignmentNumber { get; private set; }
    public Position Pickup { get; private set; }
    public Position Destination { get; private set; }
    public MissionStatus Status { get; private set; }
    public PackageState PackageState { get; private set; }
    public Position? PackagePosition { get; private set; }
    public long EventNumber { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public MissionCheckpoint(
        Guid droneId,
        Guid assignmentId,
        Guid deliveryId,
        int assignmentNumber,
        Position pickup,
        Position destination,
        DateTimeOffset acceptedAt)
    {
        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw new ArgumentException(
                "Assignment ID cannot be empty.",
                nameof(assignmentId));
        }

        if (deliveryId == Guid.Empty)
        {
            throw new ArgumentException(
                "Delivery ID cannot be empty.",
                nameof(deliveryId));
        }

        if (assignmentNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(assignmentNumber),
                "Assignment number must be greater than zero.");
        }

        DroneId = droneId;
        AssignmentId = assignmentId;
        DeliveryId = deliveryId;
        AssignmentNumber = assignmentNumber;

        Pickup = pickup;
        Destination = destination;

        Status = MissionStatus.Accepted;
        PackageState = PackageState.NotPickedUp;
        PackagePosition = pickup;

        EventNumber = 0;
        UpdatedAt = acceptedAt;
    }

    public void Activate(DateTimeOffset activatedAt)
    {
        if (Status != MissionStatus.Accepted)
        {
            throw new InvalidOperationException(
                "Only accepted missions can become active.");
        }

        ValidateTimestamp(activatedAt);

        Status = MissionStatus.Active;
        UpdatedAt = activatedAt;
    }

    public void PickUpPackage(
        Position currentPosition,
        DateTimeOffset pickedUpAt)
    {
        if (Status != MissionStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active missions can pick up packages.");
        }

        if (PackageState != PackageState.NotPickedUp)
        {
            throw new InvalidOperationException(
                "The package has already been picked up or processed.");
        }

        if (currentPosition != PackagePosition)
        {
            throw new InvalidOperationException(
                "The drone must be at the package pickup location.");
        }

        ValidateTimestamp(pickedUpAt);

        PackageState = PackageState.OnDrone;
        PackagePosition = null;
        UpdatedAt = pickedUpAt;
    }

    public void CompleteDelivery(
        Position currentPosition,
        DateTimeOffset completedAt)
    {
        if (Status != MissionStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active missions can be completed.");
        }

        if (PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The drone must be carrying the package.");
        }

        if (currentPosition != Destination)
        {
            throw new InvalidOperationException(
                "The drone must be at the delivery destination.");
        }

        ValidateTimestamp(completedAt);

        Status = MissionStatus.Completed;
        PackageState = PackageState.Delivered;
        PackagePosition = currentPosition;
        UpdatedAt = completedAt;
    }

    public void ReleasePackage(
        Position currentPosition,
        DateTimeOffset releasedAt)
    {
        if (Status != MissionStatus.Active &&
            Status != MissionStatus.Stopped)
        {
            throw new InvalidOperationException(
                "Only active or stopped missions can release packages.");
        }

        if (PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The drone must be carrying the package.");
        }

        ValidateTimestamp(releasedAt);

        Status = MissionStatus.Released;
        PackageState = PackageState.Released;
        PackagePosition = currentPosition;
        UpdatedAt = releasedAt;
    }

    public void Stop(DateTimeOffset stoppedAt)
    {
        if (Status != MissionStatus.Accepted &&
            Status != MissionStatus.Active)
        {
            throw new InvalidOperationException(
                "Only accepted or active missions can be stopped.");
        }

        ValidateTimestamp(stoppedAt);

        Status = MissionStatus.Stopped;
        UpdatedAt = stoppedAt;
    }

    public void Resume(DateTimeOffset resumedAt)
    {
        if (Status != MissionStatus.Stopped)
        {
            throw new InvalidOperationException(
                "Only stopped missions can be resumed.");
        }

        if (PackageState != PackageState.NotPickedUp &&
            PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The mission cannot resume in its current package state.");
        }

        ValidateTimestamp(resumedAt);

        Status = MissionStatus.Active;
        UpdatedAt = resumedAt;
    }

    public void Reject(DateTimeOffset rejectedAt)
    {
        if (Status != MissionStatus.Accepted)
        {
            throw new InvalidOperationException(
                "Only missions that have not started can be rejected.");
        }

        if (PackageState != PackageState.NotPickedUp)
        {
            throw new InvalidOperationException(
                "Cannot reject a mission after package pickup.");
        }

        ValidateTimestamp(rejectedAt);

        Status = MissionStatus.Rejected;
        UpdatedAt = rejectedAt;
    }

    public void MarkFailed(DateTimeOffset failedAt)
    {
        if (IsTerminal())
        {
            throw new InvalidOperationException(
                "A finished mission cannot be marked as failed.");
        }

        if (PackageState == PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "Cannot permanently fail a mission while carrying a package.");
        }

        ValidateTimestamp(failedAt);

        Status = MissionStatus.Failed;
        UpdatedAt = failedAt;
    }

    public bool IsTerminal()
    {
        return Status == MissionStatus.Completed ||
               Status == MissionStatus.Released ||
               Status == MissionStatus.Rejected ||
               Status == MissionStatus.Failed;
    }

    public long IncrementEventNumber(DateTimeOffset occurredAt)
    {
        ValidateTimestamp(occurredAt);

        EventNumber = checked(EventNumber + 1);
        UpdatedAt = occurredAt;

        return EventNumber;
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