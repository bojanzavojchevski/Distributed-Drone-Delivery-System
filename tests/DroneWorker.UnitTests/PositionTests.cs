using DroneWorker.Domain.ValueObjects;

namespace DroneWorker.UnitTests;

public class PositionTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(9, 9)]
    [InlineData(3, 5)]
    [InlineData(0, 9)]
    [InlineData(9, 0)]
    public void Constructor_WithValidCoordinates_ShouldCreatePosition(
        int x, int y)
    {
        var position = new Position(x, y);

        Assert.Equal(x, position.X);
        Assert.Equal(y, position.Y);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(10, 0)]
    [InlineData(0, 10)]
    [InlineData(10, 10)]
    public void Constructor_WithInvalidCoordinates_ShouldThrowException(
        int x, int y)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Position(x, y));
    }

    [Theory]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(0, 0, 3, 4, 7)]
    [InlineData(3, 4, 0, 0, 7)]
    [InlineData(0, 0, 9, 9, 18)]
    [InlineData(2, 2, 2, 7, 5)]
    [InlineData(2, 2, 7, 2, 5)]
    public void DistanceTo_ShouldReturnManhattanDistance(
        int x1, int y1,
        int x2, int y2,
        int expectedDistance)
    {
        var first = new Position(x1, y1);
        var second = new Position(x2, y2);

        Assert.Equal(expectedDistance,
            first.DistanceTo(second));
    }

    [Fact]
    public void Positions_WithSameCoordinates_ShouldBeEqual()
    {
        var first = new Position(3, 5);
        var second = new Position(3, 5);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Positions_WithDifferentCoordinates_ShouldNotBeEqual()
    {
        var first = new Position(3, 5);
        var second = new Position(5, 3);

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData(3, 3, 7, 3, 4, 3)]
    [InlineData(3, 3, 0, 3, 2, 3)]
    [InlineData(3, 3, 3, 7, 3, 4)]
    [InlineData(3, 3, 3, 0, 3, 2)]
    public void MoveTowards_ShouldMoveOneCellInCorrectDirection(
        int startX, int startY,
        int destinationX, int destinationY,
        int expectedX, int expectedY)
    {
        var position = new Position(startX, startY);
        var destination = new Position(destinationX, destinationY);

        var result = position.MoveTowards(destination);

        Assert.Equal(
            new Position(expectedX, expectedY), result);
    }

    [Fact]
    public void MoveTowards_WhenBothCoordinatesDiffer_ShouldMoveHorizontallyFirst()
    {
        var position = new Position(2, 2);
        var destination = new Position(7, 6);

        var result = position.MoveTowards(destination);

        Assert.Equal(new Position(3, 2), result);
    }

    [Fact]
    public void MoveTowards_WhenAlreadyAtDestination_ShouldReturnSamePosition()
    {
        var position = new Position(5, 5);

        var result = position.MoveTowards(position);

        Assert.Equal(position, result);
    }

    [Fact]
    public void MoveTowards_ShouldNotModifyOriginalPosition()
    {
        var position = new Position(2, 2);

        var result = position.MoveTowards(new Position(7, 6));

        Assert.Equal(new Position(2, 2), position);
        Assert.Equal(new Position(3, 2), result);
    }

    [Theory]
    [InlineData(0, 0, 9, 9)]
    [InlineData(9, 9, 0, 0)]
    [InlineData(2, 3, 8, 7)]
    [InlineData(8, 7, 2, 3)]
    [InlineData(0, 9, 9, 0)]
    public void MoveTowards_ShouldReachDestinationInManhattanDistanceSteps(
        int startX, int startY,
        int destinationX, int destinationY)
    {
        var position = new Position(startX, startY);
        var destination = new Position(destinationX, destinationY);

        var expectedSteps = position.DistanceTo(destination);

        for (int i = 0; i < expectedSteps; i++)
        {
            var previousDistance = position.DistanceTo(destination);

            position = position.MoveTowards(destination);

            Assert.Equal(
                previousDistance - 1,
                position.DistanceTo(destination));
        }

        Assert.Equal(destination, position);
    }
}