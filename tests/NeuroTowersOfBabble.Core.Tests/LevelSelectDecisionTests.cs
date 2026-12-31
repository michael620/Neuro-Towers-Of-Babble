using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class LevelSelectDecisionTests
{
    private LevelSelectDecision Make() => new(new LevelSelectSnapshot(null, null, [new("RAIN", "easy", false)]));


    [Fact]
    public void ChooseLevel_Missing()
        => AssertError("Missing required parameter 'word'.", Make().Validate("choose_level", Of(("word", ""))));

    [Fact]
    public void ChooseLevelPassesAnyWordToTheGame()
    {
        Assert.Equal(new ChooseLevelCommand("EVIL"), Make().Validate("choose_level", Of(("word", "evil"))).Command);
        Assert.Equal(new ChooseLevelCommand("XQZT"), Make().Validate("choose_level", Of(("word", "xqzt"))).Command);
    }


    [Fact]
    public void Actions_FreeTextAndSuggestedChoice()
    {
        var d = Make();
        Assert.Equal(new[] { "choose_level", "choose_suggested_level" }, d.Actions.Select(a => a.Name));
        Assert.Equal(ParamKind.FreeText, d.Actions[0].Params.Single().Kind);
        Assert.Equal(new[] { "RAIN" }, d.Actions[1].Params.Single().Choices);
        Assert.Contains("- RAIN: easy", d.Context);
    }

    [Fact]
    public void Actions_NoSuggestions_NoSuggestedAction()
        => Assert.Equal(new[] { "choose_level" },
            new LevelSelectDecision(new LevelSelectSnapshot(null, null, [])).Actions.Select(a => a.Name));

    [Fact]
    public void ChooseSuggested_Ok()
        => Assert.Equal(new ChooseLevelCommand("RAIN"), Make().Validate("choose_suggested_level", Of(("level", "rain"))).Command);

    [Fact]
    public void ChooseSuggested_Unknown()
        => AssertError("Unknown level 'FIRE'. Pick one of the options listed.", Make().Validate("choose_suggested_level", Of(("level", "fire"))));

    [Theory]
    [InlineData("ice cream")]
    [InlineData("evil!")]
    public void ChooseLevelRejectsNonLetters(string word)
        => AssertError($"'{word.ToUpperInvariant()}' can't be typed: use letters A to Z only.", Make().Validate("choose_level", Of(("word", word))));
}
