using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.Domain.Entities;

public class DeliveryAssignment
{
    public Guid Id { get; private set; }
    public Guid DeliveryId { get; private set; }
    public Guid DroneId { get; private set; }
    public int AssignmentNumber { get; private set; }
    public Position Pickup { get; private set; }
    public Position Destination { get; private set; }
    public AssignmentStatus Status { get; private set; }
    public long LastProcessedEventNumber { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }

    private DeliveryAssignment()
    {
    }

    public DeliveryAssignment(
        Guid id,
        Guid deliveryId,
        Guid droneId,
        int assignmentNumber,
        Position pickup,
        Position destination,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Assignment ID cannot be empty.",
                nameof(id));
        }

        if (deliveryId == Guid.Empty)
        {
            throw new ArgumentException(
                "Delivery ID cannot be empty.",
                nameof(deliveryId));
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (assignmentNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(assignmentNumber),
                "Assignment number must be greater than zero.");
        }

        Id = id;
        DeliveryId = deliveryId;
        DroneId = droneId;
        AssignmentNumber = assignmentNumber;
        Pickup = pickup;
        Destination = destination;
        Status = AssignmentStatus.Reserved;
        LastProcessedEventNumber = 0;
        CreatedAt = createdAt;
        FinishedAt = null;
    }

    public void Accept()
    {
        if (Status != AssignmentStatus.Reserved)
        {
            throw new InvalidOperationException(
                "Only reserved assignments can be accepted.");
        }

        Status = AssignmentStatus.Accepted;
    }

    public void Activate()
    {
        if (Status != AssignmentStatus.Accepted)
        {
            throw new InvalidOperationException(
                "Only accepted assignments can become active.");
        }

        Status = AssignmentStatus.Active;
    }

    public void Complete(DateTimeOffset completedAt)
    {
        if (Status != AssignmentStatus.Active &&
            Status != AssignmentStatus.Uncertain)
        {
            throw new InvalidOperationException(
                "Only active or reconciled uncertain assignments can be completed.");
        }

        if (completedAt < CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(completedAt),
                "Completion timestamp cannot be older than the creation timestamp.");
        }

        Status = AssignmentStatus.Completed;
        FinishedAt = completedAt;
    }

    public void Reject(DateTimeOffset rejectedAt)
    {
        if (Status != AssignmentStatus.Reserved &&
            Status != AssignmentStatus.Uncertain)
        {
            throw new InvalidOperationException(
                "Only reserved or reconciled uncertain assignments can be rejected.");
        }

        if (rejectedAt < CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rejectedAt),
                "Rejection timestamp cannot be older than the creation timestamp.");
        }

        Status = AssignmentStatus.Rejected;
        FinishedAt = rejectedAt;
    }

    public void Release(DateTimeOffset releasedAt)
    {
        if (Status != AssignmentStatus.Reserved &&
            Status != AssignmentStatus.Accepted &&
            Status != AssignmentStatus.Active &&
            Status != AssignmentStatus.Uncertain)
        {
            throw new InvalidOperationException(
                "Only unfinished assignments can be released.");
        }

        if (releasedAt < CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(releasedAt),
                "Release timestamp cannot be older than the creation timestamp.");
        }

        Status = AssignmentStatus.Released;
        FinishedAt = releasedAt;
    }

    public void MarkUncertain()
    {
        if (Status == AssignmentStatus.Completed ||
            Status == AssignmentStatus.Rejected ||
            Status == AssignmentStatus.Released)
        {
            throw new InvalidOperationException(
                "Finished assignments cannot become uncertain.");
        }

        Status = AssignmentStatus.Uncertain;
    }

    public void RestoreOperationalStatus(AssignmentStatus status)
    {
        if (Status != AssignmentStatus.Uncertain)
        {
            throw new InvalidOperationException(
                "Only uncertain assignments can have their operational status restored.");
        }

        if (status != AssignmentStatus.Reserved &&
            status != AssignmentStatus.Accepted &&
            status != AssignmentStatus.Active)
        {
            throw new ArgumentException(
                "A valid operational assignment status is required.",
                nameof(status));
        }

        Status = status;
    }

    public bool IsEventAlreadyProcessed(long eventNumber)
    {
        if (eventNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(eventNumber),
                "Event number must be greater than zero.");
        }

        return eventNumber <= LastProcessedEventNumber;
    }

    public void ValidateNextEventNumber(long eventNumber)
    {
        if (eventNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(eventNumber),
                "Event number must be greater than zero.");
        }

        if (eventNumber <= LastProcessedEventNumber)
        {
            throw new InvalidOperationException(
                "The event has already been processed.");
        }

        if (eventNumber - LastProcessedEventNumber != 1)
        {
            throw new InvalidOperationException(
                "The event number is not the next expected event number.");
        }
    }

    public void RecordProcessedEvent(long eventNumber)
    {
        ValidateNextEventNumber(eventNumber);

        LastProcessedEventNumber = eventNumber;
    }
}