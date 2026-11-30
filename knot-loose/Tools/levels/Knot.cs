using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KnotLoose.Core;
// Checks one knot definition: Validate(), its crossings, and a JSON dump (grid cells, curve points, crossings) that a
// renderer can draw. Usage: knot <index> [out.json]
static class Knot
{
    public static void Run(int index, string outPath)
    {
        var def = KnotLibrary.Get(index);
        if (def == null) { Console.WriteLine($"knot {index}: not drawn"); return; }
        Console.WriteLine($"knot {index} ({def.Info.Name}): {def.Validate() ?? "valid"}");
        Console.WriteLine($"  {def.Crossings.Count} crossings, working strand {def.Working.Cells.Count} cells, tie from {def.TieFrom}, steps end {string.Join(",", def.Steps.Select(s => s.End))}");
        for (int k = 0; k < def.Crossings.Count; k++)
        {
            var x = def.Crossings[k];
            Console.WriteLine($"  {k + 1,2}. {x.Cell}  strand {x.FirstStrand}[{x.FirstIndex}] x {x.LaterStrand}[{x.LaterIndex}]  later {(x.LaterOver ? "over" : "under")}  step {def.StepOf(x.LaterIndex) + 1}{(x.LaterStrand == def.WorkingStrand && x.LaterIndex >= def.TieFrom ? " (tie-it)" : "")}");
        }
        if (def.Curves != null)
        {
            var c = def.Curves;
            Console.WriteLine($"  curve crossings {c.Crossings.Count}: {string.Join(" ", c.Crossings.Select(x => $"{x.first}x{x.later}@{x.at}"))}");
            // Each Tie-it crossing must fall in the same step (and on the same side of the pick-up point) on both versions.
            int w = def.WorkingStrand;
            float tie = c.DistAtControl(w, c.TieFrom);
            var ends = c.StepEnds.Select(e => c.DistAtControl(w, e)).ToList();
            for (int k = 0; k < Math.Min(c.Crossings.Count, def.Crossings.Count); k++)
            {
                var g = def.Crossings[k];
                if (g.LaterStrand != w) continue;
                var x = c.Crossings[k];
                bool gTie = g.LaterIndex >= def.TieFrom, cTie = x.laterAt >= tie;
                int gs = def.StepOf(g.LaterIndex), cs = ends.Count(e => x.laterAt > e);
                if (gTie != cTie || (gTie && gs != cs))
                    Console.WriteLine($"  MISMATCH crossing {k + 1}: grid step {gs + 1}{(gTie ? "" : " (before tie)")}, curve step {cs + 1}{(cTie ? "" : " (before tie)")}");
            }
        }
        // The knot's level must build even with one candidate (CoreRulesTests: BakedKnotLevels_HoldTheirKnot_AndCanBeCleared).
        for (int n = 1; n <= Curriculum.LaunchLevels; n++)
            if (Curriculum.KnotIndex(n) == index)
            {
                var one = KnotLevelBuilder.Build(def, n, 1);
                Console.WriteLine($"  level {n}: one-candidate build {(one == null ? "FAILS" : $"ok, {one.ropes.Count} ropes, {one.crossings.Count} crossings, solvable {Solver.Solve(new Board(one)).Solvable}")}");
            }
        if (outPath == null) return;
        var dump = new
        {
            name = def.Info.Name,
            obj = def.ObjectCells.Select(p => new[] { p.X, p.Y }).ToArray(),
            strands = def.Strands.Select(s => new { color = s.Color, cells = s.Cells.Select(p => new[] { p.X, p.Y }).ToArray() }).ToArray(),
            crossings = def.Crossings.Select(x => new { cell = new[] { x.Cell.X, x.Cell.Y }, first = x.FirstStrand, firstIndex = x.FirstIndex, later = x.LaterStrand, laterIndex = x.LaterIndex, laterOver = x.LaterOver }).ToArray(),
            tieFrom = def.TieFrom,
            steps = def.Steps.Select(s => new { end = s.End, text = s.Text }).ToArray(),
            curve = def.Curves == null ? null : new
            {
                obj = def.Curves.HasObject ? new[] { new[] { def.Curves.ObjectA.X, def.Curves.ObjectA.Y }, new[] { def.Curves.ObjectB.X, def.Curves.ObjectB.Y } } : null,
                strands = def.Curves.Points.Select(s => s.Select(p => new[] { p.X, p.Y }).ToArray()).ToArray(),
                dist = def.Curves.Dist.Select(d => d.ToArray()).ToArray(),
                controls = def.Curves.Controls.Select(s => s.Select(p => new[] { p.X, p.Y }).ToArray()).ToArray(),
                tieFrom = def.Curves.TieFrom,
                stepEnds = def.Curves.StepEnds.ToArray(),
                crossings = def.Curves.Crossings.Select((x, k) => new { first = x.first, firstAt = x.firstAt, later = x.later, laterAt = x.laterAt, at = new[] { x.at.X, x.at.Y }, laterOver = k < def.Crossings.Count && def.Crossings[k].LaterOver }).ToArray(),
            },
        };
        File.WriteAllText(outPath, JsonSerializer.Serialize(dump, new JsonSerializerOptions { WriteIndented = false }));
        Console.WriteLine($"  wrote {outPath}");
    }
}
