using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class BuildPhaseDecisionTests
{
    private static BuildPhaseDecision Make(BuildPhaseSnapshot? s = null) => new(s ?? Snap.Build());

    [Fact]
    public void TypeWordChecksRackOnly()
    {
        Assert.Equal(new TypeWordCommand("XQZ"), Make(Snap.Build(rack: "XQZA")).Validate("type_word", Of(("word", " xqz"))).Command);
        AssertError("You don't have the letters for 'CADDY': missing Y.",
            Make(Snap.Build(rack: "CADD")).Validate("type_word", Of(("word", "caddy"))));
    }

    [Fact]
    public void TypeWordMissingWord()
        => AssertError("Missing required parameter 'word'.", Make().Validate("type_word", Of(("word", "  "))));

    [Fact]
    public void TypeWordIsFreeText()
        => Assert.Equal(ParamKind.FreeText, Make().Actions.Single(x => x.Name == "type_word").Params.Single().Kind);

    [Fact]
    public void PickUpOfferedOnlyWithHeldWords()
    {
        Assert.DoesNotContain("pick_up", Make().Actions.Select(a => a.Name));
        var d = Make(Snap.Build(inventory: ["RAIN"]));
        Assert.Equal(new[] { "RAIN" }, d.Actions.Single(a => a.Name == "pick_up").Params.Single().Choices);
        Assert.Equal(new PickUpCommand("RAIN"), d.Validate("pick_up", Of(("word", "rain"))).Command);
        AssertError("Unknown word 'FIRE'. Pick one of the options listed.", d.Validate("pick_up", Of(("word", "fire"))));
    }

    [Fact]
    public void BuyUpgrade_Ok()
        => Assert.Equal(new BuyUpgradeCommand("rack"),
            Make(Snap.Build(upgrades: [new("rack", "Rack", "50 wood", true)])).Validate("buy_upgrade", Of(("upgrade", "rack"))).Command);

    [Fact]
    public void BuyUpgrade_UnaffordableRejected()
        => AssertError("Unknown or unaffordable upgrade 'relic'.",
            Make(Snap.Build(upgrades: [new("relic", "Relic", "250 ore", false)])).Validate("buy_upgrade", Of(("upgrade", "relic"))));




    [Fact]
    public void Actions_BuyUpgradeChoicesAreAffordableOnly()
    {
        var d = Make(Snap.Build(upgrades: [new("rack", "Rack", "50 wood", true), new("relic", "Relic", "250 ore", false)]));
        Assert.Equal(new[] { "rack" }, d.Actions.Single(a => a.Name == "buy_upgrade").Params[0].Choices);
    }

    [Fact]
    public void SubmitAndClearOfferedOnlyWhileTyped()
    {
        var names = Make().Actions.Select(a => a.Name).ToList();
        Assert.DoesNotContain("submit_word", names);
        Assert.DoesNotContain("clear_word", names);
        AssertError("Unknown action 'submit_word'.", Make().Validate("submit_word", Of()));
        AssertError("Unknown action 'clear_word'.", Make().Validate("clear_word", Of()));

        var d = Make(Snap.Build(rack: "FIRE", typed: "CAT"));
        Assert.Equal(new SubmitWordCommand("CAT"), d.Validate("submit_word", Of()).Command);
        Assert.Equal(new ClearWordCommand(), d.Validate("clear_word", Of()).Command);
    }

    [Fact]
    public void Actions_OrderWhileTyped()
        => Assert.Equal(new[] { "type_word", "submit_word", "clear_word", "pick_up", "buy_upgrade", "start_wave" },
            Make(Snap.Build(typed: "CAT", inventory: ["RAIN"], upgrades: [new("reroll", "Reroll", "1 ore", true)])).Actions.Select(a => a.Name));

    [Fact]
    public void TypeWordCountsTypedLetters()
    {
        var d = Make(Snap.Build(rack: "S", typed: "CAT"));
        Assert.Contains("type_word", d.Actions.Select(a => a.Name));
        Assert.Equal(new TypeWordCommand("CATS"), d.Validate("type_word", Of(("word", "cats"))).Command);
        AssertError("You don't have the letters for 'CATTY': missing T, Y.", d.Validate("type_word", Of(("word", "catty"))));
    }

    [Fact]
    public void TypeWordAllowsPartialWordsToHold()
    {
        Assert.Equal(new TypeWordCommand("QU"), Make(Snap.Build(rack: "QUIZ")).Validate("type_word", Of(("word", "qu"))).Command);
        Assert.Contains("type_word", Make(Snap.Build(rack: "Q")).Actions.Select(a => a.Name));
        Assert.DoesNotContain("type_word", Make(Snap.Build(rack: "")).Actions.Select(a => a.Name));
    }

    [Fact]
    public void SubmitNotOfferedForUnderThreeTypedLetters()
    {
        var d = Make(Snap.Build(rack: "IZ", typed: "QU"));
        Assert.DoesNotContain("submit_word", d.Actions.Select(a => a.Name));
        Assert.Contains("clear_word", d.Actions.Select(a => a.Name));
        AssertError("Unknown action 'submit_word'.", d.Validate("submit_word", Of()));
    }




    [Fact]
    public void TypeWordRejectsNonLetters()
        => AssertError("'FI RE' can't be typed: use letters A to Z only.", Make().Validate("type_word", Of(("word", "fi re"))));

    [Fact]
    public void StartWaveHiddenWhenGameRefuses()
    {
        var d = Make(Snap.Build(canStartWave: false));
        Assert.DoesNotContain("start_wave", d.Actions.Select(a => a.Name));
        Assert.Null(d.Validate("start_wave", Of()).Command);
    }
}
