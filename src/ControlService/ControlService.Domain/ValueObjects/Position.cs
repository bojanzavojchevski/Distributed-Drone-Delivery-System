using ControlService.Domain.Constants;

namespace ControlService.Domain.ValueObjects;

public readonly record struct Position
{
    public int X { get; private init; }
    public int Y { get; private init; }

    public Position(int x, int y)
    {
        if (x < 0 || x >= CityGrid.Width)
        {
            throw new ArgumentOutOfRangeException(
                nameof(x), 
                $"X coordinate must be between 0 and {CityGrid.Width - 1}.");
        }

        if (y < 0 || y >= CityGrid.Height)
        {
            throw new ArgumentOutOfRangeException(
                nameof(y),
                $"Y coordinate must be between 0 and {CityGrid.Height - 1}.");
        }

        X = x;
        Y = y;
    }

    public int DistanceTo(Position other)
    {
        return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
    }
}