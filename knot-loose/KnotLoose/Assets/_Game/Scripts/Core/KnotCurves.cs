using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>A point on a lesson drawing (the core has no Unity types).</summary>
    public readonly struct V2
    {
        public readonly float X, Y;
        public V2(float x, float y) { X = x; Y = y; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.X + b.X, a.Y + b.Y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.X - b.X, a.Y - b.Y);
        public static V2 operator *(V2 a, float k) => new V2(a.X * k, a.Y * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public override string ToString() => $"({X:0.##},{Y:0.##})";
    }

    /// <summary>
    /// A knot's lesson drawing (team decision, 26 Nov: lessons use smooth curves that look like real tying guides, while
    /// the knot level uses the grid version). Each strand is a Catmull-Rom curve through control points; the object is a
    /// bar between two points. The crossings are found where the curves meet, in laying order, and must match the grid
    /// version crossing for crossing (<see cref="Check"/>): same strands, same order along every strand, so the lesson and
    /// the level are always the same knot. Over / under comes from the knot's one list.
    /// </summary>
    public class KnotCurves
    {
        public const int SamplesPerSpan = 14;

        public readonly List<List<V2>> Controls = new List<List<V2>>();
        /// <summary>The curves, densely sampled, and the distance along each at every sample.</summary>
        public readonly List<List<V2>> Points = new List<List<V2>>();
        public readonly List<List<float>> Dist = new List<List<float>>();
        public V2 ObjectA, ObjectB;
        public bool HasObject;
        /// <summary>Working strand: the control point where Tie-it picks it up, and the one ending each step but the last.</summary>
        public int TieFrom;
        public readonly List<int> StepEnds = new List<int>();

        /// <summary>A crossing on the drawing, in laying order: the earlier stretch (strand -1: the object) and the later one.</summary>
        public readonly List<(int first, float firstAt, int later, float laterAt, V2 at)> Crossings = new List<(int, float, int, float, V2)>();

        /// <summary>
        /// Strands written as control points "x,y x,y ...", the working strand (the last) with "^" after the point where Tie-it
        /// starts and "|" after each step's end. <paramref name="objectLine"/>: "x,y x,y" for a rail or cleat bar.
        /// </summary>
        public static KnotCurves Parse(string objectLine, params string[] strands)
        {
            var c = new KnotCurves();
            if (!string.IsNullOrEmpty(objectLine))
            {
                var o = objectLine.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(ParsePoint).ToList();
                c.ObjectA = o[0];
                c.ObjectB = o[o.Count - 1];
                c.HasObject = true;
            }
            for (int s = 0; s < strands.Length; s++)
            {
                var pts = new List<V2>();
                foreach (var token in strands[s].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (token == "^") { c.TieFrom = pts.Count - 1; continue; }
                    if (token == "|") { c.StepEnds.Add(pts.Count - 1); continue; }
                    pts.Add(ParsePoint(token));
                }
                c.Controls.Add(pts);
            }
            c.Sample();
            c.FindCrossings();
            return c;
        }

        private static V2 ParsePoint(string t)
        {
            var xy = t.Split(',');
            return new V2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
        }

        /// <summary>Distance along a strand's curve at one of its control points.</summary>
        public float DistAtControl(int strand, int control) => Dist[strand][Math.Min(control * SamplesPerSpan, Dist[strand].Count - 1)];

        public float Length(int strand) => Dist[strand][Dist[strand].Count - 1];

        private void Sample()
        {
            foreach (var ctrl in Controls)
            {
                var pts = new List<V2>();
                var dist = new List<float>();
                int n = ctrl.Count;
                for (int i = 0; i < n - 1; i++)
                {
                    V2 p0 = ctrl[Math.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Math.Min(n - 1, i + 2)];
                    for (int k = 0; k < SamplesPerSpan; k++)
                    {
                        float t = k / (float)SamplesPerSpan, t2 = t * t, t3 = t2 * t;
                        var p = (p1 * 2f + (p2 - p0) * t + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * t2 + (p1 * 3f - p0 - p2 * 3f + p3) * t3) * 0.5f;
                        pts.Add(p);
                    }
                }
                pts.Add(ctrl[n - 1]);
                dist.Add(0);
                for (int i = 1; i < pts.Count; i++) dist.Add(dist[i - 1] + (pts[i] - pts[i - 1]).Length);
                Points.Add(pts);
                Dist.Add(dist);
            }
        }

        /// <summary>Lays the object, then each strand in order; every place a new stretch crosses an earlier one is a crossing.</summary>
        private void FindCrossings()
        {
            for (int s = 0; s < Points.Count; s++)
            {
                var a = Points[s];
                for (int i = 0; i < a.Count - 1; i++)
                {
                    var found = new List<(int first, float firstAt, float laterAt, V2 at)>();
                    if (HasObject && Intersect(a[i], a[i + 1], ObjectA, ObjectB, out float u, out float v, out var at))
                        found.Add((-1, v * (ObjectB - ObjectA).Length, Dist[s][i] + u * (a[i + 1] - a[i]).Length, at));
                    for (int f = 0; f <= s; f++)
                    {
                        var b = Points[f];
                        int end = f == s ? i - 1 : b.Count - 1;   // the strand itself: only stretches already laid, not the neighbour
                        for (int j = 0; j < end; j++)
                            if (Intersect(a[i], a[i + 1], b[j], b[j + 1], out u, out v, out at))
                                found.Add((f, Dist[f][j] + v * (b[j + 1] - b[j]).Length, Dist[s][i] + u * (a[i + 1] - a[i]).Length, at));
                    }
                    foreach (var x in found.OrderBy(x => x.laterAt))
                    {
                        // Where a crossing falls exactly on a sample point it is found twice: keep one.
                        if (Crossings.Count > 0)
                        {
                            var last = Crossings[Crossings.Count - 1];
                            if (last.later == s && last.first == x.first && (last.at - x.at).Length < 0.05f) continue;
                        }
                        Crossings.Add((x.first, x.firstAt, s, x.laterAt, x.at));
                    }
                }
            }
        }

        private static bool Intersect(V2 p, V2 p2, V2 q, V2 q2, out float u, out float v, out V2 at)
        {
            var r = p2 - p;
            var s = q2 - q;
            float den = r.X * s.Y - r.Y * s.X;
            u = v = 0;
            at = default;
            if (Math.Abs(den) < 1e-9f) return false;
            var d = q - p;
            u = (d.X * s.Y - d.Y * s.X) / den;
            v = (d.X * r.Y - d.Y * r.X) / den;
            if (u < 0 || u >= 1 || v < 0 || v >= 1) return false;
            at = p + r * u;
            return true;
        }

        /// <summary>
        /// Null when the drawing is the same knot as the grid version: the same number of crossings, each between the same
        /// strands, met in the same order along every strand. Otherwise what differs.
        /// </summary>
        public string Check(KnotDef def)
        {
            if (Controls.Count != def.Strands.Count) return $"{Controls.Count} curves for {def.Strands.Count} strands";
            if (StepEnds.Count != def.Steps.Count - 1) return $"{StepEnds.Count + 1} steps drawn for {def.Steps.Count}";
            if (Crossings.Count != def.Crossings.Count)
                return $"the drawing has {Crossings.Count} crossings, the grid {def.Crossings.Count}: {string.Join(" ", Crossings.Select(x => $"{x.first}x{x.later}@{x.at}"))}";
            for (int k = 0; k < Crossings.Count; k++)
                if (Crossings[k].first != def.Crossings[k].FirstStrand || Crossings[k].later != def.Crossings[k].LaterStrand)
                    return $"crossing {k + 1} is strand {Crossings[k].first} x {Crossings[k].later} on the drawing (at {Crossings[k].at}), {def.Crossings[k].FirstStrand} x {def.Crossings[k].LaterStrand} on the grid";
            for (int s = -1; s < def.Strands.Count; s++)
            {
                var drawn = Order(s, k => (Crossings[k].first, Crossings[k].firstAt, Crossings[k].later, Crossings[k].laterAt));
                var grid = Order(s, k => (def.Crossings[k].FirstStrand, (float)def.Crossings[k].FirstIndex, def.Crossings[k].LaterStrand, (float)def.Crossings[k].LaterIndex));
                if (!drawn.SequenceEqual(grid))
                    return $"along strand {s} the crossings come in order {string.Join(",", drawn.Select(k => k + 1))} on the drawing, {string.Join(",", grid.Select(k => k + 1))} on the grid";
            }
            return null;
        }

        /// <summary>The crossings met along a strand, in order (a crossing of the strand with itself appears twice).</summary>
        private List<int> Order(int strand, Func<int, (int first, float firstAt, int later, float laterAt)> get)
        {
            var list = new List<(float at, int k)>();
            for (int k = 0; k < Crossings.Count; k++)
            {
                var x = get(k);
                if (x.first == strand) list.Add((x.firstAt, k));
                if (x.later == strand) list.Add((x.laterAt, k));
            }
            return list.OrderBy(t => t.at).Select(t => t.k).ToList();
        }
    }
}
