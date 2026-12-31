using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Tests;

public class StatsTextTests
{
    private static readonly string[] Beds =
    [
        "BEDS (harvester)", "HARVESTS: wood", "==hr==", "HP: 120/120", "SPECIAL: Multi-Harvest 1.1", "==hr==",
        "LETTERS", "S +2 Slow Aura", "DEFINITION", "(noun) plural of bed",
    ];

    [Fact]
    public void DropsHeaderRulesAndDefinition()
        => Assert.Equal(["HARVESTS: wood", "HP: 120/120", "SPECIAL: Multi-Harvest 1.1", "LETTERS", "S +2 Slow Aura"],
            StatsText.Clean(Beds, dropHeader: true));

    [Fact]
    public void KeepsHeaderWhenAsked()
        => Assert.Equal("BEDS (harvester)", StatsText.Clean(Beds, dropHeader: false)[0]);

    [Fact]
    public void NoDefinitionKeepsAll()
        => Assert.Equal(["A", "B", "c"], StatsText.Clean([" A ", "==hr==", "", "B", "c"], dropHeader: false));

    [Fact]
    public void DefinitionMatchIgnoresCase()
        => Assert.Equal(["A"], StatsText.Clean(["A", "Definition", "x"], dropHeader: false));

    [Fact]
    public void DropsModBullets()
        => Assert.Equal(["MODS", "GREY: +22.68 Dmg"], StatsText.Clean(["MODS", "\u25CF GREY: +22.68 Dmg"], dropHeader: false));
}
