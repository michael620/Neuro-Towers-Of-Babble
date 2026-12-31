using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Tests;

internal static class TestArgs
{
    public static Dictionary<string, string?> Of(params (string k, string? v)[] kv) => kv.ToDictionary(p => p.k, p => p.v);

    public static void AssertError(string expected, Validation v)
    {
        Assert.Null(v.Command);
        Assert.Equal(expected, v.Error);
    }
}
