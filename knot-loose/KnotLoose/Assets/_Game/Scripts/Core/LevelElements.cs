using System;
using System.Collections.Generic;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>
    /// Adds the elements a level number calls for to a generated board (GDD: "Mechanics and when they arrive", and
    /// "Elements for the level number are added after, and the level is checked again"):
    /// <list type="bullet">
    /// <item><b>Tied ropes</b> (level 15): a crossing whose two ropes are knotted; the first tap on either loosens it.
    /// It costs a move, never a heart, so the level stays solvable.</item>
    /// <item><b>Hatches</b> (level 35): a colour gate in an exit lane. Only placed where every lane through it belongs to
    /// a rope of its colour, so it never blocks a rope for good: the player has to read the colours to see that.</item>
    /// <item><b>Wet ropes</b> (level 45): a move counter; at 0 the rope swells, costs a heart and starts again. Each
    /// counter is long enough for a player who frees that rope early (the solver checks), so it never makes a level
    /// unwinnable.</item>
    /// </list>
    /// A new element arrives on its own (one of it) on its first level.
    /// </summary>
    public static class LevelElements
    {
        public static int Ties(int level) => level < Curriculum.TiesFrom ? 0 : Math.Min(3, 1 + (level - Curriculum.TiesFrom) / 25);
        public static int Hatches(int level) => level < Curriculum.HatchesFrom ? 0 : Math.Min(3, 1 + (level - Curriculum.HatchesFrom) / 30);
        public static int WetRopes(int level) => level < Curriculum.WetFrom ? 0 : Math.Min(2, 1 + (level - Curriculum.WetFrom) / 40);
        public static int Links(int level) => level < Curriculum.LinksFrom ? 0 : Math.Min(3, 1 + (level - Curriculum.LinksFrom) / 30);
        public static int Tarps(int level) => level < Curriculum.TarpsFrom ? 0 : Math.Min(2, 1 + (level - Curriculum.TarpsFrom) / 40);
        public static int Pulleys(int level) => level < Curriculum.PulleysFrom ? 0 : Math.Min(2, 1 + (level - Curriculum.PulleysFrom) / 40);

        /// <summary>Adds the elements in place. Deterministic for a seed.</summary>
        public static void Add(LevelData data, int level, int seed)
        {
            var rng = new Random(seed * 31 + 5);
            AddPulleys(data, Pulleys(level), rng);
            AddLinks(data, Links(level), rng, level == Curriculum.LinksFrom);
            AddTies(data, Ties(level), rng);
            AddHatches(data, Hatches(level), rng);
            AddWet(data, WetRopes(level), rng);
            AddTarps(data, Tarps(level), rng);
        }

        /// <summary>
        /// Links: a leader and a follower. When the leader leaves, the follower slides up to 2 cells along its lane and
        /// stops at anything in the way, where it can block other ropes. Candidates are tried on the real rules: a link
        /// is kept only if the level stays solvable, and links where careless play can run into a dead end (an order
        /// puzzle) are preferred, the gentlest one on the level that brings them in.
        /// </summary>
        private static void AddLinks(LevelData data, int count, Random rng, bool intro)
        {
            if (count <= 0) return;
            var board = new Board(data);
            // Followers that can trap: a rope C lies on top of the follower, and the cells the follower would be dragged
            // into are in C's exit lane. Pull the leader before C and neither C nor the follower can ever move.
            var trapping = new HashSet<int>();
            for (int f = 0; f < board.RopeCount; f++)
            {
                var lane = board.Lanes[f];
                for (int k = 0; k < Math.Min(Board.DragCells, lane.Length); k++)
                    for (int i = 0; i < board.Crossings[f].Count; i++)
                    {
                        var (_, c, onTop) = board.Crossings[f][i];
                        if (!onTop && Array.IndexOf(board.Lanes[c], lane[k]) >= 0) trapping.Add(f);
                    }
            }
            var candidates = new List<(int leader, int follower)>();
            for (int f = 0; f < board.RopeCount; f++)
            {
                if (board.Reversed[f] || board.Lanes[f].Length < 1 || board.IsPost(board.Lanes[f][0])) continue;
                // The cord between the two tails stays short: tails within 3 cells of each other.
                for (int l = 0; l < board.RopeCount; l++)
                    if (l != f && board.Paths[l][0].Manhattan(board.Paths[f][0]) <= 3) candidates.Add((l, f));
            }
            // Next best: followers whose dragged tip lands in other ropes' exit lanes, blocking them until it leaves.
            var blocking = new Dictionary<int, int>();
            for (int f = 0; f < board.RopeCount; f++)
            {
                int n = 0;
                for (int k = 0; k < Math.Min(Board.DragCells, board.Lanes[f].Length); k++)
                    for (int o = 0; o < board.RopeCount; o++)
                        if (o != f && Array.IndexOf(board.Lanes[o], board.Lanes[f][k]) >= 0) n++;
                blocking[f] = n;
            }
            candidates = candidates.OrderByDescending(c => trapping.Contains(c.follower) ? 1 : 0)
                                   .ThenByDescending(c => Math.Min(2, blocking[c.follower]))
                                   .ThenBy(_ => rng.Next()).ToList();
            // A link already set (the order-puzzle set piece, LinkPuzzle) stays and counts towards the number.
            var links = new List<int>(data.links ?? Array.Empty<int>());
            var used = new HashSet<int>(links);
            for (int round = links.Count / 2; round < count; round++)
            {
                (int leader, int follower) pick = (-1, -1);
                double pickDead = intro ? 100 : -1;
                int tried = 0;
                foreach (var c in candidates)
                {
                    if (tried >= 24) break;
                    if (used.Contains(c.leader) || used.Contains(c.follower)) continue;
                    var trial = new List<int>(links) { c.leader, c.follower };
                    data.links = trial.ToArray();
                    if (!Solver.Solve(data).Solvable) continue;
                    tried++;
                    // Score: dead ends (order puzzles) first, then how many lanes the drag blocks.
                    double dead = DeadEndRate(data, rng.Next(), 30) * 10 + Math.Min(2, blocking[c.follower]);
                    bool better = intro ? dead > 0 && dead < pickDead : dead > pickDead;
                    if (better) { pick = c; pickDead = dead; }
                }
                if (pick.leader < 0 && intro)   // no gentle order puzzle on this board: a plain link still teaches the drag
                    foreach (var c in candidates)
                    {
                        data.links = new[] { c.leader, c.follower };
                        if (Solver.Solve(data).Solvable) { pick = c; break; }
                    }
                if (pick.leader < 0) break;
                links.Add(pick.leader);
                links.Add(pick.follower);
                used.Add(pick.leader);
                used.Add(pick.follower);
            }
            data.links = links.ToArray();
        }

        /// <summary>Share of random careful plays (only ever pulling free ropes) that end with no rope able to move.</summary>
        private static double DeadEndRate(LevelData data, int seed, int runs)
        {
            var rng = new Random(seed);
            int dead = 0;
            for (int run = 0; run < runs; run++)
            {
                var s = new GameSession(data);
                for (int guard = 0; guard < 200 && !s.Won; guard++)
                {
                    var free = s.FreeRopes();
                    if (free.Count == 0) { dead++; break; }
                    s.Pull(free[rng.Next(free.Count)]);
                }
            }
            return (double)dead / runs;
        }

        /// <summary>
        /// Pulleys: in an empty cell of a rope's forward lane, so that rope (and any other whose forward lane passes it)
        /// now leaves tail first. Placements where the rope could have left forward but must now plan for its back lane are
        /// preferred; any that make the level unsolvable are dropped.
        /// </summary>
        private static void AddPulleys(LevelData data, int count, Random rng)
        {
            if (count <= 0) return;
            var board = new Board(data);
            var taken = new HashSet<Pt>();
            for (int r = 0; r < board.RopeCount; r++) taken.UnionWith(board.Paths[r]);
            for (int i = 0; i < data.PegCount; i++) taken.Add(data.Peg(i));
            for (int i = 0; i < data.HatchCount; i++) taken.Add(data.Hatch(i));
            var options = new List<(Pt cell, bool matters)>();
            for (int r = 0; r < board.RopeCount; r++)
            {
                if (board.Paths[r].Length < 2) continue;
                // Its back lane, past the bollard, must have room to leave by.
                var back = Dirs.Between(board.Paths[r][1], board.Paths[r][0]).Step();
                var first = board.Paths[r][0] + back;
                if (!board.In(first)) continue;
                bool backBusy = taken.Contains(first);
                foreach (var c in board.Lanes[r])
                    if (!taken.Contains(c)) options.Add((c, backBusy));
            }
            var pulleys = new List<int>();
            foreach (var o in options.OrderByDescending(o => o.matters ? 1 : 0).ThenBy(_ => rng.Next()))
            {
                if (pulleys.Count / 2 >= count) break;
                if (pulleys.Count > 0 && Enumerable.Range(0, pulleys.Count / 2).Any(i => new Pt(pulleys[i * 2], pulleys[i * 2 + 1]).Manhattan(o.cell) < 3)) continue;
                var trial = new List<int>(pulleys) { o.cell.X, o.cell.Y };
                data.pulleys = trial.ToArray();
                if (data.Validate() != null || !Solver.Solve(data).Solvable) continue;
                pulleys = trial;
            }
            data.pulleys = pulleys.ToArray();
        }

        /// <summary>Tarps: a 3 x 3 cover (2 x 3 near an edge) over at least one crossing, with no bollard, peg or hatch under it.</summary>
        private static void AddTarps(LevelData data, int count, Random rng)
        {
            if (count <= 0) return;
            var board = new Board(data);
            var blocked = new HashSet<Pt>();
            for (int r = 0; r < board.RopeCount; r++) blocked.Add(board.Paths[r][0]);
            for (int i = 0; i < data.PegCount; i++) blocked.Add(data.Peg(i));
            for (int i = 0; i < data.HatchCount; i++) blocked.Add(data.Hatch(i));
            for (int i = 0; i < data.PulleyCount; i++) blocked.Add(data.Pulley(i));
            var tarps = new List<int>();
            var placed = new List<RectInt>();
            foreach (var x in data.crossings.OrderBy(_ => rng.Next()))
            {
                if (placed.Count >= count) break;
                foreach (var (w, h) in new[] { (3, 3), (2, 3), (3, 2) })
                {
                    var t = new RectInt(Math.Max(0, Math.Min(data.width - w, x.x - w / 2)), Math.Max(0, Math.Min(data.height - h, x.y - h / 2)), w, h);
                    bool ok = !placed.Exists(p => p.x < t.x + t.w + 1 && t.x < p.x + p.w + 1 && p.y < t.y + t.h + 1 && t.y < p.y + p.h + 1);
                    for (int cx = t.x; ok && cx < t.x + t.w; cx++)
                        for (int cy = t.y; ok && cy < t.y + t.h; cy++)
                            if (blocked.Contains(new Pt(cx, cy))) ok = false;
                    if (!ok) continue;
                    placed.Add(t);
                    tarps.AddRange(new[] { t.x, t.y, t.w, t.h });
                    break;
                }
            }
            data.tarps = tarps.ToArray();
        }

        private static void AddTies(LevelData data, int count, Random rng)
        {
            var used = new HashSet<int>();
            foreach (var x in data.crossings.OrderBy(_ => rng.Next()))
            {
                if (count <= 0) break;
                if (used.Contains(x.top) || used.Contains(x.under)) continue;
                x.tied = true;
                used.Add(x.top);
                used.Add(x.under);
                count--;
            }
        }

        private static void AddHatches(LevelData data, int count, Random rng)
        {
            if (count <= 0) return;
            var board = new Board(data);
            var taken = new HashSet<Pt>();
            for (int r = 0; r < board.RopeCount; r++)
            {
                taken.UnionWith(board.Paths[r]);
                taken.Add(board.Paths[r][0]);
            }
            for (int i = 0; i < data.PegCount; i++) taken.Add(data.Peg(i));
            // Every lane cell, with the colours of the ropes whose lanes pass it.
            var colours = new Dictionary<Pt, HashSet<int>>();
            for (int r = 0; r < board.RopeCount; r++)
                foreach (var c in board.Lanes[r])
                {
                    if (taken.Contains(c)) continue;
                    if (!colours.TryGetValue(c, out var set)) colours[c] = set = new HashSet<int>();
                    set.Add(data.ropes[r].color);
                }
            var hatches = new List<int>();
            var placed = new List<Pt>();
            foreach (var kv in colours.OrderBy(_ => rng.Next()))
            {
                if (count <= 0) break;
                if (kv.Value.Count != 1) continue;                               // a lane of another colour runs through it
                if (placed.Any(p => p.Manhattan(kv.Key) < 3)) continue;           // spread them out
                hatches.AddRange(new[] { kv.Key.X, kv.Key.Y, kv.Value.First() });
                placed.Add(kv.Key);
                count--;
            }
            data.hatches = hatches.ToArray();
        }

        private static void AddWet(LevelData data, int count, Random rng)
        {
            if (count <= 0) return;
            var picks = Enumerable.Range(0, data.ropes.Count).OrderBy(_ => rng.Next()).Take(count).ToList();
            foreach (int r in picks) data.ropes[r].wet = 99;   // placeholder while the moves are counted
            // A careful player: frees wet ropes first, loosening knots as needed. Each wet rope's counter is the moves
            // that player needs to get it off the deck, plus some slack.
            var session = new GameSession(data);
            var removedAt = new Dictionary<int, int>();
            session.RopeRemoved += r => removedAt[r] = session.Moves;
            for (int guard = 0; guard < 200 && !session.Won; guard++)
            {
                var free = session.FreeRopes();
                if (free.Count == 0) break;
                int pick = free.OrderByDescending(r => picks.Contains(r) ? 1 : 0).First();
                session.Pull(pick);
            }
            foreach (int r in picks)
                data.ropes[r].wet = Math.Max(5, (removedAt.TryGetValue(r, out int m) ? m : data.ropes.Count * 2) + 5);
        }
    }
}
