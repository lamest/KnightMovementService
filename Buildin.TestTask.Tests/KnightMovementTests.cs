using Buildin.TestTask.Domain;
using FluentAssertions;
using Xunit;

namespace Buildin.TestTask.Tests;

public class KnightMovementTests
{
    private readonly IKnightMovement _knightMovement = new KnightMovement(new ChessPosition());

    [Theory]
    [InlineData("a1", "b3", new[] { "a1", "b3" })]
    [InlineData("a1", "c2", new[] { "a1", "c2" })]
    [InlineData("a1", "a1", new[] { "a1" })]
    [InlineData("a1", "h8", new[] { "a1", "c2", "e3", "g4", "h6", "f7", "h8" })]
    [InlineData("b1", "g7", new[] { "b1", "d2", "f3", "h4", "f5", "g7" })]
    [InlineData("a1", "f6", new[] { "a1", "c2", "e3", "g4", "f6" })]
    [InlineData("d4", "a8", new[] { "d4", "e6", "c7", "a8" })]
    [InlineData("h1", "a8", new[] { "h1", "g3", "h5", "g7", "e8", "c7", "a8" })]
    public void FindShortestPath_ValidPositions_ReturnsPath(string start, string end, string[] expected)
    {
        var result = _knightMovement.FindShortestPath(start, end);

        result.IsT0.Should().BeTrue();
        result.AsT0.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData("z9", "a1")]
    [InlineData("a1", "z9")]
    [InlineData("i2", "a1")]
    [InlineData("a1", "a9")]
    public void FindShortestPath_InvalidPositions_ReturnsError(string start, string end)
    {
        var result = _knightMovement.FindShortestPath(start, end);

        result.IsT1.Should().BeTrue();
        result.AsT1.Value.Should().Contain("Incorrect");
    }

    [Fact]
    public void FindShortestPath_SameStartAndEnd_ReturnsSingleElementList()
    {
        var result = _knightMovement.FindShortestPath("d4", "d4");

        result.IsT0.Should().BeTrue();
        result.AsT0.Should().BeEquivalentTo("d4");
    }
}