using System.Drawing;
using OneOf;
using OneOf.Types;

namespace Buildin.TestTask.Domain;

public interface IChessPosition
{
    public OneOf<Success, Error<string>> IsValid(string position);
    public OneOf<Point, Error<string>> ToPoint(string position);
    public OneOf<string, Error<string>> ToPosition(Point p);
}