using NeuroTowersOfBabble.Core.Flow;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Tests;

public class WaveReporterTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static DateTime At(double s) => T0.AddSeconds(s);
    private readonly WaveReporter _r = new(TimeSpan.FromSeconds(10));

    [Fact]
    public void Losses_BatchedUntilWindowPasses()
    {
        _r.BuildingDestroyed("FIRE", At(0));
        _r.BuildingDestroyed("RAIN", At(3));
        Assert.Empty(_r.Drain(At(5)));
        Assert.Equal(new[] { ("Destroyed: FIRE, RAIN.", false) }, _r.Drain(At(10)));
        Assert.Empty(_r.Drain(At(30)));
    }

    [Fact]
    public void Losses_RepeatedWordListedPerOccurrence()
    {
        _r.BuildingDestroyed("FIRE", At(0));
        _r.BuildingDestroyed("FIRE", At(1));
        Assert.Equal(new[] { ("Destroyed: FIRE, FIRE.", false) }, _r.Drain(At(10)));
    }

    [Fact]
    public void WaveEnd_FlushesPendingLossesFirst()
    {
        _r.BuildingDestroyed("FIRE", At(0));
        _r.WaveEnded(2, At(1));
        Assert.Equal(new[] { ("Destroyed: FIRE.", false), ("Wave 2 cleared.", false) }, _r.Drain(At(1)));
    }

    [Fact]
    public void LevelEnd_Messages()
    {
        _r.LevelEnded(true, At(0));
        _r.BuildingDestroyed("RAIN", At(1));
        _r.LevelEnded(false, At(2));
        Assert.Equal(new[] { ("You won the level!", false), ("Destroyed: RAIN.", false), ("You lost the level.", false) }, _r.Drain(At(2)));
    }

    [Fact]
    public void WaveStart_IsSilent()
    {
        _r.WaveStarted(3, At(0));
        Assert.Equal(new[] { ("Wave 3 has started.", true) }, _r.Drain(At(0)));
    }

    private static WaveStatus Status(int secondsLeft = 35, bool overtime = false, int enemies = 14,
        IReadOnlyList<string>? sectors = null, IReadOnlyList<DamagedBuilding>? damaged = null, int? total = 7) =>
        new(3, total, secondsLeft, overtime, enemies, sectors ?? ["E2", "F3"],
            damaged ?? [new("b3 HAND", 120, 234, "F2"), new("b1 GAS", 40, 100, "F2")],
            [new("wood", 22), new("ore", 30), new("crystal", 41)]);

    [Fact]
    public void FirstStatusAfterTenSeconds()
    {
        _r.WaveStarted(3, At(0));
        _r.Drain(At(0));
        _r.Status(Status(), At(9));
        Assert.Empty(_r.Drain(At(9)));
        _r.Status(Status(), At(10));
        Assert.Equal(new[] { (WaveReporter.Describe(Status()), true) }, _r.Drain(At(10)));
    }

    [Fact]
    public void StatusRepeatsEveryTen()
    {
        _r.WaveStarted(3, At(0));
        _r.Drain(At(0));
        _r.Status(Status(), At(10));
        _r.Status(Status(), At(15));
        Assert.Single(_r.Drain(At(15)));
        _r.Status(Status(), At(19));
        Assert.Empty(_r.Drain(At(19)));
        _r.Status(Status(), At(20));
        Assert.Single(_r.Drain(At(20)));
    }

    [Fact]
    public void NoStatusAfterWaveEnded()
    {
        _r.WaveStarted(3, At(0));
        _r.WaveEnded(3, At(20));
        _r.Drain(At(20));
        _r.Status(Status(overtime: true), At(21));
        Assert.Empty(_r.Drain(At(21)));
        _r.WaveStarted(4, At(30));
        _r.LevelEnded(false, At(31));
        _r.Drain(At(31));
        _r.Status(Status(), At(60));
        Assert.Empty(_r.Drain(At(60)));
    }

    [Fact]
    public void NoStatusBeforeAnyWave()
    {
        _r.Status(Status(), At(100));
        Assert.Empty(_r.Drain(At(100)));
    }

    [Fact]
    public void OvertimeAnnouncedOnce()
    {
        _r.WaveStarted(3, At(0));
        _r.Drain(At(0));
        _r.Status(Status(overtime: true), At(1));
        Assert.Equal(new[] { ("The wave clock ran out: overtime.", false) }, _r.Drain(At(1)));
        _r.Status(Status(overtime: true), At(2));
        Assert.Empty(_r.Drain(At(2)));
        _r.WaveStarted(4, At(10));
        _r.Drain(At(10));
        _r.Status(Status(overtime: true), At(11));
        Assert.Single(_r.Drain(At(11)));
    }

    [Fact]
    public void WaveBannerAnnouncementSkipped()
    {
        _r.Announcement("Wave 3", At(0));
        _r.Announcement("", At(0));
        Assert.Empty(_r.Drain(At(0)));
        _r.Announcement("The enemy becomes frenzied", At(1));
        Assert.Equal(new[] { ("The enemy becomes frenzied", false) }, _r.Drain(At(1)));
    }

    [Fact]
    public void DescribeFormats()
    {
        Assert.Equal("Wave 3 of 7: 0:35 left. 14 enemies on the map, most in E2 and F3.\n"
            + "Damaged: b3 HAND 120/234 (F2), b1 GAS 40/100 (F2).\nResources: wood 22, ore 30, crystal 41.", WaveReporter.Describe(Status()));
        Assert.Equal("Wave 3 of 7: 1:05 left. No enemies on the map.\nResources: wood 22, ore 30, crystal 41.",
            WaveReporter.Describe(Status(secondsLeft: 65, enemies: 0, sectors: [], damaged: [])));
        Assert.StartsWith("Wave 3: 0:35 left. 1 enemy on the map, in E2.\n",
            WaveReporter.Describe(Status(enemies: 1, sectors: ["E2"], total: null)));
        Assert.StartsWith("Wave 3 of 7: overtime. 2 enemies on the map, most in E2.\n",
            WaveReporter.Describe(Status(overtime: true, enemies: 2, sectors: ["E2"])));
    }
}
