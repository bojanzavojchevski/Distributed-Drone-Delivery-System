using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.Domain.Entities;

public class Delivery
{
    public Guid Id { get; private set; }
    public Position Pickup { get; private set; }
    public Position Destination { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public int AssignmentNumber { get; private set; }
    public PackageState PackageState { get; private set; }
    public Position? PackagePosition { get; private set; }
    public Guid? CarryingDroneId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Delivery()
    {
    }


    public Delivery(Guid id, Position pickup, Position destination, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Delivery ID cannot be empty.",
                nameof(id));
        }

        if (pickup.Equals(destination))
        {
            throw new ArgumentException(
                "Pickup and destination locations cannot be the same.",
                nameof(destination));
        }

        Id = id;
        Pickup = pickup;
        Destination = destination;
        Status = DeliveryStatus.Pending;
        AssignmentNumber = 0;
        PackageState = PackageState.AtLocation;
        PackagePosition = pickup;
        CarryingDroneId = null;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public void Assign(DateTimeOffset assignedAt)
    {
        if (Status != DeliveryStatus.Pending &&
            Status != DeliveryStatus.AtTransferPoint)
        {
            throw new InvalidOperationException(
                "Only deliveries that are pending or at transfer point can be assigned.");
        }

        if (PackageState != PackageState.AtLocation)
        {
            throw new InvalidOperationException(
                "Only deliveries with package at location can be assigned.");
        }

        if (PackagePosition == null)
        {
            throw new InvalidOperationException(
                "Package position cannot be null when assigning a delivery.");
        }

        if (CarryingDroneId != null)
        {
            throw new InvalidOperationException(
                "Cannot assign a delivery while its package is being carried by a drone.");
        }

        if (assignedAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(assignedAt),
                "Assignment timestamp cannot be older than the last update.");
        }

