using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class MenuDecisionTests
{
    private static MenuDecision Make() =>
        new(new MenuSnapshot("Level cleared", null, [new("return", "Return"), new("retry", "Retry")]));

    [Fact]
    public void ChooseOption_Ok() => Assert.Equal(new MenuChooseCommand("retry"), Make().Validate("choose_option", Of(("option", "retry"))).Command);

    [Fact]
    public void ChooseOption_Unknown()
        => AssertError("Unknown option 'quit'. Pick one of the options listed.", Make().Validate("choose_option", Of(("option", "quit"))));

    [Fact]
    public void ChooseOption_Missing()
        => AssertError("Missing required parameter 'option'.", Make().Validate("choose_option", Of()));

    [Fact]
    public void Actions_ChoicesAreOptionIds()
    {
        var d = Make();
        Assert.Equal(new[] { "return", "retry" }, d.Actions.Single().Params.Single().Choices);
    }

    [Fact]
    public void NoOptions_NoActions()
        => Assert.Empty(new MenuDecision(new MenuSnapshot("Empty", null, [])).Actions);

}
