using System;
using System.Collections.Generic;

namespace KnotLoose.Core
{
    /// <summary>
    /// One rope, from its tail (the loop over a bollard) to its tip (the arrowhead). Cells are stored flat,
    /// x0, y0, x1, y1, ..., so Unity's JsonUtility can read and write them.
    /// </summary>
    [Serializable]
    public class RopeSpec
    {
        /// <summary>Index into the rope colours (each colour also has its own twist pattern).</summary>
        public int color;
        /// <summary>Wet rope (from level 45): moves left before it swells and costs a heart (0 = dry).</summary>
        public int wet;
        public int[] cells = Array.Empty<int>();

        public int Length => cells.Length / 2;
        public Pt Cell(int i) => new Pt(cells[i * 2], cells[i * 2 + 1]);
        public Pt Tail => Cell(0);
        public Pt Tip => Cell(Length - 1);

        public static RopeSpec From(IList<Pt> path, int color)
        {
            var flat = new int[path.Count * 2];
            for (int i = 0; i < path.Count; i++) { flat[i * 2] = path[i].X; flat[i * 2 + 1] = path[i].Y; }
            return new RopeSpec { color = color, cells = flat };
        }
    }

    /// <summary>Where two ropes cross: <see cref="top"/> lies over <see cref="under"/> (rope indices).</summary>
    [Serializable]
    public class CrossingSpec
    {
        public int x, y, top, under;
        /// <summary>Tied ropes (from level 15): the two ropes are knotted together here until a tap loosens the knot.</summary>
        public bool tied;
        public Pt Cell => new Pt(x, y);
    }

    /// <summary>A rectangle of cells (x, y the bottom-left cell). The core has no Unity types.</summary>
    public readonly struct RectInt
    {
        public readonly int x, y, w, h;
        public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public bool Contains(Pt p) => p.X >= x && p.Y >= y && p.X < x + w && p.Y < y + h;
    }

    /// <summary>A level as baked to Resources/Levels/level_NNN.json.</summary>
    [Serializable]
    public class LevelData
    {
        public int number;
        public int seed;
        public int width = 9, height = 11;
        /// <summary>Every 5th level: harder, more coins.</summary>
        public bool hard;
        /// <summary>Knot levels: the curriculum index of the knot taken apart here (-1: an ordinary level).</summary>
        public int knot = -1;
        public List<RopeSpec> ropes = new List<RopeSpec>();
        public List<CrossingSpec> crossings = new List<CrossingSpec>();
        /// <summary>Fixed posts, flat x, y pairs. They block exit lanes and ropes can't run through them.</summary>
        public int[] pegs = Array.Empty<int>();

        public int PegCount => pegs.Length / 2;
        public Pt Peg(int i) => new Pt(pegs[i * 2], pegs[i * 2 + 1]);

        /// <summary>Hatches (from level 35), flat x, y, colour triples: only ropes of the hatch's colour can slide through.</summary>
        public int[] hatches = Array.Empty<int>();

        /// <summary>
        /// Linked ropes (from level 26), flat leader, follower pairs: the follower's tail is tied to the leader's tail
        /// (it has no bollard of its own). When the leader is pulled off, it drags the follower 2 cells along its path.
        /// </summary>
        public int[] links = Array.Empty<int>();
        public int LinkCount => links == null ? 0 : links.Length / 2;

        /// <summary>Tarps (from level 61), flat x, y, width, height: they hide the crossings under them until a rope
        /// running under the tarp has gone.</summary>
        public int[] tarps = Array.Empty<int>();
        public int TarpCount => tarps == null ? 0 : tarps.Length / 4;
        public RectInt Tarp(int i) => new RectInt(tarps[i * 4], tarps[i * 4 + 1], tarps[i * 4 + 2], tarps[i * 4 + 3]);

        /// <summary>
        /// Pulleys (from level 76), flat x, y pairs. A rope whose exit lane meets a pulley leaves the other way: tail
        /// first, out past its bollard, so the lane behind its tail must be clear instead.
        /// </summary>
        public int[] pulleys = Array.Empty<int>();
        public int PulleyCount => pulleys == null ? 0 : pulleys.Length / 2;
        public Pt Pulley(int i) => new Pt(pulleys[i * 2], pulleys[i * 2 + 1]);

        public int HatchCount => hatches == null ? 0 : hatches.Length / 3;
        public Pt Hatch(int i) => new Pt(hatches[i * 3], hatches[i * 3 + 1]);
        public int HatchColor(int i) => hatches[i * 3 + 2];

