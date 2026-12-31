using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class LoadoutDecisionTests
{
    private static LoadoutDecision Make(int slots = 2, params (string w, bool inL)[] items) =>
        new(new LoadoutSnapshot("STONE", null, items.Select(i => new CollectionItem(i.w, i.inL)).ToList(), slots));

    private static IEnumerable<string> Names(LoadoutDecision d) => d.Actions.Select(a => a.Name);

    [Fact]
    public void Add_Ok()
        => Assert.Equal(new LoadoutAddCommand("RAIN"), Make(2, ("FIRE", true), ("RAIN", false)).Validate("add_to_loadout", Of(("word", "rain "))).Command);

    [Fact]
    public void Add_NotInCollection()
        => AssertError("'TREE' isn't in your collection.", Make(2, ("FIRE", false)).Validate("add_to_loadout", Of(("word", "tree"))));

    [Fact]
    public void Add_AlreadyInLoadout()
        => AssertError("'FIRE' is already in your loadout.", Make(2, ("FIRE", true), ("RAIN", false)).Validate("add_to_loadout", Of(("word", "fire"))));

    [Fact]
    public void Add_WhenFull()
        => AssertError("Your loadout is full. Remove a building first.", Make(1, ("FIRE", true), ("RAIN", false)).Validate("add_to_loadout", Of(("word", "rain"))));

    [Fact]
    public void Add_Missing()
        => AssertError("Missing required parameter 'word'.", Make(2, ("FIRE", false)).Validate("add_to_loadout", Of()));

    [Fact]
    public void Remove_Ok()
        => Assert.Equal(new LoadoutRemoveCommand("FIRE"), Make(2, ("FIRE", true)).Validate("remove_from_loadout", Of(("word", "FIRE"))).Command);

    [Fact]
    public void Remove_Unknown()
        => AssertError("Unknown word 'RAIN'. Pick one of the options listed.", Make(2, ("FIRE", true), ("RAIN", false)).Validate("remove_from_loadout", Of(("word", "RAIN"))));

    [Fact]
    public void Confirm_Ok()
        => Assert.Equal(new LoadoutConfirmCommand(), Make(1).Validate("confirm_loadout", Of()).Command);

    [Fact]
    public void Loadout_FullHidesAdd()
        => Assert.DoesNotContain("add_to_loadout", Names(Make(1, ("FIRE", true), ("RAIN", false))));

    [Fact]
    public void Loadout_AllInHidesAdd()
        => Assert.DoesNotContain("add_to_loadout", Names(Make(3, ("FIRE", true))));

    [Fact]
    public void Loadout_EmptyHidesRemove()
        => Assert.Equal(new[] { "add_to_loadout", "confirm_loadout" }, Names(Make(2, ("FIRE", false))));

    [Fact]
    public void Remove_ChoicesAreLoadoutWords()
    {
        var d = Make(2, ("FIRE", true), ("RAIN", false));
        Assert.Equal(new[] { "FIRE" }, d.Actions.Single(a => a.Name == "remove_from_loadout").Params.Single().Choices);
    }

    [Fact]
    public void Add_ChoicesAreCollectionWordsNotInLoadout()
    {
        var add = Make(3, ("FIRE", true), ("RAIN", false), ("TREE", false)).Actions.Single(a => a.Name == "add_to_loadout");
        Assert.Equal(ParamKind.Choice, add.Params.Single().Kind);
        Assert.Equal(new[] { "RAIN", "TREE" }, add.Params.Single().Choices);
    }
}
