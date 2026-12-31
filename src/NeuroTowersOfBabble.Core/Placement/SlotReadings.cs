using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Placement;

/// <summary>What a slot's row and column would read with the held word's letter placed there.</summary>
public static class SlotReadings
{
    /// <summary><paramref name="letters"/> are keyed by lattice index, with J increasing northward. Null when neither axis reads anything.</summary>
    public static string? Describe(IReadOnlyDictionary<(int I, int J), char> letters, (int I, int J) slot, GridContext ctx)
    {
        var parts = new[] { Axis("row", (1, 0)), Axis("column", (0, -1)) }.Where(p => p != null).ToList();
        return parts.Count == 0 ? null : string.Join(" · ", parts);

        string? Axis(string name, (int Di, int Dj) d)
        {
            bool Occupied((int, int) p) => p == slot || letters.ContainsKey(p);
            char At((int I, int J) p) => p == slot ? ctx.HeldLetter : letters[p];
            (int, int) Step((int I, int J) p, int k) => (p.I + d.Di * k, p.J + d.Dj * k);

            var start = slot;
            while (Occupied(Step(start, -1))) start = Step(start, -1);
            var end = slot;
            while (Occupied(Step(end, 1))) end = Step(end, 1);

            var run = Collect(start, end);
            var tokens = run.Select(c => c.ToString()).ToList();
            var joined = false;
            if (!Occupied(Step(start, -1)) && Occupied(Step(start, -2)))
            {
                var e = Step(start, -2);
                var s = e;
                while (Occupied(Step(s, -1))) s = Step(s, -1);
                tokens.InsertRange(0, Collect(s, e).Select(c => c.ToString()).Append("_"));
                joined = true;
            }
            if (!Occupied(Step(end, 1)) && Occupied(Step(end, 2)))
            {
                var s = Step(end, 2);
                var e = s;
                while (Occupied(Step(e, 1))) e = Step(e, 1);
                tokens.Add("_");
                tokens.AddRange(Collect(s, e).Select(c => c.ToString()));
                joined = true;
            }
            if (run.Length == 1 && !joined) return null;

            var text = $"{name} {string.Join(" ", tokens)}";
            if (IsMeta(run)) return text + $", spells {run} (+50% to each)";
            var at = Distance(start, slot);
            foreach (var side in new[] { run.Substring(0, at), run.Substring(at + 1) })
                if (IsMeta(side)) text += $", breaks {side}";
            return text;

            string Collect((int, int) from, (int, int) to)
            {
                var chars = new List<char>();
                for (var p = from; ; p = Step(p, 1))
                {
                    chars.Add(char.ToUpperInvariant(At(p)));
                    if (p == to) break;
                }
                return new string(chars.ToArray());
            }

            int Distance((int I, int J) a, (int I, int J) b) => d.Di != 0 ? (b.I - a.I) * d.Di : (b.J - a.J) * d.Dj;
        }

        bool IsMeta(string word)
        {
            if (word.Length < 3) return false;
            var lower = word.ToLowerInvariant();
            return ctx.IsMetaWord(lower) || (ctx.Mirrored && ctx.IsMetaWord(new string(lower.Reverse().ToArray())));
        }
    }
}
