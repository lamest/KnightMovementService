using System.Drawing;
using OneOf;
using OneOf.Types;

namespace Buildin.TestTask.Domain;

public class ChessPosition : IChessPosition
{
    public OneOf<Success, Error<string>> IsValid(string position)
    {
        if (position.Length != 2)
        {
            return new Error<string>($"Incorrect position: {position}");
        }

        var column = position[0];
        var row = position[1];

        if (column is < 'a' or > 'h')
        {
            return new Error<string>($"Incorrect column: {column}");
        }

        if (row is < '1' or > '8')
        {
            return new Error<string>($"Incorrect row: {row}");
        }
        
        return new Success();
    }

    public OneOf<Point, Error<string>> ToPoint(string position)
    {
        var validationResult = IsValid(position);
        if (validationResult.IsT1)
        {
            return validationResult.AsT1;
        }
        var column = position[0];
        var row = position[1];

        var x = column - 'a'; // column
        var y = row - '1'; // row

        return new Point(x, y);
    }

    public OneOf<string, Error<string>> ToPosition(Point p)
    {
        if (p.X < 0 || p.X > 7 || p.Y < 0 || p.Y > 7)
        {
            return new Error<string>($"Incorrect point: {p}");
        }

        var column = (char)('a' + p.X);
        var row = (char)('1' + p.Y);

        return $"{column}{row}";
    }
}