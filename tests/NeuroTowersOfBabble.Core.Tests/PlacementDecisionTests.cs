using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class PlacementDecisionTests
{
    private static PlacementDecision Make(PlacementSnapshot? s = null) => new(s ?? Snap.Placing());

    [Fact]
    public void PlacementDecisionOffersPlaceForBuildings()
    {
        var d = Make();
        var place = d.Actions.Single(a => a.Name == "place");
        Assert.Equal(ParamKind.FreeText, place.Params.Single().Kind);
        Assert.Equal(new PlaceCommand("A1"), d.Validate("place", Of(("target", "a1"))).Command);
        Assert.Equal(new Cell(12, 10), d.AnchorOf("g1-c4"));
    }

    [Fact]
    public void PlacementDecisionOffersAttachForModifiers()
    {
        var d = Make(Snap.Placing(word: "WET", kind: WordKind.Modifier, attach: ["b1"]));
        Assert.Equal(new[] { "b1" }, d.Actions.Single(a => a.Name == "attach").Params.Single().Choices);
        Assert.Equal(new AttachCommand("b1"), d.Validate("attach", Of(("building", "b1"))).Command);
        AssertError("Unknown building 'b9'. Pick one of the options listed.", d.Validate("attach", Of(("building", "b9"))));
    }

    [Fact]
    public void PlaceAcceptsAnyCaseSlotId()
        => Assert.Equal(new PlaceCommand("g1-c4"), Make().Validate("place", Of(("target", "g1-C4"))).Command);

    [Fact]
    public void PlaceRejectsUnknownSlot()
        => AssertError("Unknown target 'g1-z9'. Pick one of the options listed.", Make().Validate("place", Of(("target", "g1-z9"))));

    [Fact]
    public void PlaceMissingTarget()
        => AssertError("Missing required parameter 'target'.", Make().Validate("place", Of()));


    [Fact]
    public void PlacementDecisionOffersNoBuildPhaseActions()
    {
        Assert.Equal(new[] { "place", "keep_held" }, Make().Actions.Select(a => a.Name));
        Assert.Equal(new[] { "attach", "keep_held" }, Make(Snap.Placing(kind: WordKind.Modifier, attach: ["b1"])).Actions.Select(a => a.Name));
        AssertError("Unknown action 'start_wave'.", Make().Validate("start_wave", Of()));
    }

    [Fact]
    public void NoTargetsMeansOnlyKeepHeld()
    {
        Assert.Equal(new[] { "keep_held" }, Make(Snap.Placing(options: [])).Actions.Select(a => a.Name));
        Assert.Equal(new[] { "keep_held" }, Make(Snap.Placing(kind: WordKind.Modifier)).Actions.Select(a => a.Name));
    }


    [Fact]
    public void ContextShowsStatsMapAndOptions()
        => Assert.Equal("""
            ## Holding PUG
            Tower. Damage 3.

            ## Map
            Columns A–F west→east, rows 1–4 north→south.
            Enemy spawns: none.
            ### Resource nodes
            none
            ### Buildings
            none
            ### Lines
            none
            ## Placement
            ### Other spots
            - Sectors: A1
            """.Replace("\r\n", "\n"), Make(Snap.Placing(options: [new("A1", new Cell(2, 30), "Sector A1")])).Context);

    [Fact]
    public void ModifierContextListsAttachTargets()
        => Assert.EndsWith("## Attach targets\n- b1", Make(Snap.Placing(kind: WordKind.Modifier, attach: ["b1"])).Context);

    [Fact]
    public void PlacementTextShowsGridAndOtherSpots()
    {
        var ctx = GridPlannerTests.Ctx();
        var plan = NeuroTowersOfBabble.Core.Placement.PlacementPlanner.Plan(
            [GridPlannerTests.B("b1", "DOG", 10, 10)],
            [new("beside-ore-2", new Cell(30, 30), "beside ore-2 (ore, 499 left)")],
            [new("A1", new Cell(2, 38), "Sector A1"), new("B1", new Cell(16, 38), "Sector B1")],
            _ => true, ctx);
        var text = Make(Snap.Placing(options: plan.Options) with { Groups = plan.Groups }).Context;
        Assert.Contains("""
            ## Placement
            ### Group 1, around A1
                 1 2 3 4 5
              a  . . . . .
              b  . . . . .
              c  . . D . .
              d  . . . . .
              e  . . . . .
            Key: D = b1 DOG.
            Slots next to your buildings:
            - g1-b3: column C D
            """.Replace("\r\n", "\n"), text);
        Assert.EndsWith("""
            Any other "." in the grid works too.
            ### Other spots
            - beside-ore-2: beside ore-2 (ore, 499 left)
            - Sectors: A1, B1
            """.Replace("\r\n", "\n"), text);
    }

    [Fact]
    public void BlockedPlacementOffersOnlyKeepHeld()
    {
        var d = Make(Snap.Placing() with { BlockedReason = "You cannot have more towers than harvesters this level" });
        Assert.Equal(new[] { "keep_held" }, d.Actions.Select(a => a.Name));
        Assert.EndsWith("## Placement\nnone: You cannot have more towers than harvesters this level", d.Context);
    }
}
