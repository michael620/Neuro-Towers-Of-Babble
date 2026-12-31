using NeuroTowersOfBabble.Core.Words;

namespace NeuroTowersOfBabble.Core.Tests;

public class WordCheckTests
{
    [Fact] public void Normalize_TrimsAndUppercases() => Assert.Equal("FIRE", WordCheck.Normalize(" Fire\n"));
    [Fact] public void Missing_NoneWhenRackCovers() => Assert.Empty(WordCheck.Missing("FIRE", "ERIFX".ToList()));
    [Fact] public void Missing_CountsDuplicates() => Assert.Equal(new[] { 'E' }, WordCheck.Missing("TREE", "TRES".ToList()));
    [Fact] public void Missing_RackCaseInsensitive() => Assert.Empty(WordCheck.Missing("RAIN", "rain".ToList()));
    [Fact] public void Missing_ListsInWordOrder() => Assert.Equal(new[] { 'Q', 'K' }, WordCheck.Missing("QUICK", "UIC".ToList()));
}
