using System;
using System.Collections.Generic;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>What to build: board size, rope count and lengths, how tangled.</summary>
    public class GenParams
    {
        public int Width = 9, Height = 11;
        public int Ropes = 6;
        public int MinLength = 3, MaxLength = 8;
        /// <summary>Crossings wanted across the whole board (a target, not a promise).</summary>
        public int Crossings = 4;
        public int Pegs;
        /// <summary>Rope colours in use (up to 6).</summary>
        public int Colors = 6;
        /// <summary>0..1: how much ropes prefer running straight to turning.</summary>
        public double Straightness = 0.55;

        public override string ToString() =>
            $"{Width}x{Height} ropes {Ropes} len {MinLength}-{MaxLength} crossings {Crossings} pegs {Pegs} colours {Colors}";
    }

    /// <summary>
    /// Builds levels backwards from the answer, so every level can be cleared by construction.
    /// Ropes are placed in reverse removal order: the last rope off the deck first. Each new rope comes off before every
    /// rope already placed, so it must
    /// <list type="number">
    /// <item>lie on top wherever it crosses a rope already placed,</item>
    /// <item>have an exit lane clear of every rope, bollard and peg already placed, and</item>
    /// <item>put its bollard outside the exit lanes of every rope already placed (bollards stay on the deck).</item>
    /// </list>
    /// Readability rules: crossings are straight and square, at least 2 cells apart along a rope; a rope never touches
    /// itself; ropes prefer not to run alongside each other.
    /// </summary>
    public static class LevelGenerator
    {
        private const int AttemptsPerRope = 80, AttemptsPerLevel = 40;

        /// <summary>
        /// Null if no board could be built with these settings (try another seed or fewer ropes).
        /// <paramref name="prefill"/>: ropes already on the board (a knot taken apart), which come off after every rope
        /// generated here. Its ropes must already be solvable on their own; <see cref="GenParams.Ropes"/> then counts only
        /// the decoys added round them.
        /// </summary>
        public static LevelData Generate(GenParams p, int seed, LevelData prefill = null)
        {
            var rng = new Random(seed);
            for (int attempt = 0; attempt < AttemptsPerLevel; attempt++)
            {
                var level = TryGenerate(p, rng, prefill);
                if (level != null)
                {
                    level.seed = seed;
                    return level;
                }
            }
            return null;
        }

        private sealed class Builder
        {
            public readonly int W, H;
            public readonly int[,] First, Second, FirstIndex, LaneCount;
            public readonly bool[,] Post;
            public readonly List<List<Pt>> Paths = new List<List<Pt>>();   // tail first, in placement order
            public readonly List<CrossingSpec> Crossings = new List<CrossingSpec>();
            /// <summary>Per rope: the path indexes (tail first) of its crossings, to keep them at least 2 cells apart.</summary>
            public readonly List<List<int>> CrossingIndexes = new List<List<int>>();
            public readonly List<Pt> Pegs = new List<Pt>();

            public Builder(int w, int h)
            {
                W = w; H = h;
                First = new int[w, h]; Second = new int[w, h]; FirstIndex = new int[w, h]; LaneCount = new int[w, h];
                Post = new bool[w, h];
                for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) First[x, y] = Second[x, y] = -1;
            }

            public bool In(Pt p) => p.X >= 0 && p.Y >= 0 && p.X < W && p.Y < H;
            public bool Empty(Pt p) => First[p.X, p.Y] < 0 && !Post[p.X, p.Y];

            /// <summary>The cells from a tip, in its direction, to the edge.</summary>
            public List<Pt> Lane(Pt tip, Dir d)
            {
                var lane = new List<Pt>();
                for (var c = tip + d.Step(); In(c); c += d.Step()) lane.Add(c);
                return lane;
            }

            /// <summary>Does rope <paramref name="rope"/> run straight through this cell (and which way)?</summary>
            public bool StraightThrough(int rope, Pt c, out bool horizontal)
            {
                horizontal = false;
                var path = Paths[rope];
                int i = FirstIndex[c.X, c.Y];
                if (i <= 0 || i >= path.Count - 1) return false;
                var a = Dirs.Between(path[i - 1], path[i]);
                var b = Dirs.Between(path[i], path[i + 1]);
                horizontal = a.Horizontal();
                return a == b;
            }

            /// <summary>
            /// Places ready-made ropes first (so they come off last): paths, their crossings, bollards and reserved lanes.
            /// </summary>
            public void Prefill(LevelData level)
            {
                int start = Paths.Count;
                foreach (var spec in level.ropes)
                {
                    int k = Paths.Count;
                    var path = new List<Pt>();
                    for (int i = 0; i < spec.Length; i++) path.Add(spec.Cell(i));
                    Paths.Add(path);
                    CrossingIndexes.Add(new List<int>());
                    for (int i = 0; i < path.Count; i++)
                    {
                        var c = path[i];
                        if (First[c.X, c.Y] < 0) { First[c.X, c.Y] = k; FirstIndex[c.X, c.Y] = i; }
                        else Second[c.X, c.Y] = k;
                    }
                    Post[path[0].X, path[0].Y] = true;
                    var dir = Dirs.Between(path[path.Count - 2], path[path.Count - 1]);
                    foreach (var c in Lane(path[path.Count - 1], dir)) LaneCount[c.X, c.Y]++;
                }
                foreach (var x in level.crossings)
                {
                    int top = start + x.top, under = start + x.under;
                    Crossings.Add(new CrossingSpec { x = x.x, y = x.y, top = top, under = under });
                    foreach (int r in new[] { top, under }) CrossingIndexes[r].Add(Paths[r].IndexOf(x.Cell));
                }
            }

            /// <summary>A rope already placed in one of the four neighbouring cells.</summary>
            public bool NextToOtherRope(Pt c)
            {
                foreach (var d in Dirs.All)
                {
                    var n = c + d.Step();
                    if (In(n) && First[n.X, n.Y] >= 0) return true;
                }
                return false;
            }
        }

        private static LevelData TryGenerate(GenParams p, Random rng, LevelData prefill)
        {
            var b = new Builder(p.Width, p.Height);
            if (prefill != null) b.Prefill(prefill);

            // Pegs first: everything else is placed around them. Kept off the outer ring so lanes can still leave.
            for (int i = 0, guard = 0; i < p.Pegs && guard < 200; guard++)
            {
                var c = new Pt(rng.Next(1, p.Width - 1), rng.Next(1, p.Height - 1));
                // (Not on a ready-made rope or in its exit lane.)
                if (b.Post[c.X, c.Y] || b.First[c.X, c.Y] >= 0 || b.LaneCount[c.X, c.Y] > 0 || b.Pegs.Any(q => q.Manhattan(c) < 3)) continue;
                b.Post[c.X, c.Y] = true;
                b.Pegs.Add(c);
                i++;
            }

            int crossingsBefore = b.Crossings.Count;
            for (int k = 0; k < p.Ropes; k++)
            {
                int crossingsSoFar = b.Crossings.Count - crossingsBefore;
                bool wantCrossing = crossingsSoFar < (double)p.Crossings * (k + 1) / p.Ropes;
                bool placed = false;
                for (int a = 0; a < AttemptsPerRope && !placed; a++) placed = TryPlaceRope(b, p, rng, wantCrossing);
                if (!placed) return null;
            }
            if (b.Crossings.Count - crossingsBefore < p.Crossings * 0.6) return null;   // came out too loose: try again

            return Finish(b, p, rng);
        }

        private static bool TryPlaceRope(Builder b, GenParams p, Random rng, bool wantCrossing)
        {
            int k = b.Paths.Count;

            // 1. A tip with a clear exit lane (no rope or post in it).
            var tip = new Pt(rng.Next(b.W), rng.Next(b.H));
            if (!b.Empty(tip)) return false;
            Dir dir = Dir.Up;
            List<Pt> lane = null;
            foreach (var d in Dirs.All.OrderBy(_ => rng.Next()))
            {
                if (!b.In(tip - d.Step())) continue;
                var l = b.Lane(tip, d);
                if (l.All(b.Empty)) { dir = d; lane = l; break; }
            }
            if (lane == null) return false;
            var laneSet = new HashSet<Pt>(lane);

            // 2. Walk back from the tip to the tail.
            int target = rng.Next(p.MinLength, p.MaxLength + 1), cap = p.MaxLength + 4;
            var path = new List<Pt> { tip };          // tip first while walking
            var own = new HashSet<Pt> { tip };
            Dir outDir = dir;                         // direction from the current cell towards the tip
            int lastCrossing = -10;
            var pending = new List<(int rope, int index)>();   // crossings made on this walk, on the other ropes' paths
            var options = new List<(Dir dir, Pt cell, double weight, bool crossing)>();

            while (true)
            {
                var cur = path[path.Count - 1];
                bool curCrossing = b.First[cur.X, cur.Y] >= 0;
                bool tailOk = path.Count >= Math.Max(2, p.MinLength) && !curCrossing && b.LaneCount[cur.X, cur.Y] == 0;
                if (path.Count >= target && tailOk) break;
                if (path.Count >= cap) return false;

                options.Clear();
                foreach (var hIn in path.Count == 1 || curCrossing ? new[] { outDir } : new[] { outDir, outDir.TurnLeft(), outDir.TurnRight() })
                {
                    var c = cur - hIn.Step();
                    if (!b.In(c) || own.Contains(c) || laneSet.Contains(c) || b.Post[c.X, c.Y]) continue;
                    bool touchesSelf = false;
                    foreach (var d in Dirs.All)
                    {
                        var n = c + d.Step();
                        if (n != cur && own.Contains(n)) { touchesSelf = true; break; }
                    }
                    if (touchesSelf) continue;

                    bool crossing = false;
                    int other = b.First[c.X, c.Y];
                    if (other >= 0)
                    {
                        // Only straight across a straight stretch of one other rope, square to it, and not too close to
                        // this rope's last crossing. The walk must also be able to carry on straight beyond it.
                        if (b.Second[c.X, c.Y] >= 0) continue;
                        if (!b.StraightThrough(other, c, out bool otherHorizontal) || otherHorizontal == hIn.Horizontal()) continue;
                        if (path.Count - lastCrossing < 3) continue;
                        // ... and not too close to the other rope's own crossings either.
                        int oi = b.FirstIndex[c.X, c.Y];
                        if (b.CrossingIndexes[other].Exists(j => Math.Abs(j - oi) < 3)) continue;
                        if (pending.Exists(q => q.rope == other && Math.Abs(q.index - oi) < 3)) continue;
                        var beyond = c - hIn.Step();
                        if (!b.In(beyond)) continue;
                        crossing = true;
                    }

                    double w = hIn == outDir ? 1 + 4 * p.Straightness : 1;
                    if (crossing) w *= wantCrossing ? 6 : 0.4;
                    else if (b.NextToOtherRope(c)) w *= 0.3;
                    options.Add((hIn, c, w, crossing));
                }
                if (options.Count == 0) return false;

                double total = options.Sum(o => o.weight), roll = rng.NextDouble() * total;
                var pick = options[options.Count - 1];
                foreach (var o in options)
                {
                    roll -= o.weight;
                    if (roll <= 0) { pick = o; break; }
                }
                path.Add(pick.cell);
                own.Add(pick.cell);
                outDir = pick.dir;
                if (pick.crossing)
                {
                    lastCrossing = path.Count - 1;
                    pending.Add((b.First[pick.cell.X, pick.cell.Y], b.FirstIndex[pick.cell.X, pick.cell.Y]));
                }
            }

            // 3. Commit: the new rope lies on top at every crossing; its tail becomes a bollard; its lane is reserved.
            path.Reverse();
            b.Paths.Add(path);
            b.CrossingIndexes.Add(new List<int>());
            for (int i = 0; i < path.Count; i++)
            {
                var c = path[i];
                int other = b.First[c.X, c.Y];
                if (other >= 0)
                {
                    b.Second[c.X, c.Y] = k;
                    b.Crossings.Add(new CrossingSpec { x = c.X, y = c.Y, top = k, under = other });
                    b.CrossingIndexes[k].Add(i);
                    b.CrossingIndexes[other].Add(b.FirstIndex[c.X, c.Y]);
                }
                else
                {
                    b.First[c.X, c.Y] = k;
                    b.FirstIndex[c.X, c.Y] = i;
                }
            }
            var tail = path[0];
            b.Post[tail.X, tail.Y] = true;
            foreach (var c in lane) b.LaneCount[c.X, c.Y]++;
            return true;
        }

        /// <summary>Colours (neighbours and crossing ropes differ), a shuffled rope order (so the file doesn't give away the answer).</summary>
        private static LevelData Finish(Builder b, GenParams p, Random rng)
        {
            int n = b.Paths.Count;
            var conflicts = new HashSet<int>[n];
            for (int i = 0; i < n; i++) conflicts[i] = new HashSet<int>();
            foreach (var x in b.Crossings) { conflicts[x.top].Add(x.under); conflicts[x.under].Add(x.top); }
            for (int r = 0; r < n; r++)
                foreach (var c in b.Paths[r])
                    foreach (var d in Dirs.All)
                    {
                        var q = c + d.Step();
                        if (!b.In(q)) continue;
                        foreach (int o in new[] { b.First[q.X, q.Y], b.Second[q.X, q.Y] })
                            if (o >= 0 && o != r) { conflicts[r].Add(o); conflicts[o].Add(r); }
                    }

            int colours = Math.Max(2, Math.Min(6, p.Colors));
            var colour = new int[n];
            var used = new int[colours];
            var palette = Enumerable.Range(0, 6).OrderBy(_ => rng.Next()).Take(colours).ToArray();
            for (int r = 0; r < n; r++)
            {
                int best = -1;
                for (int c = 0; c < colours; c++)
                {
                    bool clash = false;
                    foreach (int o in conflicts[r]) if (o < r && colour[o] == c) { clash = true; break; }
                    if (clash) continue;
                    if (best < 0 || used[c] < used[best]) best = c;
                }
                if (best < 0) best = Enumerable.Range(0, colours).OrderBy(c => used[c]).First();
                colour[r] = best;
                used[best]++;
            }

            var order = Enumerable.Range(0, n).OrderBy(_ => rng.Next()).ToArray();   // order[newIndex] = placement index
            var newIndex = new int[n];
            for (int i = 0; i < n; i++) newIndex[order[i]] = i;

            var level = new LevelData { width = p.Width, height = p.Height };
            foreach (int r in order) level.ropes.Add(RopeSpec.From(b.Paths[r], palette[colour[r]]));
            foreach (var x in b.Crossings)
                level.crossings.Add(new CrossingSpec { x = x.x, y = x.y, top = newIndex[x.top], under = newIndex[x.under] });
            level.pegs = b.Pegs.SelectMany(q => new[] { q.X, q.Y }).ToArray();
            return level;
        }
    }
}
