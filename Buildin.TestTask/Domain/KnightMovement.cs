using System.Drawing;
using OneOf;
using OneOf.Types;

namespace Buildin.TestTask.Domain;

public class KnightMovement(IChessPosition converter) : IKnightMovement
{
    private static readonly int[] Dx = [2, 2, 1, 1, -1, -1, -2, -2];
    private static readonly int[] Dy = [1, -1, 2, -2, 2, -2, 1, -1];

    public OneOf<List<string>,Error<string>> FindShortestPath(string start, string end)
    {
        var startResult = converter.ToPoint(start);
        if (startResult.TryPickT1(out var startError, out var startPos))
            return startError;

        var endResult = converter.ToPoint(end);
        if (endResult.TryPickT1(out var endError, out var endPos))
            return endError;
        
        if (startPos == endPos)
        {
            return new List<string> { start };
        }

        var result = FindPathInternal(startPos, endPos);

        return result
            .Select(converter.ToPosition)
            .Select(x => x.Match(p => p,
                error => throw new Exception($"Internal error: {error}")))
            .ToList();
    }

    private static List<Point> FindPathInternal(Point startPos, Point endPos)
    {
        var queue = new Queue<Point>();
        var parent = new Dictionary<Point, Point?>();
        var visited = new bool[8, 8];

        queue.Enqueue(startPos);
        visited[startPos.X, startPos.Y] = true;
        parent[startPos] = null;

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (current == endPos)
            {
                return ReconstructPath(parent, current);
            }

            for (var i = 0; i < 8; i++)
            {
                var nx = current.X + Dx[i];
                var ny = current.Y + Dy[i];

                if (!IsInside(nx, ny) || visited[nx, ny])
                {
                    continue;
                }

                visited[nx, ny] = true;
                
                var newPoint = new Point(nx, ny);
                parent[newPoint] = current;
                queue.Enqueue(newPoint);
            }
        }

        return []; // no path found (should not happen on 8x8 chessboard)
    }

    private static bool IsInside(int x, int y) => x is >= 0 and < 8 && y is >= 0 and < 8;

    private static List<Point> ReconstructPath(Dictionary<Point, Point?> parent, Point end)
    {
        var path = new List<Point>();
        Point? current = end;

        while (current != null)
        {
            path.Add(current.Value);
            current = parent[current.Value];
        }

        path.Reverse();
        return path;
    }
}