        AssignmentNumber++;
        Status = DeliveryStatus.Assigned;
        UpdatedAt = assignedAt;
    }


    public void ConfirmPackagePickup(Guid droneId, Position pickupPosition, DateTimeOffset pickedUpAt)
    {
        if (Status != DeliveryStatus.Assigned)
        {
            throw new InvalidOperationException(
                "Only deliveries that are assigned can be picked up.");
        }

        if (PackageState != PackageState.AtLocation)
        {
            throw new InvalidOperationException(
                "Only deliveries with package at location can be picked up.");
        }

        if (PackagePosition == null)
        {
            throw new InvalidOperationException(
                "Package position cannot be null when confirming pickup.");
        }

        if (CarryingDroneId != null)
        {
            throw new InvalidOperationException(
                "Cannot confirm pickup while the package is already being carried by a drone.");
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }
        
        if (pickupPosition != PackagePosition)
        {
            throw new ArgumentException(
                "Pickup position does not match the package's current position.",
                nameof(pickupPosition));
        }

        if (pickedUpAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pickedUpAt),
                "Pickup timestamp cannot be older than the last update.");
        }


        Status = DeliveryStatus.PickedUp;
        PackageState = PackageState.OnDrone;
        PackagePosition = null;
        CarryingDroneId = droneId;
        UpdatedAt = pickedUpAt;
    }



    public void MarkInTransit(Guid droneId, DateTimeOffset startedAt)
    {
        if (Status != DeliveryStatus.PickedUp)
        {
            throw new InvalidOperationException(
                "Only picked up deliveries can transition to in transit.");
        }

        if (PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The package must be on a drone.");
        }

        if (PackagePosition != null)
        {
            throw new InvalidOperationException(
                "Package position must be null while being carried by a drone.");
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (CarryingDroneId != droneId)
        {
            throw new InvalidOperationException(
                "The specified drone is not carrying the package.");
        }

        if (startedAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startedAt),
                "Transit timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.InTransit;
        UpdatedAt = startedAt;
    }


    public void ConfirmDelivery(Guid droneId, Position deliveredPosition, DateTimeOffset deliveredAt)
    {
        if (Status != DeliveryStatus.InTransit)
        {
            throw new InvalidOperationException(
                "Only deliveries in transit can be completed.");
        }

        if (PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The package must be on a drone.");
        }

        if (PackagePosition != null)
        {
            throw new InvalidOperationException(
                "Package position must be null while being carried by a drone.");
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (CarryingDroneId != droneId)
        {
            throw new InvalidOperationException(
                "The specified drone is not carrying the package.");
        }

        if (deliveredPosition != Destination)
        {
            throw new ArgumentException(
                "Delivered position must match the destination.",
                nameof(deliveredPosition));
        }

        if (deliveredAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deliveredAt),
                "Delivery timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.Delivered;
        PackageState = PackageState.AtLocation;
        PackagePosition = deliveredPosition;
        CarryingDroneId = null;
        UpdatedAt = deliveredAt;
    }


    public void RejectAssignment(DateTimeOffset rejectedAt)
    {
        if (Status != DeliveryStatus.Assigned)
        {
            throw new InvalidOperationException(
                "Only assigned deliveries can have their assignment rejected.");
        }

        if (PackageState != PackageState.AtLocation)
        {
            throw new InvalidOperationException(
                "The package must be at a known location.");
        }

        if (PackagePosition == null)
        {
            throw new InvalidOperationException(
                "Package position cannot be null when rejecting an assignment.");
        }

        if (CarryingDroneId != null)
        {
            throw new InvalidOperationException(
                "Cannot reject an assignment while the package is being carried by a drone.");
        }

        if (rejectedAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rejectedAt),
                "Rejection timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.Pending;
        UpdatedAt = rejectedAt;
    }

    public void ConfirmPackageRelease(Guid droneId, Position releasePosition, DateTimeOffset releasedAt)
    {
        if (Status != DeliveryStatus.PickedUp &&
            Status != DeliveryStatus.InTransit)
        {
            throw new InvalidOperationException(
                "Only picked up or in transit deliveries can have their package released.");
        }

        if (PackageState != PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "The package must be on a drone.");
        }

        if (PackagePosition != null)
        {
            throw new InvalidOperationException(
                "Package position must be null while being carried by a drone.");
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (CarryingDroneId != droneId)
        {
            throw new InvalidOperationException(
                "The specified drone is not carrying the package.");
        }

        if (releasedAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(releasedAt),
                "Release timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.AtTransferPoint;
        PackageState = PackageState.AtLocation;
        PackagePosition = releasePosition;
        CarryingDroneId = null;
        UpdatedAt = releasedAt;
    }


    public void MarkRecoveryRequired(DateTimeOffset recoveryRequiredAt)
    {
        if (Status != DeliveryStatus.Assigned &&
            Status != DeliveryStatus.PickedUp &&
            Status != DeliveryStatus.InTransit)
        {
            throw new InvalidOperationException(
                "Only assigned, picked up or in transit deliveries can require recovery.");
        }

        if (recoveryRequiredAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recoveryRequiredAt),
                "Recovery timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.RecoveryRequired;
        PackageState = PackageState.Unknown;
        PackagePosition = null;
        CarryingDroneId = null;
        UpdatedAt = recoveryRequiredAt;
    }

    public void ConfirmRecoveryAtLocation(Position packagePosition, DateTimeOffset recoveredAt)
    {
        if (Status != DeliveryStatus.RecoveryRequired)
        {
            throw new InvalidOperationException(
                "Only deliveries requiring recovery can be recovered.");
        }

        if (PackageState != PackageState.Unknown)
        {
            throw new InvalidOperationException(
                "Package custody must be unknown before confirming recovery.");
        }

        if (recoveredAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recoveredAt),
                "Recovery timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.Pending;
        PackageState = PackageState.AtLocation;
        PackagePosition = packagePosition;
        CarryingDroneId = null;
        UpdatedAt = recoveredAt;
    }

    public void ConfirmRecoveryOnDrone(Guid droneId, DateTimeOffset recoveredAt)
    {
        if (Status != DeliveryStatus.RecoveryRequired)
        {
            throw new InvalidOperationException(
                "Only deliveries requiring recovery can be recovered.");
        }

        if (PackageState != PackageState.Unknown)
        {
            throw new InvalidOperationException(
                "Package custody must be unknown before confirming recovery.");
        }

        if (droneId == Guid.Empty)
        {
            throw new ArgumentException(
                "Drone ID cannot be empty.",
                nameof(droneId));
        }

        if (recoveredAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(recoveredAt),
                "Recovery timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.InTransit;
        PackageState = PackageState.OnDrone;
        PackagePosition = null;
        CarryingDroneId = droneId;
        UpdatedAt = recoveredAt;
    }

    public void MarkFailed(DateTimeOffset failedAt)
    {
        if (Status == DeliveryStatus.Delivered ||
            Status == DeliveryStatus.Failed)
        {
            throw new InvalidOperationException(
                "A completed or already failed delivery cannot be marked as failed.");
        }

        if (PackageState == PackageState.OnDrone)
        {
            throw new InvalidOperationException(
                "Cannot permanently fail a delivery while its package is being carried by a drone.");
        }

        if (failedAt < UpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(failedAt),
                "Failure timestamp cannot be older than the last update.");
        }

        Status = DeliveryStatus.Failed;
        UpdatedAt = failedAt;
    }
}