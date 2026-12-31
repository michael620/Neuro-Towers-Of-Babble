using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Tests;

public class GuideTests
{
    [Fact]
    public void LevelNoteListsRules()
    {
        Assert.Equal("## New level: STONE\nLevel rules:\n- Words must include the letter E",
            Guide.LevelNote(Snap.Build(rules: ["Words must include the letter E"])));
        Assert.Equal("## New level: STONE\nNo special rules.", Guide.LevelNote(Snap.Build()));
    }
}
