using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;

namespace NeuroTowersOfBabble.Core.Tests;

public class LineFinderTests
{
    private static PlacedBuilding B(string id, string word, int x, int y) => new(id, word, "tower", new Cell(x, y), "C2");

    [Fact]
    public void FindsHorizontalTouchingRun()
    {
        var line = Assert.Single(LineFinder.Find([B("b2", "rat", 12, 10), B("b1", "pug", 10, 10), B("b3", "dog", 14, 10)]));
        Assert.False(line.Vertical);
        Assert.Equal("PRD", line.Letters);
        Assert.Equal(new[] { "b1", "b2", "b3" }, line.MemberIds);
    }

    [Fact]
    public void FindsVerticalRunTopToBottom()
    {
        var line = Assert.Single(LineFinder.Find([B("b2", "eel", 10, 10), B("b3", "ant", 10, 8), B("b1", "sun", 10, 12)]));
        Assert.True(line.Vertical);
        Assert.Equal("SEA", line.Letters);
        Assert.Equal(new[] { "b1", "b2", "b3" }, line.MemberIds);
    }

    [Fact]
    public void IncludesSingleGap()
    {
        var line = Assert.Single(LineFinder.Find([B("b4", "dog", 10, 10), B("b5", "gun", 14, 10)]));
        Assert.Equal("D_G", line.Letters);
        Assert.Equal(new string?[] { "b4", null, "b5" }, line.MemberIds);
    }

    [Fact]
    public void TwoGapsSplitTheLine()
    {
        var lines = LineFinder.Find([B("b1", "ant", 10, 10), B("b2", "bat", 14, 10), B("b3", "cat", 18, 10)]);
        Assert.Equal(new[] { "A_B", "B_C" }, lines.Select(l => l.Letters));
    }

    [Fact]
    public void TouchingRunWithGapIsOneLine()
    {
        var line = Assert.Single(LineFinder.Find([B("b1", "dog", 10, 10), B("b2", "owl", 12, 10), B("b3", "gun", 16, 10)]));
        Assert.Equal("DO_G", line.Letters);
    }

    [Fact]
    public void WideGapIsNotALine()
        => Assert.Empty(LineFinder.Find([B("b1", "dog", 10, 10), B("b2", "gun", 16, 10)]));

    [Fact]
    public void SingleBuildingIsNotALine()
        => Assert.Empty(LineFinder.Find([B("b1", "dog", 10, 10)]));

    [Fact]
    public void RowsAreListedNorthFirstThenColumns()
    {
        var lines = LineFinder.Find([
            B("b1", "ant", 10, 2), B("b2", "bat", 12, 2),
            B("b3", "cat", 10, 20), B("b4", "dog", 12, 20),
            B("b5", "eel", 30, 12), B("b6", "fox", 30, 10)]);
        Assert.Equal(new[] { "CD", "AB", "EF" }, lines.Select(l => l.Letters));
    }
}
