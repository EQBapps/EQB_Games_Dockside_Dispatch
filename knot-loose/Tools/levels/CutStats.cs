using System;
using System.Linq;
using KnotLoose.Core;
// How a knot's random cuts fare: legal cut found, board valid, solvable. Usage: cutstats <knot> <level>
static class CutStats
{
    public static void Run(int knot, int level)
    {
        var def = KnotLibrary.Get(knot);
        var cells = def.Strands.SelectMany(s => s.Cells).ToList();
        int w = 9, h = 11;
        var shift = new Pt((w - (cells.Max(c => c.X) - cells.Min(c => c.X) + 1)) / 2 - cells.Min(c => c.X), (h - (cells.Max(c => c.Y) - cells.Min(c => c.Y) + 1)) / 2 - cells.Min(c => c.Y));
        foreach (bool mix in new[] { false, true })
            for (int pieces = 4; pieces <= 10; pieces++)
            {
                var rng = new Random(pieces * 31 + (mix ? 7 : 0));
                int cut = 0, valid = 0, solvable = 0;
                for (int t = 0; t < 3000; t++)
                {
                    var lv = KnotLevelBuilder.Cut(def, pieces, shift, w, h, rng, mix, Math.Max(8, pieces));
                    if (lv == null) continue; cut++;
                    if (lv.Validate() != null) continue; valid++;
                    if (Solver.Solve(lv).Solvable) solvable++;
                }
                Console.WriteLine($"mix {mix} pieces {pieces}: cut {cut}, valid {valid}, solvable {solvable}");
            }
    }
}
