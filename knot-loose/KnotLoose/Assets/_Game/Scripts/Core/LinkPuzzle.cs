using System;
using System.Collections.Generic;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>
    /// Linked-rope order puzzles (GDD: linked ropes are "the first real order puzzles"). Generated boards almost never
    /// have the shape for one, so link levels are built round a small set piece, laid first and then hidden among the
    /// generated ropes:
    /// <list type="bullet">
    /// <item><b>F</b>, the follower, whose exit lane runs straight on from its tip.</item>
    /// <item><b>C</b> lies on top of F, and C's own exit lane runs across the first cell of F's lane.</item>
    /// <item><b>D</b> lies on top of C, so C can't leave at once (left out on the level that brings links in).</item>
    /// <item><b>L</b>, the leader, tied to F's tail by a short cord, with a clear way out.</item>
    /// </list>
    /// Pull C before L and all is well. Pull L first and F is dragged into C's lane: C can't leave past it and F can't
    /// leave from under C, so the board jams. The player has to read the link before pulling.
    /// </summary>
    public static class LinkPuzzle
    {
        // The set piece with F's tip at (0, 0) pointing up; each path tail (bollard) first, tip last.
        private static readonly (int x, int y)[] F = { (0, -4), (0, -3), (0, -2), (0, -1), (0, 0) };
        private static readonly (int x, int y)[] C = { (1, -1), (0, -1), (-1, -1), (-2, -1), (-2, 0), (-2, 1), (-1, 1) };
        private static readonly (int x, int y)[] D = { (-1, 0), (-2, 0), (-3, 0), (-4, 0) };
        private static readonly (int x, int y)[] L = { (1, -3), (2, -3), (3, -3) };

        /// <summary>
        /// A board for a link level with the set piece in it, its link set (more links are added later by
        /// <see cref="LevelElements"/>), or null if this seed won't build one. <paramref name="hold"/>: put D on C.
        /// </summary>
        public static LevelData Generate(GenParams p, int seed, bool hold)
        {
            var rng = new Random(seed * 17 + 3);
            var parts = hold ? new[] { F, C, D, L } : new[] { F, C, L };
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var prefill = Place(parts, p.Width, p.Height, rng, hold);
                if (prefill == null) continue;
                var gp = new GenParams
                {
                    Width = p.Width, Height = p.Height, Ropes = Math.Max(1, p.Ropes - parts.Length), Pegs = p.Pegs,
                    MinLength = p.MinLength, MaxLength = p.MaxLength, Colors = p.Colors, Straightness = p.Straightness,
                    Crossings = Math.Max(0, p.Crossings - (hold ? 2 : 1)),
                };
                var data = LevelGenerator.Generate(gp, seed * 7 + attempt, prefill);
                if (data == null) continue;
                // Find the leader and follower again by their bollards (the generator shuffles the ropes).
                int leader = data.ropes.FindIndex(r => r.Tail == prefill.ropes[parts.Length - 1].Tail);
                int follower = data.ropes.FindIndex(r => r.Tail == prefill.ropes[0].Tail);
                data.links = new[] { leader, follower };
                return data;
            }
            return null;
        }

        /// <summary>The set piece turned one of 8 ways and put somewhere it fits, with F's lane at least 2 cells long.</summary>
        private static LevelData Place((int x, int y)[][] parts, int w, int h, Random rng, bool hold)
        {
            int sym = rng.Next(8);
            Pt Turn((int x, int y) c)
            {
                int x = c.x, y = c.y;
                if ((sym & 4) != 0) (x, y) = (y, x);
                if ((sym & 1) != 0) x = -x;
                if ((sym & 2) != 0) y = -y;
                return new Pt(x, y);
            }
            var turned = parts.Select(part => part.Select(Turn).ToList()).ToList();
            var cells = turned.SelectMany(t => t).ToList();
            int minX = cells.Min(c => c.X), maxX = cells.Max(c => c.X), minY = cells.Min(c => c.Y), maxY = cells.Max(c => c.Y);
            var fits = new List<Pt>();
            for (int ox = -minX; ox < w - maxX; ox++)
                for (int oy = -minY; oy < h - maxY; oy++)
                {
                    var tip = turned[0][4] + new Pt(ox, oy);
                    var step = turned[0][4] - turned[0][3];
                    var lane2 = tip + step + step;
                    if (lane2.X >= 0 && lane2.Y >= 0 && lane2.X < w && lane2.Y < h) fits.Add(new Pt(ox, oy));
                }
            if (fits.Count == 0) return null;
            var o = fits[rng.Next(fits.Count)];

            var level = new LevelData { width = w, height = h };
            for (int i = 0; i < turned.Count; i++) level.ropes.Add(RopeSpec.From(turned[i].Select(c => c + o).ToList(), i));
            // C on F at C's second cell; D on C at C's fifth.
            var cf = turned[1][1] + o;
            level.crossings.Add(new CrossingSpec { x = cf.X, y = cf.Y, top = 1, under = 0 });
            if (hold)
            {
                var dc = turned[1][4] + o;
                level.crossings.Add(new CrossingSpec { x = dc.X, y = dc.Y, top = 2, under = 1 });
            }
            return level;
        }
    }
}
