using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Tests;

public class ContextWriterTests
{
    [Fact]
    public void BuildPhase_ExactText()
    {
        var text = ContextWriter.BuildPhase(Snap.Build(
            inventory: ["RAIN"], rules: ["Words must include the letter E"],
            resources: [new("wood", 12), new("stone", 3)],
            upgrades: [new("rack", "+2 rack slots", "50 wood", true), new("relic", "Relic", "250 ore", false)]));
        Assert.Equal("""
            ## Level STONE
            Wave 1 of 5
            Rack: F I R E
            Held words: RAIN
            Level rules:
            - Words must include the letter E
            Resources: wood 12, stone 3
            ## Map
            Columns A–F west→east, rows 1–4 north→south.
            Enemy spawns: none.
            ### Resource nodes
            none
            ### Buildings
            none
            ### Lines
            none
            ## Upgrades
            - rack: +2 rack slots, 50 wood
            - relic: Relic, 250 ore (can't afford)
            """.Replace("\r\n", "\n"), text);
    }

    [Fact]
    public void BuildPhase_TypedWordWithPreview()
        => Assert.Contains("Rack: F I R E\nTyped (not submitted): CAT\nThe game previews what it will make:\nTower\nDamage 3\n",
            ContextWriter.BuildPhase(Snap.Build(typed: "CAT", preview: "Tower\nDamage 3")));

    [Fact]
    public void BuildPhase_TypedWordWithoutPreview()
        => Assert.Contains("Rack: F I R E\nTyped (not submitted): XQZ\nThe game shows no preview: it isn't a word the game knows.\n",
            ContextWriter.BuildPhase(Snap.Build(typed: "XQZ")));

    [Fact]
    public void BuildPhase_TypedPartialWord()
        => Assert.Contains("Typed (not submitted): QU\nThe game doesn't preview words under 3 letters.\n",
            ContextWriter.BuildPhase(Snap.Build(typed: "QU")));

    [Fact]
    public void BuildPhase_WaveWithoutTotal()
        => Assert.StartsWith("## Level STONE\nWave 2\n", ContextWriter.BuildPhase(Snap.Build(wave: 2, totalWaves: null)));

    [Fact]
    public void BuildPhase_OmitsEmptyRulesAndHeldWords()
    {
        var text = ContextWriter.BuildPhase(Snap.Build());
        Assert.DoesNotContain("Level rules", text);
        Assert.DoesNotContain("Held words", text);
        Assert.EndsWith("## Upgrades\nnone", text);
    }


    [Fact]
    public void LevelSelect_MarksCleared()
    {
        var text = ContextWriter.LevelSelect(new(null, "Rank 3", [new("FIRE", "easy", true), new("RAIN", "hard", false)]));
        Assert.Contains("- FIRE: easy (cleared)", text);
        Assert.Contains("- RAIN: hard", text);
        Assert.DoesNotContain("- RAIN: hard (cleared)", text);
        Assert.Contains("Rank: Rank 3", text);
    }

    [Fact]
    public void LevelSelect_PromptReplacesDefaultHeader()
    {
        var text = ContextWriter.LevelSelect(new("Type a 3-letter word.", null, []));
        Assert.StartsWith("Type a 3-letter word.", text);
        Assert.DoesNotContain("Suggested", text);
    }

    [Fact]
    public void Loadout_ShowsSlotsAndInLoadout()
    {
        var text = ContextWriter.Loadout(new("STONE", "Hard. 5 waves.", [new("FIRE", true), new("RAIN", false)], 3));
        Assert.Contains("Loadout slots: 3", text);
        Assert.Contains("Collection: FIRE (in loadout), RAIN", text);
        Assert.Contains("Hard. 5 waves.", text);
    }

    [Fact]
    public void Loadout_EmptyCollection()
        => Assert.Contains("Collection: none", ContextWriter.Loadout(new("STONE", null, [], 1)));

    [Fact]
    public void Menu_ListsTitleBodyAndOptions()
    {
        var text = ContextWriter.Menu(new("Level cleared", "Score 120", [new("return", "Return to the tower")]));
        Assert.Equal("Level cleared\nScore 120\nOptions:\n- return: Return to the tower", text);
    }
}