        /// <summary>Null when the level follows every board rule, otherwise what is wrong with it.</summary>
        public string Validate()
        {
            if (width < 3 || height < 3 || width > 20 || height > 20) return $"board {width}x{height} out of range";
            if (ropes == null || ropes.Count == 0) return "no ropes";
            bool In(Pt p) => p.X >= 0 && p.Y >= 0 && p.X < width && p.Y < height;

            var owners = new Dictionary<Pt, List<(int rope, int index)>>();
            for (int r = 0; r < ropes.Count; r++)
            {
                var rope = ropes[r];
                if (rope.cells == null || rope.cells.Length % 2 != 0 || rope.Length < 2) return $"rope {r} is too short";
                var seen = new HashSet<Pt>();
                for (int i = 0; i < rope.Length; i++)
                {
                    var c = rope.Cell(i);
                    if (!In(c)) return $"rope {r} leaves the board at {c}";
                    if (!seen.Add(c)) return $"rope {r} crosses itself at {c}";
                    if (i > 0 && c.Manhattan(rope.Cell(i - 1)) != 1) return $"rope {r} jumps at {c}";
                    if (!owners.TryGetValue(c, out var list)) owners[c] = list = new List<(int, int)>();
                    list.Add((r, i));
                }
            }

            var crossingAt = new Dictionary<Pt, CrossingSpec>();
            foreach (var x in crossings ?? new List<CrossingSpec>())
            {
                if (crossingAt.ContainsKey(x.Cell)) return $"two crossings at {x.Cell}";
                crossingAt[x.Cell] = x;
            }

            foreach (var kv in owners)
            {
                var list = kv.Value;
                if (list.Count > 2) return $"more than two ropes at {kv.Key}";
                if (list.Count == 1)
                {
                    if (crossingAt.ContainsKey(kv.Key)) return $"crossing at {kv.Key} has only one rope";
                    continue;
                }
                if (!crossingAt.TryGetValue(kv.Key, out var cross)) return $"ropes {list[0].rope} and {list[1].rope} share {kv.Key} without a crossing";
                var a = list[0];
                var b = list[1];
                bool pair = (cross.top == a.rope && cross.under == b.rope) || (cross.top == b.rope && cross.under == a.rope);
                if (!pair) return $"crossing at {kv.Key} names the wrong ropes";
                var axisA = StraightAxis(ropes[a.rope], a.index);
                var axisB = StraightAxis(ropes[b.rope], b.index);
                if (axisA == null || axisB == null || axisA == axisB) return $"ropes don't cross straight and square at {kv.Key}";
            }
            foreach (var x in crossingAt.Keys)
                if (!owners.TryGetValue(x, out var l) || l.Count != 2) return $"crossing at {x} isn't where two ropes meet";

            for (int i = 0; i < PegCount; i++)
            {
                var p = Peg(i);
                if (!In(p)) return $"peg off the board at {p}";
                if (owners.ContainsKey(p)) return $"a rope runs through the peg at {p}";
            }
            for (int i = 0; i < HatchCount; i++)
            {
                var h = Hatch(i);
                if (!In(h)) return $"hatch off the board at {h}";
                if (owners.ContainsKey(h)) return $"a rope runs through the hatch at {h}";
            }
            for (int i = 0; i < PulleyCount; i++)
            {
                var q = Pulley(i);
                if (!In(q)) return $"pulley off the board at {q}";
                if (owners.ContainsKey(q)) return $"a rope runs through the pulley at {q}";
            }
            var followers = new HashSet<int>();
            for (int i = 0; i < LinkCount; i++)
            {
                int a = links[i * 2], b = links[i * 2 + 1];
                if (a < 0 || b < 0 || a >= ropes.Count || b >= ropes.Count || a == b) return $"link {i} names a missing rope";
                if (!followers.Add(b)) return $"rope {b} follows two ropes";
            }
            for (int i = 0; i < TarpCount; i++)
            {
                var t = Tarp(i);
                if (t.x < 0 || t.y < 0 || t.x + t.w > width || t.y + t.h > height || t.w < 1 || t.h < 1) return $"tarp {i} is off the board";
            }
            var tiedRopes = new HashSet<int>();
            foreach (var x in crossings ?? new List<CrossingSpec>())
                if (x.tied && (!tiedRopes.Add(x.top) || !tiedRopes.Add(x.under))) return $"a rope has two knots (at {x.Cell})";
            return null;
        }

        /// <summary>True for a cell the rope runs straight across (null for its ends and its bends); false = up and down.</summary>
        private static bool? StraightAxis(RopeSpec rope, int i)
        {
            if (i == 0 || i == rope.Length - 1) return null;
            var a = Dirs.Between(rope.Cell(i - 1), rope.Cell(i));
            var b = Dirs.Between(rope.Cell(i), rope.Cell(i + 1));
            if (a != b) return null;
            return a.Horizontal();
        }
    }
}
