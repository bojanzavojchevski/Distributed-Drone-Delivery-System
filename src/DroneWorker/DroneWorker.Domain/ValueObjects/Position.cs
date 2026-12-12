using DroneWorker.Domain.Constants;

namespace DroneWorker.Domain.ValueObjects;

public readonly record struct Position
{
    public int X { get; }
    public int Y { get; }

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
        return Math.Abs(X - other.X) +
               Math.Abs(Y - other.Y);
    }

    public Position MoveTowards(Position destination)
    {
        if (X != destination.X)
        {
            return new Position(
                X + Math.Sign(destination.X - X),
                Y);
        }

        if (Y != destination.Y)
        {
            return new Position(
                X,
                Y + Math.Sign(destination.Y - Y));
        }

        return this;
    }
}