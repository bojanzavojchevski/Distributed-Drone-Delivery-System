using ControlService.Domain.Entities;
using ControlService.Domain.Enums;
using ControlService.Domain.ValueObjects;

namespace ControlService.UnitTests;

public class DeliveryAssignmentTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static DeliveryAssignment CreateAssignment()
    {
        return new DeliveryAssignment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            new Position(2, 3),
            new Position(8, 7),
            Now);
    }

    private static DeliveryAssignment CreateActiveAssignment()
    {
        var assignment = CreateAssignment();

        assignment.Accept();
        assignment.Activate();

        return assignment;
    }

    [Fact]
    public void Constructor_ShouldInitializeReservedAssignment()
    {
        var assignment = CreateAssignment();

        Assert.Equal(AssignmentStatus.Reserved, assignment.Status);
        Assert.Equal(1, assignment.AssignmentNumber);
        Assert.Equal(0L, assignment.LastProcessedEventNumber);
        Assert.Equal(Now, assignment.CreatedAt);
        Assert.Null(assignment.FinishedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidAssignmentNumber_ShouldThrowException(
        int assignmentNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DeliveryAssignment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                assignmentNumber,
                new Position(2, 3),
                new Position(8, 7),
                Now));
    }

    [Fact]
    public void Constructor_WithEmptyId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(
            () => new DeliveryAssignment(
                Guid.Empty,
                Guid.NewGuid(),
                Guid.NewGuid(),
                1,
                new Position(2, 3),
                new Position(8, 7),
                Now));
    }

    [Fact]
    public void Assignment_ShouldCompleteNormalLifecycle()
    {
        var assignment = CreateAssignment();

        assignment.Accept();
        Assert.Equal(AssignmentStatus.Accepted, assignment.Status);

        assignment.Activate();
        Assert.Equal(AssignmentStatus.Active, assignment.Status);

        assignment.Complete(Now.AddSeconds(10));

        Assert.Equal(AssignmentStatus.Completed, assignment.Status);
        Assert.Equal(Now.AddSeconds(10), assignment.FinishedAt);
    }

    [Fact]
    public void Accept_WhenAlreadyAccepted_ShouldThrowException()
    {
        var assignment = CreateAssignment();
        assignment.Accept();

        Assert.Throws<InvalidOperationException>(
            () => assignment.Accept());
    }

    [Fact]
    public void Activate_WhenNotAccepted_ShouldThrowException()
    {
        var assignment = CreateAssignment();

        Assert.Throws<InvalidOperationException>(
            () => assignment.Activate());

        Assert.Equal(AssignmentStatus.Reserved, assignment.Status);
    }

    [Fact]
    public void Complete_WhenNotActive_ShouldThrowException()
    {
        var assignment = CreateAssignment();

        Assert.Throws<InvalidOperationException>(
            () => assignment.Complete(Now));

        Assert.Null(assignment.FinishedAt);
    }

    [Fact]
    public void Reject_ShouldFinishReservedAssignment()
    {
        var assignment = CreateAssignment();

        assignment.Reject(Now.AddSeconds(1));

        Assert.Equal(AssignmentStatus.Rejected, assignment.Status);
        Assert.Equal(Now.AddSeconds(1), assignment.FinishedAt);
    }

    [Fact]
    public void Reject_WhenActive_ShouldThrowException()
    {
        var assignment = CreateActiveAssignment();

        Assert.Throws<InvalidOperationException>(
            () => assignment.Reject(Now));

        Assert.Equal(AssignmentStatus.Active, assignment.Status);
    }

    [Fact]
    public void Release_ShouldFinishActiveAssignment()
    {
        var assignment = CreateActiveAssignment();

        assignment.Release(Now.AddSeconds(5));

        Assert.Equal(AssignmentStatus.Released, assignment.Status);
        Assert.Equal(Now.AddSeconds(5), assignment.FinishedAt);
    }

    [Fact]
    public void MarkUncertain_ShouldPreserveUnfinishedAssignment()
    {
        var assignment = CreateActiveAssignment();

        assignment.MarkUncertain();

        Assert.Equal(AssignmentStatus.Uncertain, assignment.Status);
        Assert.Null(assignment.FinishedAt);
    }

    [Fact]
    public void MarkUncertain_WhenCompleted_ShouldThrowException()
    {
        var assignment = CreateActiveAssignment();
        assignment.Complete(Now);

        Assert.Throws<InvalidOperationException>(
            () => assignment.MarkUncertain());

        Assert.Equal(AssignmentStatus.Completed, assignment.Status);
    }

    [Theory]
    [InlineData(AssignmentStatus.Reserved)]
    [InlineData(AssignmentStatus.Accepted)]
    [InlineData(AssignmentStatus.Active)]
    public void RestoreOperationalStatus_ShouldRestoreUncertainAssignment(
        AssignmentStatus status)
    {
        var assignment = CreateAssignment();
        assignment.MarkUncertain();

        assignment.RestoreOperationalStatus(status);

        Assert.Equal(status, assignment.Status);
        Assert.Null(assignment.FinishedAt);
    }

    [Theory]
    [InlineData(AssignmentStatus.Completed)]
    [InlineData(AssignmentStatus.Rejected)]
    [InlineData(AssignmentStatus.Released)]
    [InlineData(AssignmentStatus.Uncertain)]
    [InlineData((AssignmentStatus)999)]
    public void RestoreOperationalStatus_WithInvalidStatus_ShouldThrowException(
        AssignmentStatus status)
    {
        var assignment = CreateAssignment();
        assignment.MarkUncertain();

        Assert.Throws<ArgumentException>(
            () => assignment.RestoreOperationalStatus(status));

        Assert.Equal(AssignmentStatus.Uncertain, assignment.Status);
    }

    [Fact]
    public void RestoreOperationalStatus_WhenNotUncertain_ShouldThrowException()
    {
        var assignment = CreateAssignment();

        Assert.Throws<InvalidOperationException>(
            () => assignment.RestoreOperationalStatus(
                AssignmentStatus.Active));
    }

    [Fact]
    public void Complete_WhenUncertain_ShouldFinishAssignment()
    {
        var assignment = CreateActiveAssignment();
        assignment.MarkUncertain();

        assignment.Complete(Now);

        Assert.Equal(AssignmentStatus.Completed, assignment.Status);
        Assert.Equal(Now, assignment.FinishedAt);
    }

    [Fact]
    public void Complete_WithOlderTimestamp_ShouldThrowException()
    {
        var assignment = CreateActiveAssignment();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => assignment.Complete(Now.AddSeconds(-1)));

        Assert.Equal(AssignmentStatus.Active, assignment.Status);
        Assert.Null(assignment.FinishedAt);
    }

    [Fact]
    public void RecordProcessedEvent_ShouldAdvanceEventNumber()
    {
        var assignment = CreateAssignment();

        assignment.RecordProcessedEvent(1);
        assignment.RecordProcessedEvent(2);
        assignment.RecordProcessedEvent(3);

        Assert.Equal(3L, assignment.LastProcessedEventNumber);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void IsEventAlreadyProcessed_ShouldDetectOlderAndDuplicateEvents(
        long eventNumber)
    {
        var assignment = CreateAssignment();

        assignment.RecordProcessedEvent(1);
        assignment.RecordProcessedEvent(2);
        assignment.RecordProcessedEvent(3);

        Assert.True(
            assignment.IsEventAlreadyProcessed(eventNumber));
    }

    [Fact]
    public void IsEventAlreadyProcessed_WithNewEvent_ShouldReturnFalse()
    {
        var assignment = CreateAssignment();
        assignment.RecordProcessedEvent(1);

        Assert.False(assignment.IsEventAlreadyProcessed(2));
    }

    [Fact]
    public void ValidateNextEventNumber_WithExpectedNumber_ShouldSucceed()
    {
        var assignment = CreateAssignment();
        assignment.RecordProcessedEvent(1);

        assignment.ValidateNextEventNumber(2);

        Assert.Equal(1L, assignment.LastProcessedEventNumber);
    }

    [Fact]
    public void RecordProcessedEvent_WithDuplicateNumber_ShouldThrowException()
    {
        var assignment = CreateAssignment();
        assignment.RecordProcessedEvent(1);

        Assert.Throws<InvalidOperationException>(
            () => assignment.RecordProcessedEvent(1));

        Assert.Equal(1L, assignment.LastProcessedEventNumber);
    }

    [Fact]
    public void RecordProcessedEvent_WithSequenceGap_ShouldThrowException()
    {
        var assignment = CreateAssignment();
        assignment.RecordProcessedEvent(1);

        Assert.Throws<InvalidOperationException>(
            () => assignment.RecordProcessedEvent(3));

        Assert.Equal(1L, assignment.LastProcessedEventNumber);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RecordProcessedEvent_WithInvalidNumber_ShouldThrowException(
        long eventNumber)
    {
        var assignment = CreateAssignment();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => assignment.RecordProcessedEvent(eventNumber));

        Assert.Equal(0L, assignment.LastProcessedEventNumber);
    }
}