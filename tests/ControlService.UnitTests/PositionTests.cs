using ControlService.Domain.ValueObjects;

namespace ControlService.UnitTests;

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

        var distance = first.DistanceTo(second);

        Assert.Equal(expectedDistance, distance);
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
}