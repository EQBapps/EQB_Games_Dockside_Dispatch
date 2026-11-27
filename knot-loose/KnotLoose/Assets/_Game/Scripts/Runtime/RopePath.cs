using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// A rope's drawn shape: its cell centres rounded into a smooth curve (corner cutting, ends and crossings kept in
    /// place), then continued straight along its exit lane and off the board, so a pull can slide the rope along one
    /// curve. Points are spaced about <see cref="Spacing"/> apart; <see cref="Length"/> is the rope's own length.
    /// </summary>
    public class RopePath
    {
        public const float Spacing = 0.08f;

        /// <summary>The rope's own curve from tail to tip, then its exit lane, then far enough beyond to leave the screen.</summary>
        public readonly List<Vector2> Points = new List<Vector2>();
        /// <summary>Arc length at each point.</summary>
        public readonly List<float> Arc = new List<float>();
        /// <summary>Arc length of the rope itself (tail to tip).</summary>
        public float Length { get; }
        public Vector2 TipDir { get; }

        public static Vector2 Centre(Pt c) => new Vector2(c.X + 0.5f, c.Y + 0.5f);

        public RopePath(Pt[] cells, Dir tipDir, float runOff)
        {
            var d = tipDir.Step();
            TipDir = new Vector2(d.X, d.Y);

            // Corner cutting (Chaikin), three rounds; the two ends stay put.
            var pts = new List<Vector2>(cells.Length);
            foreach (var c in cells) pts.Add(Centre(c));
            for (int round = 0; round < 3; round++) pts = Chaikin(pts);

            // Even spacing along the curve.
            Resample(pts, Points, Arc);
            Length = Arc[Arc.Count - 1];

            // Straight on along the exit lane and off the board.
            var tip = Points[Points.Count - 1];
            int extra = Mathf.CeilToInt(runOff / Spacing);
            for (int i = 1; i <= extra; i++)
            {
                Points.Add(tip + TipDir * (i * Spacing));
                Arc.Add(Length + i * Spacing);
            }
        }

        /// <summary>A rope along a drawn curve (a knot lesson's smooth drawing), as given: no rounding, no exit lane.</summary>
        public RopePath(List<Vector2> points)
        {
            Resample(points, Points, Arc);
            Length = Arc[Arc.Count - 1];
            int n = Points.Count;
            TipDir = n > 1 ? (Points[n - 1] - Points[n - 2]).normalized : Vector2.right;
        }

        private static List<Vector2> Chaikin(List<Vector2> p)
        {
            if (p.Count < 3) return p;
            var o = new List<Vector2>(p.Count * 2) { p[0] };
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector2 a = p[i], b = p[i + 1];
                if (i > 0) o.Add(Vector2.Lerp(a, b, 0.25f));
                if (i < p.Count - 2) o.Add(Vector2.Lerp(a, b, 0.75f));
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        private static void Resample(List<Vector2> src, List<Vector2> pts, List<float> arc)
        {
            pts.Add(src[0]);
            arc.Add(0);
            float carried = 0, total = 0;
            for (int i = 1; i < src.Count; i++)
            {
                Vector2 a = src[i - 1], b = src[i];
                float seg = Vector2.Distance(a, b);
                float t = Spacing - carried;
                while (t <= seg)
                {
                    pts.Add(Vector2.Lerp(a, b, t / seg));
                    arc.Add(total + t);
                    t += Spacing;
                }
                carried = seg - (t - Spacing);
                total += seg;
            }
            if (Vector2.Distance(pts[pts.Count - 1], src[src.Count - 1]) > 0.01f)
            {
                pts.Add(src[src.Count - 1]);
                arc.Add(total);
            }
        }

        /// <summary>The point at an arc length (clamped to the ends of the curve).</summary>
        public Vector2 At(float s)
        {
            if (s <= 0) return Points[0] + (Points[1] - Points[0]).normalized * s;
            int i = Index(s);
            if (i >= Points.Count - 1) return Points[Points.Count - 1];
            float t = Mathf.InverseLerp(Arc[i], Arc[i + 1], s);
            return Vector2.Lerp(Points[i], Points[i + 1], t);
        }

        /// <summary>The arc length of the point nearest <paramref name="p"/>, searching from <paramref name="from"/> onwards.</summary>
        public float ArcNear(Vector2 p, float from)
        {
            float best = from, bestD = float.MaxValue;
            for (int i = Index(Mathf.Max(0, from)); i < Points.Count; i++)
            {
                float d = (Points[i] - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = Arc[i]; }
            }
            return best;
        }

        /// <summary>The curve between two arc lengths, as points (both ends interpolated).</summary>
        public void Slice(float from, float to, List<Vector2> into)
        {
            into.Clear();
            into.Add(At(from));
            for (int i = Index(from) + 1; i < Points.Count && Arc[i] < to; i++) into.Add(Points[i]);
            into.Add(At(to));
        }

        /// <summary>Shortest distance from a point to the rope's own curve as it lies (slid <paramref name="offset"/> along).</summary>
        public float DistanceTo(Vector2 p, float offset = 0)
        {
            float best = float.MaxValue;
            for (int i = Index(Mathf.Max(0, offset)); i < Points.Count - 1 && Arc[i] <= Length + offset; i++)
            {
                Vector2 a = Points[i], b = Points[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        private int Index(float s)
        {
            int lo = 0, hi = Arc.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Arc[mid] <= s) lo = mid; else hi = mid - 1;
            }
            return lo;
        }
    }
}
