using System;
using System.Collections.Generic;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>
    /// Builds a knot level (GDD: "Knot levels are shaped by hand"):
    /// <list type="number">
    /// <item>the knot's ropes (not the object it was tied round) are laid on the grid, centred;</item>
    /// <item>they are cut into 4–8 pieces that keep the knot's over / under order. Every place a rope crosses itself must
    /// be cut apart (a piece can't cross itself), no piece may start or end on a crossing, and each piece gets a bollard
    /// at one end and an arrowhead at the other;</item>
    /// <item>the solver throws out cuts that deadlock (a knot's crossings go round in a circle, so some cuts can't be
    /// undone in any order);</item>
    /// <item>the generator adds decoy ropes round the knot, which come off first.</item>
    /// </list>
    /// Many cuts are tried; the board whose casual-player win rate is nearest the level's target is kept.
    /// </summary>
    public static class KnotLevelBuilder
    {
        /// <summary>How many pieces the knot is cut into on a level (GDD: 4–8; more as the game goes on).</summary>
        public static int Pieces(int level) => Math.Min(8, 4 + Math.Max(0, level - 3) / 12);

        /// <summary>Null if no cut of this knot works on this level's board.</summary>
        public static LevelData Build(KnotDef def, int level, int candidates = 10)
        {
            var p = Curriculum.Params(level);
            var cells = def.Strands.SelectMany(s => s.Cells).ToList();
            int minX = cells.Min(c => c.X), maxX = cells.Max(c => c.X), minY = cells.Min(c => c.Y), maxY = cells.Max(c => c.Y);
            // The board grows to hold the knot if it must (only ever up to the full 9 x 11 deck).
            p.Width = Math.Max(p.Width, Math.Min(9, maxX - minX + 1));
            p.Height = Math.Max(p.Height, Math.Min(11, maxY - minY + 1));
            if (maxX - minX + 1 > p.Width || maxY - minY + 1 > p.Height) return null;
            var shift = new Pt((p.Width - (maxX - minX + 1)) / 2 - minX, (p.Height - (maxY - minY + 1)) / 2 - minY);

            double target = Curriculum.TargetWinRate(level);
            var rng = new Random(level * 7919 + 17);
            LevelData best = null;
            double bestScore = double.MaxValue;
            // Some knots can't be undone in so few pieces (every cut leaves a circle of ropes each lying on the next):
            // then one more piece at a time.
            for (int pieces = Pieces(level); pieces <= 8 && best == null; pieces++)
            {
            int decoys = Math.Max(0, p.Ropes - pieces);
            int found = 0;
            for (int trial = 0; trial < 3000 && found < candidates; trial++)
            {
                var knot = Cut(def, pieces, shift, p.Width, p.Height, rng);
                if (knot == null || knot.Validate() != null || !Solver.Solve(knot).Solvable) continue;

                var gp = new GenParams
                {
                    Width = p.Width, Height = p.Height, Ropes = decoys, Pegs = 0, Colors = Math.Max(p.Colors, 5),
                    MinLength = p.MinLength, MaxLength = p.MaxLength,
                    Crossings = decoys == 0 ? 0 : Math.Max(1, decoys / 2),
                };
                var data = LevelGenerator.Generate(gp, level * 1000 + trial, knot);
                if (data == null) continue;
                var board = new Board(data);
                if (!Solver.Solve(board).Solvable) continue;
                found++;
                double score = Math.Abs(Solver.CasualWinRate(board, 300, level) - target);
                if (score < bestScore) { bestScore = score; best = data; }
            }
            }
            if (best == null) return null;
            best.number = level;
            best.hard = Curriculum.IsHard(level);
            best.knot = def.Knot;
            return best;
        }

        /// <summary>One random cut of the knot into <paramref name="pieces"/> ropes, or null if this try broke a rule.</summary>
        public static LevelData Cut(KnotDef def, int pieces, Pt shift, int width, int height, Random rng)
        {
            int strands = def.Strands.Count;
            if (pieces < strands) pieces = strands;

            // Cells of each strand that are rope-on-rope crossings (crossings with the object vanish with it).
            var crossingIdx = new HashSet<int>[strands];
            for (int s = 0; s < strands; s++) crossingIdx[s] = new HashSet<int>();
            foreach (var x in def.Crossings)
            {
                if (x.WithObject) continue;
                crossingIdx[x.FirstStrand].Add(x.FirstIndex);
                crossingIdx[x.LaterStrand].Add(x.LaterIndex);
            }

            // Candidate cuts: (strand, index, gap). Without a gap the cut falls between cells index-1 and index; with a
            // gap, cell index is left out. Cells next to a cut become rope ends, so none of them may be a crossing.
            var options = new List<(int s, int i, bool gap)>();
            for (int s = 0; s < strands; s++)
            {
                int n = def.Strands[s].Cells.Count;
                for (int i = 2; i < n - 1; i++)
                {
                    if (!crossingIdx[s].Contains(i - 1) && !crossingIdx[s].Contains(i)) options.Add((s, i, false));
                    if (i < n - 2 && !crossingIdx[s].Contains(i - 1) && !crossingIdx[s].Contains(i) && !crossingIdx[s].Contains(i + 1))
                        options.Add((s, i, true));
                }
            }

            // 1. Cuts that must be made: a piece can't cross itself, and the pieces' "lies on top of" order can't go
            //    round in a circle. Each round finds one such problem and cuts one of the pieces involved, between the
            //    two crossings that cause it.
            var chosen = new List<(int s, int i, bool gap)>();
            bool Fits((int s, int i, bool gap) o) => !chosen.Any(c => c.s == o.s && Math.Abs(c.i - o.i) < 4);
            bool CutBetween(int s, int lo, int hi)
            {
                var pick = options.Where(o => o.s == s && o.i > lo && o.i <= hi && (!o.gap || o.i < hi) && Fits(o))
                                  .OrderBy(_ => rng.Next()).FirstOrDefault();
                if (pick.i == 0) return false;
                chosen.Add(pick);
                return true;
            }
            for (int round = 0; ; round++)
            {
                if (round > 24 || chosen.Count + strands > 8) return null;
                var problem = FindProblem(def, Owners(def, strands, chosen));
                if (problem == null) break;
                bool cut = false;
                foreach (var (s, lo, hi) in problem.OrderBy(_ => rng.Next()))
                    if (CutBetween(s, lo, hi)) { cut = true; break; }
                if (!cut) return null;
            }

            // 2. More cuts at random, up to the number of pieces wanted.
            foreach (var o in options.OrderBy(_ => rng.Next()))
            {
                if (chosen.Count + strands >= pieces) break;
                if (Fits(o)) chosen.Add(o);
            }
            if (chosen.Count + strands < pieces) return null;

            var ropes = new List<List<Pt>>();
            var owner = new Dictionary<(int s, int i), int>();   // strand cell -> rope piece
            for (int s = 0; s < strands; s++)
            {
                var cuts = chosen.Where(c => c.s == s).OrderBy(c => c.i).ToList();
                var cells = def.Strands[s].Cells;
                int start = 0;
                foreach (var cut in cuts.Concat(new[] { (s, cells.Count, false) }))
                {
                    int end = cut.Item2;   // exclusive
                    var piece = new List<Pt>();
                    for (int i = start; i < end; i++)
                    {
                        owner[(s, i)] = ropes.Count;
                        piece.Add(cells[i] + shift);
                    }
                    if (piece.Count < 3 || piece.Distinct().Count() != piece.Count) return null;   // too short, or crosses itself
                    ropes.Add(piece);
                    start = cut.Item3 ? end + 1 : end;
                }
            }

            var level = new LevelData { width = width, height = height };
            for (int r = 0; r < ropes.Count; r++)
            {
                if (rng.Next(2) == 0) ropes[r].Reverse();   // which end gets the bollard
                level.ropes.Add(RopeSpec.From(ropes[r], r % 6));
            }
            foreach (var x in def.Crossings)
            {
                if (x.WithObject) continue;
                int a = owner[(x.FirstStrand, x.FirstIndex)], b = owner[(x.LaterStrand, x.LaterIndex)];
                var cell = x.Cell + shift;
                level.crossings.Add(new CrossingSpec { x = cell.X, y = cell.Y, top = x.LaterOver ? b : a, under = x.LaterOver ? a : b });
            }
            return level;
        }

        /// <summary>Which piece each strand cell falls in, for a set of cuts (a gap cell belongs to no piece).</summary>
        private static Dictionary<(int s, int i), int> Owners(KnotDef def, int strands, List<(int s, int i, bool gap)> cuts)
        {
            var own = new Dictionary<(int s, int i), int>();
            int piece = 0;
            for (int s = 0; s < strands; s++)
            {
                var gaps = new HashSet<int>();
                var starts = new HashSet<int>();
                foreach (var c in cuts)
                {
                    if (c.s != s) continue;
                    if (c.gap) { gaps.Add(c.i); starts.Add(c.i + 1); }
                    else starts.Add(c.i);
                }
                int n = def.Strands[s].Cells.Count;
                for (int i = 0; i < n; i++)
                {
                    if (starts.Contains(i)) piece++;
                    if (gaps.Contains(i)) continue;
                    own[(s, i)] = piece;
                }
                piece++;
            }
            return own;
        }

        /// <summary>
        /// A reason the pieces can't be undone, as the stretches (strand, from index, to index) where one cut would fix it:
        /// a piece crossing itself, or a circle of pieces each lying on the next. Null if there is none.
        /// </summary>
        private static List<(int s, int lo, int hi)> FindProblem(KnotDef def, Dictionary<(int s, int i), int> own)
        {
            // A piece through the same cell twice.
            foreach (var x in def.Crossings)
                if (!x.WithObject && x.FirstStrand == x.LaterStrand && own[(x.FirstStrand, x.FirstIndex)] == own[(x.LaterStrand, x.LaterIndex)])
                    return new List<(int, int, int)> { (x.FirstStrand, x.FirstIndex, x.LaterIndex) };

            // "Lies on top of" edges between pieces, each with the crossing that makes it.
            var edges = new Dictionary<int, List<(int to, KnotCrossing via)>>();
            foreach (var x in def.Crossings)
            {
                if (x.WithObject) continue;
                int a = own[(x.FirstStrand, x.FirstIndex)], b = own[(x.LaterStrand, x.LaterIndex)];
                int top = x.LaterOver ? b : a, under = x.LaterOver ? a : b;
                if (!edges.TryGetValue(top, out var list)) edges[top] = list = new List<(int, KnotCrossing)>();
                list.Add((under, x));
            }

            // A circle, by depth-first search: path holds (piece, crossing used to reach it).
            var state = new Dictionary<int, int>();   // 1 on the path, 2 finished
            var path = new List<(int piece, KnotCrossing via)>();
            List<(int piece, KnotCrossing via)> circle = null;
            bool Visit(int p)
            {
                state[p] = 1;
                if (edges.TryGetValue(p, out var outs))
                    foreach (var (to, via) in outs)
                    {
                        if (state.TryGetValue(to, out int st) && st == 1)
                        {
                            int from = path.FindIndex(e => e.piece == to);
                            circle = path.GetRange(from, path.Count - from);
                            circle[0] = (to, via);   // the crossing that closes the circle leads back into its first piece
                            return true;
                        }
                        if (state.ContainsKey(to)) continue;
                        path.Add((to, via));
                        if (Visit(to)) return true;
                        path.RemoveAt(path.Count - 1);
                    }
                state[p] = 2;
                return false;
            }
            foreach (int p in edges.Keys.ToList())
            {
                if (state.ContainsKey(p)) continue;
                path.Clear();
                path.Add((p, null));
                if (Visit(p)) break;
            }
            if (circle == null) return null;

            // Each piece in the circle lies under the crossing that leads into it and on top at the one leading out.
            // Cutting it anywhere between those two breaks the circle.
            var fixes = new List<(int, int, int)>();
            for (int k = 0; k < circle.Count; k++)
            {
                int piece = circle[k].piece;
                var into = circle[k].via;
                var outOf = circle[(k + 1) % circle.Count].via;
                var a = Pass(into, piece, own);
                var b = Pass(outOf, piece, own);
                if (a.s < 0 || b.s < 0 || a.s != b.s) continue;
                fixes.Add((a.s, Math.Min(a.i, b.i), Math.Max(a.i, b.i)));
            }
            return fixes;
        }

        /// <summary>The stretch of a crossing that lies in the given piece.</summary>
        private static (int s, int i) Pass(KnotCrossing x, int piece, Dictionary<(int s, int i), int> own)
        {
            if (own.TryGetValue((x.FirstStrand, x.FirstIndex), out int a) && a == piece) return (x.FirstStrand, x.FirstIndex);
            if (own.TryGetValue((x.LaterStrand, x.LaterIndex), out int b) && b == piece) return (x.LaterStrand, x.LaterIndex);
            return (-1, -1);
        }
    }
}
