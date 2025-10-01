using OneOf;
using OneOf.Types;

namespace Buildin.TestTask.Domain;

public interface IKnightMovement
{
    public OneOf<List<string>,Error<string>> FindShortestPath(string start, string end);
}