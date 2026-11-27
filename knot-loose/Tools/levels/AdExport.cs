using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KnotLoose.Core;
// Exports one plain level (no links, knots, hatches, tarps, wet or tied ropes) for the playable ad: each rope's cells
// (tip first), exit lane, colour, the crossings (which rope is on top) and the pegs, plus each rope's blockers: the
// ropes that must be gone before it can be pulled. Checked against the game's own Board.CanPull on random decks.
static class AdExport
{
    public static void Run(string dir, int n, string outPath)
    {
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var level = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(dir, $"level_{n:000}.json")), opts);
        var b = new Board(level);
        int R = b.RopeCount;
        var blockers = new int[R][];
        for (int r = 0; r < R; r++)
        {
            var solo = new bool[R]; solo[r] = true;
            if (!b.CanPull(r, solo)) throw new Exception($"rope {r} is blocked on an empty deck (a post or hatch): not a plain level");
            blockers[r] = Enumerable.Range(0, R).Where(q => q != r && !b.CanPull(r, Enumerable.Range(0, R).Select(i => i == r || i == q).ToArray())).ToArray();
        }
        var rng = new Random(1);
        for (int t = 0; t < 20000; t++)
        {
            var deck = Enumerable.Range(0, R).Select(_ => rng.NextDouble() < 0.6).ToArray();
            for (int r = 0; r < R; r++)
            {
                if (!deck[r]) continue;
                bool mine = !blockers[r].Any(q => deck[q]);
                if (mine != b.CanPull(r, deck)) throw new Exception($"blockers don't match CanPull for rope {r}");
            }
        }
        // tip first: the path end next to the exit lane
        object Pt(Pt p) => new[] { p.X, p.Y };
        var ropes = Enumerable.Range(0, R).Select(r =>
        {
            var path = b.Paths[r].ToList();
            var lane0 = b.Lanes[r].Length > 0 ? b.Lanes[r][0] : path[0];
            double d0 = Math.Abs(path[0].X - lane0.X) + Math.Abs(path[0].Y - lane0.Y);
            double d1 = Math.Abs(path[^1].X - lane0.X) + Math.Abs(path[^1].Y - lane0.Y);
            if (d1 < d0) path.Reverse();
            return new { color = level.ropes[r].color, cells = path.Select(Pt).ToArray(), lane = b.Lanes[r].Select(Pt).ToArray(), blockers = blockers[r] };
        }).ToArray();
        var crossings = Enumerable.Range(0, R).SelectMany(r => b.Crossings[r].Where(c => c.onTop).Select(c => new { cell = Pt(c.cell), top = r, under = c.other })).ToArray();
        var outObj = new { level = n, width = b.Width, height = b.Height, hard = level.hard, ropes, crossings, pegs = Enumerable.Range(0, level.PegCount).Select(i => Pt(level.Peg(i))).ToArray() };
        File.WriteAllText(outPath, JsonSerializer.Serialize(outObj, new JsonSerializerOptions { IncludeFields = true }));
        Console.WriteLine($"level {n}: {R} ropes, {crossings.Length} crossings, blockers checked on 20000 decks; wrote {outPath}");
    }
}
