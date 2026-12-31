using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Text;

/// <summary>Rules sent once as silent context, so per-decision text can stay state only.</summary>
public static class Guide
{
    public static readonly string Text = """
        ## How Towers of Babble works
        You defend against waves of enemies by spelling words. Each level is seeded by a word and has a few waves; between waves you build.

        ### Words and your rack
        Your rack is a set of letter tiles. type_word types a word into the game letter by letter without submitting it, and the game previews what the word will make. Then submit_word hands it to the game to judge, or clear_word returns the letters to your rack; typing another word replaces it. A real noun makes a tower or a harvester, other real words make modifiers. Proper nouns aren't accepted. Letters are spent when the game accepts the word. Rejected words cost nothing and the game shows why. A reroll replaces only the letters left on your rack, not the ones you've typed. The first reroll is free, then it costs 1 ore and doubles with each reroll. The price halves after every wave.

        ### Buildings and modifiers
        Towers attack enemies and harvesters gather resources. While a word is on your cursor the game shows its stats; then you choose where it goes. Modifiers attach to one of your buildings and change it.

        ### Held words
        An accepted word you don't place yet stays held (keep_held). Pick it up again later with pick_up, at no letter cost.

        ### The map
        The map is split into sectors: columns A to F from west to east, rows 1 to 4 from north to south. A1 is the north-west corner. Every building takes a 2 by 2 square.

        ### Enemies
        Enemies come from the spawns listed on the map. Each enemy walks to the nearest building and attacks it, whatever kind it is. Keep the spawns in mind when you place towers. If all your towers and harvesters are destroyed, you lose the level. On harder levels, flanking spawns also send a few basic and elite enemies each wave, never bosses.

        ### Waves
        Each wave has a clock. If enemies are still alive when it runs out, overtime starts and they become frenzied. Clear the last wave to win the level.

        ### Harvesters
        A harvester gathers from the nearest resource node of a type it can gather, within its range. Two harvesters can't mine the same node at the same moment. Wood pays for rack and harvest upgrades, ore for relics and rerolls, and crystal for letter upgrades.

        ### Meta-words
        Buildings placed side by side in a row or column, with no gaps, form a line. Read the first letter of each building, left to right or top to bottom. If those letters spell a building word of 3 or more letters, that's a meta-word: every building in the line gets a bonus of half that word's stats.

        Example: COW, ARROW and TREE placed next to each other in a row read C A T. CAT is a building word, so all three get half of CAT's stats. In the placement grid it looks like this:
          C A T .
        Placing DOG in the free slot after T would make the row read CATD, which isn't a word, and all three lose the bonus. The whole line must spell the word, so place with care.

        The Lines section of the map shows your rows and columns, with gaps you could fill.

        ### Placement options
        Your buildings are drawn as small grids, one per group of buildings that sit close together. Rows are letters from north to south and columns are numbers from west to east. A letter is a building, "." is a free slot and "#" is a slot the game won't accept. Place by slot id, like g1-c4. Slots next to your buildings are listed with what their row and column would read, and whether that spells a meta-word or breaks one. beside-crystal-1 puts a harvester next to node crystal-1, offered only when the harvester can gather it. Sector ids like A1 place in open ground in that sector.

        ### Levels and rank
        Choose a level by typing a building noun. Harder words need a higher rank; clearing levels raises your rank. If a level is locked, the game says so and may suggest other words to play.
        """.Replace("\r\n", "\n");

    /// <summary>Strategy advice the game itself doesn't give; sent only when the StrategyTips config is on.</summary>
    public static readonly string Tips = """
        ## Tips for winning
        These are strategy tips, not game rules.

        ### Placement
        - Enemies attack the nearest building. Keep harvesters far from the enemy spawns, so the enemies reach your towers first.
        - Put your sturdiest towers, with high HP and armor, closest to the spawns, so they take the hits.
        - Place towers in clusters, touching in rows and columns, to spell meta-words.

        ### Words
        - Longer words are generally much stronger than shorter ones.
        - Using the last letter on your rack grants 10 wood, 10 ore and 5 crystal. The rack refills after each wave, so aim to empty it every wave.

        ### Economy
        - Investing in harvesters in the early waves pays off, but always keep enough towers to beat the next wave.
        """.Replace("\r\n", "\n");

    public static string LevelNote(BuildPhaseSnapshot s)
    {
        var lines = new List<string> { $"## New level: {s.LevelWord}" };
        if (s.LevelRules.Count == 0)
            lines.Add("No special rules.");
        else
        {
            lines.Add("Level rules:");
            lines.AddRange(s.LevelRules.Select(r => $"- {r}"));
        }
        return string.Join("\n", lines);
    }
}
