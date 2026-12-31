using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;

namespace NeuroTowersOfBabble.Core.Tests;

public class GridPlannerTests
{
    internal static PlacedBuilding B(string id, string word, int x, int y) => new(id, word, "tower", new Cell(x, y), "A1");

    internal static GridContext Ctx(GridBounds? bounds = null, char held = 'C', Func<string, bool>? meta = null, bool mirrored = false)
        => new(held, bounds ?? new GridBounds(0, 0, 40, 40), meta ?? (_ => false), mirrored, _ => "A1");

    private static IReadOnlyList<GroupGrid> Build(Func<Cell, bool>? canPlace, params PlacedBuilding[] bs)
        => GridPlanner.Build(bs, canPlace ?? (_ => true), Ctx());

    [Fact]
    public void TouchingBuildingsShareGroup()
    {
        Assert.Single(BuildingGroups.Find([B("b1", "DOG", 10, 10), B("b2", "OX", 12, 10)]));
        Assert.Equal(2, BuildingGroups.Find([B("b1", "DOG", 10, 10), B("b2", "OX", 20, 10)]).Count);
    }

    [Fact]
    public void DistanceFourMerges()
        => Assert.Single(BuildingGroups.Find([B("b1", "DOG", 10, 10), B("b2", "OX", 18, 10)]));

    [Fact]
    public void OddOffsetIsSeparateGroup()
        => Assert.Equal(2, BuildingGroups.Find([B("b1", "DOG", 10, 10), B("b2", "OX", 13, 10)]).Count);

    [Fact]
    public void GroupsOrderedByIdNumber()
    {
        var groups = BuildingGroups.Find([B("b10", "AX", 30, 30), B("b2", "OX", 2, 2), B("b9", "EX", 4, 2)]);
        Assert.Equal(["b2", "b9"], groups[0].Select(b => b.Id));
        Assert.Equal(["b10"], groups[1].Select(b => b.Id));
    }

    [Fact]
    public void SingleBuildingGrid()
    {
        var g = Assert.Single(Build(null, B("b1", "DOG", 10, 10)));
        Assert.Equal(6, g.Lines.Count);
        Assert.Equal("     1 2 3 4 5", g.Lines[0]);
        Assert.Equal("  c  . . D . .", g.Lines[3]);
        Assert.Equal(24, g.Slots.Count);
        Assert.Equal("### Group 1, around A1", g.Header);
        Assert.Equal("g1", g.Id);
        Assert.Equal(new SlotNote("g1-b3", "column C D"), g.Notes[0]);
    }

    [Fact]
    public void SlotIdMapsToAnchor()
    {
        var g = Build(null, B("b1", "DOG", 10, 10))[0];
        Assert.Equal(new Cell(12, 10), g.Slots.Single(s => s.Id == "g1-c4").Anchor);
        Assert.Equal(new Cell(10, 14), g.Slots.Single(s => s.Id == "g1-a3").Anchor);
        Assert.Equal("g1-a1", g.Slots[0].Id);
    }

    [Fact]
    public void UnalignedBuildingShowsAsBlocked()
    {
        var g = Build(c => !(c.X is >= 11 and <= 13 && c.Y is >= 9 and <= 11), B("b1", "DOG", 10, 10))[0];
        Assert.Equal("  c  . . D # .", g.Lines[3]);
        Assert.DoesNotContain(g.Slots, s => s.Anchor == new Cell(12, 10));
        Assert.Equal(23, g.Slots.Count);
    }

    [Fact]
    public void CornerGroupNamesBothEdges()
    {
        var g = Assert.Single(GridPlanner.Build([B("b1", "DOG", 0, 40)], _ => true, Ctx(new GridBounds(0, 0, 40, 40))));
        Assert.Equal("### Group 1, around A1 (map edge to the north and west)", g.Header);
        Assert.Equal(["     1 2 3", "  a  D . .", "  b  . . .", "  c  . . ."], g.Lines);
        Assert.All(g.Slots, s => Assert.True(s.Anchor.X >= 0 && s.Anchor.Y <= 40));
    }

    [Fact]
    public void ThreeEdgesJoinWithAnd()
    {
        var g = GridPlanner.Build([B("b1", "DOG", 2, 40)], _ => true, Ctx(new GridBounds(0, 0, 4, 40)))[0];
        Assert.EndsWith("(map edge to the north, east and west)", g.Header);
    }

    [Fact]
    public void KeyListsBuildingsInIdOrder()
    {
        var g = Build(null, B("b5", "ARDOR", 12, 10), B("b3", "HAND", 10, 10))[0];
        Assert.Equal("Key: H = b3 HAND, A = b5 ARDOR.", g.Key);
    }

    [Fact]
    public void TwoDigitColumnsPad()
    {
        var g = Build(null, B("b1", "DOG", 10, 10), B("b2", "OX", 18, 10), B("b3", "AX", 22, 10))[0];
        Assert.EndsWith(" 9 10 11", g.Lines[0]);
        Assert.StartsWith("      1  2", g.Lines[0]);
        Assert.Equal("  c   .  .  D  .  .  .  O  .  A  .  .", g.Lines[3]);
    }

    [Fact]
    public void OverlappingGridsMerge()
    {
        var bs = new[] { B("b1", "DOG", 10, 10), B("b2", "OX", 18, 18), B("b3", "AX", 6, 22) };
        Assert.Single(BuildingGroups.Find(bs));
        var anchors = GridPlanner.Build(bs, _ => true, Ctx()).SelectMany(g => g.Slots).Select(o => o.Anchor).ToList();
        Assert.Equal(anchors.Count, anchors.Distinct().Count());
    }
}
