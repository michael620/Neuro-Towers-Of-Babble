using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Tests;

public class MapWriterTests
{
    private static BuildingDetail D(string id, string word, int x, int y, string stats = "", params string[] mods) =>
        new(new PlacedBuilding(id, word, "tower", new Cell(x, y), "C2"), stats, mods);

    [Fact]
    public void WritesSampleMap()
    {
        var map = new MapView(
            ["A2", "A3"],
            [new("crystal-1", "crystal", "A2", 310), new("ore-1", "ore", "A2", 858)],
            [
                D("b1", "PUG", 10, 20, "Damage 3.", "WET"), D("b2", "RAT", 12, 20), D("b3", "DOG", 14, 20),
                D("b4", "DOG", 10, 10), D("b5", "GUN", 14, 10),
                D("b6", "SUN", 30, 20), D("b7", "EEL", 30, 18), D("b8", "ANT", 30, 16),
            ],
            [new("SEA", ["b6", "b7", "b8"])],
            false);
        Assert.Equal("""
            ## Map
            Columns A–F west→east, rows 1–4 north→south.
            Enemy spawns: A2, A3.
            ### Resource nodes
            - crystal-1: A2, 310 left
            - ore-1: A2, 858 left
            ### Buildings
            - b1 PUG (tower) at C2. Damage 3. Mods: WET
            - b2 RAT (tower) at C2
            - b3 DOG (tower) at C2
            - b4 DOG (tower) at C2
            - b5 GUN (tower) at C2
            - b6 SUN (tower) at C2
            - b7 EEL (tower) at C2
            - b8 ANT (tower) at C2
            ### Lines
            - Row: P R D (b1 b2 b3)
            - Row: D _ G (b4 gap b5)
            - Column: S E A (b6 b7 b8), meta-word SEA active
            """.Replace("\r\n", "\n"), MapWriter.Write(map));
    }

    [Fact]
    public void ModsListedInStatsAreNotRepeated()
    {
        var map = new MapView([], [], [D("b1", "SCENE", 10, 20, "DMG: 65.18 (+22.68); MODS; GREY: +22.68 Dmg", "GREY")], [], false);
        Assert.Contains("- b1 SCENE (tower) at C2. DMG: 65.18 (+22.68); MODS; GREY: +22.68 Dmg\n", MapWriter.Write(map));
    }

    [Fact]
    public void EmptyMapSaysNone()
        => Assert.Equal("""
            ## Map
            Columns A–F west→east, rows 1–4 north→south.
            Enemy spawns: none.
            ### Resource nodes
            none
            ### Buildings
            none
            ### Lines
            none
            """.Replace("\r\n", "\n"), MapWriter.Write(new MapView([], [], [], [], false)));

    [Fact]
    public void MirroredNoteShown()
        => Assert.Contains("### Lines (mirrored relic: lines also read in reverse)\n",
            MapWriter.Write(new MapView([], [], [], [], true)));

    [Fact]
    public void ReversedMetaWordMembersMarkLineActive()
    {
        var map = new MapView([], [], [D("b1", "GOD", 10, 10), D("b2", "OWL", 12, 10), D("b3", "DOG", 14, 10)],
            [new("DOG", ["b3", "b2", "b1"])], true);
        Assert.Contains("- Row: G O D (b1 b2 b3), meta-word DOG active", MapWriter.Write(map));
    }

    [Fact]
    public void MetaWordInsideAGappedLineIsMarkedActive()
    {
        var map = new MapView([], [], [D("b1", "PUG", 10, 10), D("b2", "RAT", 12, 10), D("b3", "DOG", 14, 10), D("b4", "XYZ", 18, 10)],
            [new("PRD", ["b1", "b2", "b3"])], false);
        Assert.Contains("- Row: P R D _ X (b1 b2 b3 gap b4), meta-word PRD active", MapWriter.Write(map));
    }

    [Fact]
    public void NodeLineHasNoClaimStatus()
        => Assert.Contains("\n- ore-1: B2, 789 left\n",
            MapWriter.Write(Snap.EmptyMap with { Nodes = [new("ore-1", "ore", "B2", 789)] }));
}
