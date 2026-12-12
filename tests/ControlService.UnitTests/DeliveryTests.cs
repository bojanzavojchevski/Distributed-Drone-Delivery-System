using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.UnitTests;

public class DeliveryTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly Position Pickup = new(2, 3);
    private static readonly Position Destination = new(8, 7);

    private static Delivery CreateDelivery()
    {
        return new Delivery(
            Guid.NewGuid(), Pickup, Destination, Now);
    }

    private static Delivery CreateInTransitDelivery(Guid droneId)
    {
        var delivery = CreateDelivery();

        delivery.Assign(Now);
        delivery.ConfirmPackagePickup(droneId, Pickup, Now);
        delivery.MarkInTransit(droneId, Now);

        return delivery;
    }

    [Fact]
    public void Constructor_ShouldInitializePendingDelivery()
    {
        var delivery = CreateDelivery();

        Assert.Equal(DeliveryStatus.Pending, delivery.Status);
        Assert.Equal(0, delivery.AssignmentNumber);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(Pickup, delivery.PackagePosition);
        Assert.Null(delivery.CarryingDroneId);
        Assert.Equal(Now, delivery.CreatedAt);
        Assert.Equal(Now, delivery.UpdatedAt);
    }

    [Fact]
    public void Constructor_WithEmptyId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new Delivery(
                Guid.Empty, Pickup, Destination, Now));
    }

    [Fact]
    public void Constructor_WithSamePickupAndDestination_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new Delivery(
                Guid.NewGuid(), Pickup, Pickup, Now));
    }

    [Fact]
    public void Assign_ShouldIncrementAssignmentNumber()
    {
        var delivery = CreateDelivery();

        delivery.Assign(Now.AddSeconds(1));

        Assert.Equal(DeliveryStatus.Assigned, delivery.Status);
        Assert.Equal(1, delivery.AssignmentNumber);
        Assert.Equal(Now.AddSeconds(1), delivery.UpdatedAt);
    }

    [Fact]
    public void Assign_WhenAlreadyAssigned_ShouldThrowException()
    {
        var delivery = CreateDelivery();
        delivery.Assign(Now);

        Assert.Throws<InvalidOperationException>(
            () => delivery.Assign(Now));

        Assert.Equal(1, delivery.AssignmentNumber);
    }

    [Fact]
    public void ConfirmPackagePickup_ShouldTransferCustodyToDrone()
    {
        var delivery = CreateDelivery();
        var droneId = Guid.NewGuid();

        delivery.Assign(Now);
        delivery.ConfirmPackagePickup(droneId, Pickup, Now);

        Assert.Equal(DeliveryStatus.PickedUp, delivery.Status);
        Assert.Equal(PackageState.OnDrone, delivery.PackageState);
        Assert.Equal(droneId, delivery.CarryingDroneId);
        Assert.Null(delivery.PackagePosition);
    }

    [Fact]
    public void ConfirmPackagePickup_AtWrongPosition_ShouldThrowException()
    {
        var delivery = CreateDelivery();
        delivery.Assign(Now);

        Assert.Throws<ArgumentException>(
            () => delivery.ConfirmPackagePickup(
                Guid.NewGuid(), new Position(0, 0), Now));

        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(Pickup, delivery.PackagePosition);
    }

    [Fact]
    public void ConfirmPackagePickup_WhenAlreadyPickedUp_ShouldThrowException()
    {
        var delivery = CreateDelivery();
        var droneId = Guid.NewGuid();

        delivery.Assign(Now);
        delivery.ConfirmPackagePickup(droneId, Pickup, Now);

        Assert.Throws<InvalidOperationException>(
            () => delivery.ConfirmPackagePickup(
                droneId, Pickup, Now));
    }

    [Fact]
    public void MarkInTransit_WithWrongDrone_ShouldThrowException()
    {
        var delivery = CreateDelivery();

        delivery.Assign(Now);
        delivery.ConfirmPackagePickup(
            Guid.NewGuid(), Pickup, Now);

        Assert.Throws<InvalidOperationException>(
            () => delivery.MarkInTransit(Guid.NewGuid(), Now));
    }

    [Fact]
    public void ConfirmDelivery_AtWrongDestination_ShouldThrowException()
    {
        var droneId = Guid.NewGuid();
        var delivery = CreateInTransitDelivery(droneId);

        Assert.Throws<ArgumentException>(
            () => delivery.ConfirmDelivery(
                droneId, new Position(0, 0), Now));

        Assert.Equal(DeliveryStatus.InTransit, delivery.Status);
        Assert.Equal(PackageState.OnDrone, delivery.PackageState);
    }

    [Fact]
    public void ConfirmDelivery_WithWrongDrone_ShouldThrowException()
    {
        var delivery = CreateInTransitDelivery(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(
            () => delivery.ConfirmDelivery(
                Guid.NewGuid(), Destination, Now));
    }

    [Fact]
    public void Delivery_ShouldCompleteNormalLifecycle()
    {
        var droneId = Guid.NewGuid();
        var delivery = CreateInTransitDelivery(droneId);

        delivery.ConfirmDelivery(
            droneId, Destination, Now.AddSeconds(10));

        Assert.Equal(DeliveryStatus.Delivered, delivery.Status);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(Destination, delivery.PackagePosition);
        Assert.Null(delivery.CarryingDroneId);
        Assert.Equal(1, delivery.AssignmentNumber);
    }

    [Fact]
    public void RejectAssignment_ShouldReturnDeliveryToPending()
    {
        var delivery = CreateDelivery();

        delivery.Assign(Now);
        delivery.RejectAssignment(Now);

        Assert.Equal(DeliveryStatus.Pending, delivery.Status);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(Pickup, delivery.PackagePosition);
        Assert.Equal(1, delivery.AssignmentNumber);

        delivery.Assign(Now);

        Assert.Equal(2, delivery.AssignmentNumber);
    }

    [Fact]
    public void ConfirmPackageRelease_ShouldAllowAnotherDroneToTakeOver()
    {
        var firstDroneId = Guid.NewGuid();
        var secondDroneId = Guid.NewGuid();

        var delivery = CreateInTransitDelivery(firstDroneId);
        var transferPoint = new Position(5, 4);

        delivery.ConfirmPackageRelease(
            firstDroneId, transferPoint, Now);

        Assert.Equal(DeliveryStatus.AtTransferPoint, delivery.Status);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(transferPoint, delivery.PackagePosition);
        Assert.Null(delivery.CarryingDroneId);

        delivery.Assign(Now);

        Assert.Equal(2, delivery.AssignmentNumber);

        delivery.ConfirmPackagePickup(
            secondDroneId, transferPoint, Now);

        delivery.MarkInTransit(secondDroneId, Now);

        delivery.ConfirmDelivery(
            secondDroneId, Destination, Now);

        Assert.Equal(DeliveryStatus.Delivered, delivery.Status);
        Assert.Equal(Destination, delivery.PackagePosition);
        Assert.Equal(Pickup, delivery.Pickup);
        Assert.Equal(2, delivery.AssignmentNumber);
    }

    [Fact]
    public void MarkRecoveryRequired_ShouldMakePackageCustodyUnknown()
    {
        var delivery = CreateInTransitDelivery(Guid.NewGuid());

        delivery.MarkRecoveryRequired(Now);

        Assert.Equal(DeliveryStatus.RecoveryRequired, delivery.Status);
        Assert.Equal(PackageState.Unknown, delivery.PackageState);
        Assert.Null(delivery.PackagePosition);
        Assert.Null(delivery.CarryingDroneId);

        Assert.Throws<InvalidOperationException>(
            () => delivery.Assign(Now));
    }

    [Fact]
    public void ConfirmRecoveryAtLocation_ShouldAllowReassignment()
    {
        var delivery = CreateInTransitDelivery(Guid.NewGuid());
        var recoveredPosition = new Position(4, 5);

        delivery.MarkRecoveryRequired(Now);

        delivery.ConfirmRecoveryAtLocation(
            recoveredPosition, Now);

        Assert.Equal(DeliveryStatus.Pending, delivery.Status);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(recoveredPosition, delivery.PackagePosition);
        Assert.Null(delivery.CarryingDroneId);

        delivery.Assign(Now);

        Assert.Equal(2, delivery.AssignmentNumber);
    }

    [Fact]
    public void ConfirmRecoveryOnDrone_ShouldPreserveAssignmentNumber()
    {
        var droneId = Guid.NewGuid();
        var delivery = CreateInTransitDelivery(droneId);

        delivery.MarkRecoveryRequired(Now);
        delivery.ConfirmRecoveryOnDrone(droneId, Now);

        Assert.Equal(DeliveryStatus.InTransit, delivery.Status);
        Assert.Equal(PackageState.OnDrone, delivery.PackageState);
        Assert.Equal(droneId, delivery.CarryingDroneId);
        Assert.Null(delivery.PackagePosition);
        Assert.Equal(1, delivery.AssignmentNumber);
    }

    [Fact]
    public void MarkFailed_WhenCarryingPackage_ShouldThrowException()
    {
        var delivery = CreateInTransitDelivery(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(
            () => delivery.MarkFailed(Now));

        Assert.Equal(DeliveryStatus.InTransit, delivery.Status);
        Assert.Equal(PackageState.OnDrone, delivery.PackageState);
    }

    [Fact]
    public void MarkFailed_ShouldPreventFurtherAssignment()
    {
        var delivery = CreateDelivery();

        delivery.MarkFailed(Now);

        Assert.Equal(DeliveryStatus.Failed, delivery.Status);
        Assert.Equal(PackageState.AtLocation, delivery.PackageState);
        Assert.Equal(Pickup, delivery.PackagePosition);

        Assert.Throws<InvalidOperationException>(
            () => delivery.Assign(Now));
    }

    [Fact]
    public void Assign_WithOlderTimestamp_ShouldThrowException()
    {
        var delivery = CreateDelivery();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => delivery.Assign(Now.AddSeconds(-1)));

        Assert.Equal(DeliveryStatus.Pending, delivery.Status);
        Assert.Equal(0, delivery.AssignmentNumber);
        Assert.Equal(Now, delivery.UpdatedAt);
    }
}