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

        /// <summary>Adds the elements in place. Deterministic for a seed.</summary>
        public static void Add(LevelData data, int level, int seed)
        {
            var rng = new Random(seed * 31 + 5);
            AddTies(data, Ties(level), rng);
            AddHatches(data, Hatches(level), rng);
            AddWet(data, WetRopes(level), rng);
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
                data.ropes[r].wet = Math.Max(4, (removedAt.TryGetValue(r, out int m) ? m : data.ropes.Count * 2) + 3);
        }
    }
}
