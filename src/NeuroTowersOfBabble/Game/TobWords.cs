using SticksAndStones.Data;
using SticksAndStones.Game;
using SticksAndStones.Meta;
using UnityEngine;

namespace NeuroTowersOfBabble.Game;

/// <summary>Dictionary lookups the way the game does them. The game keys its dictionary in lowercase.</summary>
internal static class TobWords
{
    public static bool Lookup(string lowerWord, out UnitDef def)
    {
        if (!UnitDatabase.Loaded) UnitDatabase.Load();
        return UnitDatabase.TryGet(lowerWord, out def);
    }

    /// <summary>Whether a run of letters counts as a meta-word, as MetaWords.CollectRun decides.</summary>
    public static bool IsMetaWord(string lowerWord) =>
        CursedWords.Contains(lowerWord) || (Lookup(lowerWord, out var def) && def.kind != "FACTORY");

    /// <summary>The definition the game would build for this word, as Submit does.</summary>
    public static UnitDef? DefFor(string lowerWord)
    {
        if (CursedWords.Contains(lowerWord)) return CursedWords.MakeDef(lowerWord);
        return Lookup(lowerWord, out var def) ? def : null;
    }
}
