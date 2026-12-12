using DroneWorker.Domain.Entities;
using DroneWorker.Domain.Enums;
using DroneWorker.Domain.ValueObjects;

namespace DroneWorker.UnitTests;

public class MissionCheckpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static readonly Position Pickup = new(2, 3);
    private static readonly Position Destination = new(8, 7);

    private static MissionCheckpoint CreateMission()
    {
        return new MissionCheckpoint(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            Pickup,
            Destination,
            Now);
    }

    private static MissionCheckpoint CreateActiveMission()
    {
        var mission = CreateMission();

        mission.Activate(Now);

        return mission;
    }

    private static MissionCheckpoint CreateMissionWithPackage()
    {
        var mission = CreateActiveMission();

        mission.PickUpPackage(Pickup, Now);

        return mission;
    }

    [Fact]
    public void Constructor_ShouldInitializeAcceptedMission()
    {
        var mission = CreateMission();

        Assert.NotEqual(Guid.Empty, mission.DroneId);
        Assert.NotEqual(Guid.Empty, mission.AssignmentId);
        Assert.NotEqual(Guid.Empty, mission.DeliveryId);
        Assert.Equal(1, mission.AssignmentNumber);
        Assert.Equal(Pickup, mission.Pickup);
        Assert.Equal(Destination, mission.Destination);
        Assert.Equal(MissionStatus.Accepted, mission.Status);
        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
        Assert.Equal(0L, mission.EventNumber);
        Assert.Equal(Now, mission.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidAssignmentNumber_ShouldThrowException(
        int assignmentNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new MissionCheckpoint(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                assignmentNumber,
                Pickup,
                Destination,
                Now));
    }

    [Fact]
    public void Constructor_WithEmptyDroneId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new MissionCheckpoint(
                Guid.Empty,
                Guid.NewGuid(),
                Guid.NewGuid(),
                1,
                Pickup,
                Destination,
                Now));
    }

    [Fact]
    public void Constructor_WithEmptyAssignmentId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new MissionCheckpoint(
                Guid.NewGuid(),
                Guid.Empty,
                Guid.NewGuid(),
                1,
                Pickup,
                Destination,
                Now));
    }

    [Fact]
    public void Constructor_WithEmptyDeliveryId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new MissionCheckpoint(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.Empty,
                1,
                Pickup,
                Destination,
                Now));
    }

    [Fact]
    public void Activate_ShouldTransitionToActive()
    {
        var mission = CreateMission();

        mission.Activate(Now.AddSeconds(1));

        Assert.Equal(MissionStatus.Active, mission.Status);
        Assert.Equal(Now.AddSeconds(1), mission.UpdatedAt);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.Activate(Now));
    }

    [Fact]
    public void PickUpPackage_ShouldTransferPackageToDrone()
    {
        var mission = CreateActiveMission();

        mission.PickUpPackage(Pickup, Now);

        Assert.Equal(PackageState.OnDrone, mission.PackageState);
        Assert.Null(mission.PackagePosition);
        Assert.Equal(MissionStatus.Active, mission.Status);
    }

    [Fact]
    public void PickUpPackage_WhenNotActive_ShouldThrowException()
    {
        var mission = CreateMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.PickUpPackage(Pickup, Now));
    }

    [Fact]
    public void PickUpPackage_AtWrongPosition_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.PickUpPackage(
                new Position(0, 0), Now));

        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
    }

    [Fact]
    public void PickUpPackage_WhenAlreadyCarrying_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();

        Assert.Throws<InvalidOperationException>(
            () => mission.PickUpPackage(Pickup, Now));

        Assert.Equal(PackageState.OnDrone, mission.PackageState);
    }

    [Fact]
    public void CompleteDelivery_ShouldMarkPackageAsDelivered()
    {
        var mission = CreateMissionWithPackage();

        mission.CompleteDelivery(
            Destination, Now.AddSeconds(10));

        Assert.Equal(MissionStatus.Completed, mission.Status);
        Assert.Equal(PackageState.Delivered, mission.PackageState);
        Assert.Equal(Destination, mission.PackagePosition);
        Assert.Equal(Now.AddSeconds(10), mission.UpdatedAt);
        Assert.True(mission.IsTerminal());
    }

    [Fact]
    public void CompleteDelivery_WithoutPackage_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.CompleteDelivery(Destination, Now));
    }

    [Fact]
    public void CompleteDelivery_AtWrongPosition_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();

        Assert.Throws<InvalidOperationException>(
            () => mission.CompleteDelivery(
                new Position(0, 0), Now));

        Assert.Equal(MissionStatus.Active, mission.Status);
        Assert.Equal(PackageState.OnDrone, mission.PackageState);
    }

    [Fact]
    public void ReleasePackage_ShouldTerminateMissionAndPreserveLocation()
    {
        var mission = CreateMissionWithPackage();
        var transferPoint = new Position(5, 4);

        mission.ReleasePackage(transferPoint, Now);

        Assert.Equal(MissionStatus.Released, mission.Status);
        Assert.Equal(PackageState.Released, mission.PackageState);
        Assert.Equal(transferPoint, mission.PackagePosition);
        Assert.True(mission.IsTerminal());
    }

    [Fact]
    public void ReleasePackage_WhenStopped_ShouldSucceed()
    {
        var mission = CreateMissionWithPackage();
        var transferPoint = new Position(5, 4);

        mission.Stop(Now);
        mission.ReleasePackage(transferPoint, Now);

        Assert.Equal(MissionStatus.Released, mission.Status);
        Assert.Equal(PackageState.Released, mission.PackageState);
        Assert.Equal(transferPoint, mission.PackagePosition);
    }

    [Fact]
    public void ReleasePackage_WithoutPackage_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.ReleasePackage(
                new Position(5, 4), Now));

        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
    }

    [Fact]
    public void Stop_BeforePickup_ShouldPreservePackageLocation()
    {
        var mission = CreateActiveMission();

        mission.Stop(Now);

        Assert.Equal(MissionStatus.Stopped, mission.Status);
        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
        Assert.False(mission.IsTerminal());
    }

    [Fact]
    public void Stop_WhileCarryingPackage_ShouldPreserveCustody()
    {
        var mission = CreateMissionWithPackage();

        mission.Stop(Now);

        Assert.Equal(MissionStatus.Stopped, mission.Status);
        Assert.Equal(PackageState.OnDrone, mission.PackageState);
        Assert.Null(mission.PackagePosition);
        Assert.False(mission.IsTerminal());
    }

    [Fact]
    public void Stop_WhenAccepted_ShouldSucceed()
    {
        var mission = CreateMission();

        mission.Stop(Now);

        Assert.Equal(MissionStatus.Stopped, mission.Status);
    }

    [Fact]
    public void Resume_BeforePickup_ShouldRestoreActiveMission()
    {
        var mission = CreateActiveMission();

        mission.Stop(Now);
        mission.Resume(Now);

        Assert.Equal(MissionStatus.Active, mission.Status);
        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
    }

    [Fact]
    public void Resume_WithPackage_ShouldPreserveAssignmentAndEventNumber()
    {
        var mission = CreateMissionWithPackage();
        var assignmentId = mission.AssignmentId;

        mission.IncrementEventNumber(Now);
        mission.IncrementEventNumber(Now);

        mission.Stop(Now);
        mission.Resume(Now);

        Assert.Equal(MissionStatus.Active, mission.Status);
        Assert.Equal(PackageState.OnDrone, mission.PackageState);
        Assert.Equal(assignmentId, mission.AssignmentId);
        Assert.Equal(1, mission.AssignmentNumber);
        Assert.Equal(2L, mission.EventNumber);
    }

    [Fact]
    public void Resume_WhenNotStopped_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.Resume(Now));
    }

    [Fact]
    public void Resume_WhenCompleted_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();
        mission.CompleteDelivery(Destination, Now);

        Assert.Throws<InvalidOperationException>(
            () => mission.Resume(Now));
    }

    [Fact]
    public void Resume_WhenReleased_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();
        mission.ReleasePackage(new Position(5, 4), Now);

        Assert.Throws<InvalidOperationException>(
            () => mission.Resume(Now));
    }

    [Fact]
    public void Reject_ShouldTerminateAcceptedMission()
    {
        var mission = CreateMission();

        mission.Reject(Now);

        Assert.Equal(MissionStatus.Rejected, mission.Status);
        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
        Assert.True(mission.IsTerminal());
    }

    [Fact]
    public void Reject_WhenActive_ShouldThrowException()
    {
        var mission = CreateActiveMission();

        Assert.Throws<InvalidOperationException>(
            () => mission.Reject(Now));
    }

    [Fact]
    public void MarkFailed_BeforePickup_ShouldTerminateMission()
    {
        var mission = CreateActiveMission();

        mission.MarkFailed(Now);

        Assert.Equal(MissionStatus.Failed, mission.Status);
        Assert.Equal(PackageState.NotPickedUp, mission.PackageState);
        Assert.Equal(Pickup, mission.PackagePosition);
        Assert.True(mission.IsTerminal());
    }

    [Fact]
    public void MarkFailed_WhileCarryingPackage_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();

        Assert.Throws<InvalidOperationException>(
            () => mission.MarkFailed(Now));

        Assert.Equal(MissionStatus.Active, mission.Status);
        Assert.Equal(PackageState.OnDrone, mission.PackageState);
    }

    [Fact]
    public void MarkFailed_WhenCompleted_ShouldThrowException()
    {
        var mission = CreateMissionWithPackage();
        mission.CompleteDelivery(Destination, Now);

        Assert.Throws<InvalidOperationException>(
            () => mission.MarkFailed(Now));
    }

    [Fact]
    public void IncrementEventNumber_ShouldIncreaseSequentially()
    {
        var mission = CreateMission();

        Assert.Equal(1L,
            mission.IncrementEventNumber(Now));

        Assert.Equal(2L,
            mission.IncrementEventNumber(Now.AddSeconds(1)));

        Assert.Equal(3L,
            mission.IncrementEventNumber(Now.AddSeconds(2)));

        Assert.Equal(3L, mission.EventNumber);
        Assert.Equal(Now.AddSeconds(2), mission.UpdatedAt);
    }

    [Fact]
    public void IncrementEventNumber_AfterCompletion_ShouldSucceed()
    {
        var mission = CreateMissionWithPackage();

        mission.CompleteDelivery(Destination, Now);

        var eventNumber = mission.IncrementEventNumber(Now);

        Assert.Equal(1L, eventNumber);
        Assert.Equal(MissionStatus.Completed, mission.Status);
    }

    [Fact]
    public void Activate_WithOlderTimestamp_ShouldThrowException()
    {
        var mission = CreateMission();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => mission.Activate(Now.AddSeconds(-1)));

        Assert.Equal(MissionStatus.Accepted, mission.Status);
        Assert.Equal(Now, mission.UpdatedAt);
    }

    [Fact]
    public void IncrementEventNumber_WithOlderTimestamp_ShouldThrowException()
    {
        var mission = CreateMission();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => mission.IncrementEventNumber(
                Now.AddSeconds(-1)));

        Assert.Equal(0L, mission.EventNumber);
        Assert.Equal(Now, mission.UpdatedAt);
    }

    [Fact]
    public void Mission_ShouldCompleteNormalLifecycle()
    {
        var mission = CreateMission();

        Assert.Equal(1L,
            mission.IncrementEventNumber(Now));

        mission.Activate(Now);

        mission.PickUpPackage(Pickup, Now.AddSeconds(5));

        Assert.Equal(2L,
            mission.IncrementEventNumber(Now.AddSeconds(5)));

        mission.CompleteDelivery(
            Destination, Now.AddSeconds(15));

        Assert.Equal(3L,
            mission.IncrementEventNumber(Now.AddSeconds(15)));

        Assert.Equal(MissionStatus.Completed, mission.Status);
        Assert.Equal(PackageState.Delivered, mission.PackageState);
        Assert.Equal(Destination, mission.PackagePosition);
        Assert.Equal(3L, mission.EventNumber);
        Assert.True(mission.IsTerminal());
    }
}