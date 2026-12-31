using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;
using static NeuroTowersOfBabble.Core.Tests.GridPlannerTests;

namespace NeuroTowersOfBabble.Core.Tests;

public class PlacementPlannerTests
{
    private static readonly PlacedBuilding B1 = B("b1", "PUG", 10, 10);

    private static PlacementPlan Plan(
        Func<Cell, bool>? canPlace = null,
        IReadOnlyList<PlacedBuilding>? buildings = null,
        IReadOnlyList<PlacementCandidate>? nodes = null,
        IReadOnlyList<PlacementCandidate>? sectors = null) =>
        PlacementPlanner.Plan(buildings ?? [B1], nodes ?? [], sectors ?? [], canPlace ?? (_ => true), Ctx());

    [Fact]
    public void PlanListsGridSlotsThenOthers()
    {
        var plan = Plan(nodes: [new("beside-ore-1", new Cell(30, 30), "beside ore-1")], sectors: [new("A1", new Cell(2, 38), "Sector A1")]);
        Assert.Single(plan.Groups);
        Assert.Equal(26, plan.Options.Count);
        Assert.All(plan.Options.Take(24), o => Assert.StartsWith("g1-", o.Id));
        Assert.Equal(["beside-ore-1", "A1"], plan.Options.Skip(24).Select(o => o.Id));
    }

    [Fact]
    public void PlanDropsOtherOptionOnTakenAnchor()
    {
        var plan = Plan(nodes: [new("beside-ore-1", new Cell(12, 10), "beside ore-1")], sectors: [new("A1", new Cell(12, 10), "Sector A1")]);
        Assert.Equal(["g1-c4", "beside-ore-1"], plan.Options.Where(o => o.Anchor == new Cell(12, 10)).Select(o => o.Id));
        Assert.DoesNotContain(plan.Options, o => o.Id == "A1");
    }

    [Fact]
    public void InvalidCandidatesAreNotOffered()
        => Assert.DoesNotContain(Plan(c => c != new Cell(30, 30), sectors: [new("B1", new Cell(30, 30), "Sector B1")]).Options, o => o.Id == "B1");

    [Fact]
    public void NoBuildingsMeansOnlyCandidates()
    {
        var plan = Plan(buildings: [], sectors: [new("A1", new Cell(2, 38), "Sector A1")]);
        Assert.Empty(plan.Groups);
        Assert.Equal(["A1"], plan.Options.Select(o => o.Id));
    }
}
