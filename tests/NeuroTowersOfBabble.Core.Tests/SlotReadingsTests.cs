using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;
using static NeuroTowersOfBabble.Core.Tests.GridPlannerTests;

namespace NeuroTowersOfBabble.Core.Tests;

public class SlotReadingsTests
{
    private static readonly HashSet<string> Words = ["cat", "cats", "hac"];

    private static string? Read(char held, (int, int) slot, Func<string, bool>? meta = null, bool mirrored = false, params (int I, int J, char L)[] ls)
        => SlotReadings.Describe(ls.ToDictionary(l => (l.I, l.J), l => l.L), slot,
            Ctx(held: held, meta: meta ?? Words.Contains, mirrored: mirrored));

    [Fact]
    public void TouchingRowReading()
        => Assert.Equal("row H A C, spells HAC (+50% to each)", Read('C', (2, 0), ls: [(0, 0, 'H'), (1, 0, 'A')]));

    [Fact]
    public void GapSlotReading()
        => Assert.Equal("row H _ C", Read('C', (2, 0), ls: [(0, 0, 'H')]));

    [Fact]
    public void GapJoinAfterTheSlot()
        => Assert.Equal("row C _ H A", Read('C', (0, 0), ls: [(2, 0, 'H'), (3, 0, 'A')]));

    [Fact]
    public void FillingAGapJoinsBothRuns()
    {
        Assert.Equal("row D C G", Read('C', (1, 0), ls: [(0, 0, 'D'), (2, 0, 'G')]));
        Assert.Equal("row D C G, spells DCG (+50% to each)", Read('C', (1, 0), meta: w => w == "dcg", ls: [(0, 0, 'D'), (2, 0, 'G')]));
    }

    [Fact]
    public void ColumnReadsNorthToSouth()
        => Assert.Equal("column H C", Read('C', (0, 0), ls: [(0, 1, 'H')]));

    [Fact]
    public void BothAxes()
        => Assert.Equal("row C A · column H C", Read('C', (0, 0), ls: [(0, 1, 'H'), (1, 0, 'A')]));

    [Fact]
    public void ExtendingIntoNonWordBreaks()
        => Assert.Equal("row C A T X, breaks CAT", Read('X', (3, 0), ls: [(0, 0, 'C'), (1, 0, 'A'), (2, 0, 'T')]));

    [Fact]
    public void ExtendingIntoWordDoesNotBreak()
        => Assert.Equal("row C A T S, spells CATS (+50% to each)", Read('S', (3, 0), ls: [(0, 0, 'C'), (1, 0, 'A'), (2, 0, 'T')]));

    [Fact]
    public void MirroredCountsReverse()
    {
        Func<string, bool> meta = w => w == "hac";
        Assert.Equal("row C A H, spells CAH (+50% to each)", Read('H', (2, 0), meta, mirrored: true, ls: [(0, 0, 'C'), (1, 0, 'A')]));
        Assert.Equal("row C A H", Read('H', (2, 0), meta, mirrored: false, ls: [(0, 0, 'C'), (1, 0, 'A')]));
    }

    [Fact]
    public void NotesOrdered()
    {
        // H A at row c; held C. c6 (east of A) spells HAC; c2 (west of H) only touches.
        var g = GridPlanner.Build([B("b1", "HAND", 10, 10), B("b2", "ARDOR", 12, 10)], _ => true, Ctx(meta: Words.Contains))[0];
        Assert.Equal(new SlotNote("g1-c5", "row H A C, spells HAC (+50% to each)"), g.Notes[0]);
        var touching = g.Notes.Skip(1).TakeWhile(n => !n.Text.Contains('_')).Select(n => n.SlotId).ToList();
        Assert.Equal(["g1-b3", "g1-b4", "g1-c2", "g1-d3", "g1-d4"], touching);
        Assert.Equal(["g1-a3", "g1-a4", "g1-c1", "g1-c6", "g1-e3", "g1-e4"], g.Notes.Skip(1 + touching.Count).Select(n => n.SlotId));
    }
}
