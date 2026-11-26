using System.Collections.Generic;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Builds the board's flat 2D shapes into one mesh, in drawing order (later shapes cover earlier ones).
    /// Every shape carries uv.y from 0 to 1 across it with its edges at 0 or 1, which the Rope2D shader uses to
    /// anti-alias the edges; uv.x runs along strips (in cells) for the twist pattern; uv2.x picks the pattern (-1: none).
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<Vector2> _uv2 = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        public void Clear() { _v.Clear(); _c.Clear(); _uv.Clear(); _uv2.Clear(); _t.Clear(); }

        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            // Big backgrounds can pass the 16-bit index limit (65,535 vertices).
            mesh.indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(_v);
            mesh.SetColors(_c);
            mesh.SetUVs(0, _uv);
            mesh.SetUVs(1, _uv2);
            mesh.SetTriangles(_t, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>The project renders in linear colour space: palette colours (sRGB) are converted once here.</summary>
        private static int _linear = -1;   // read once, on first use (never in a static initialiser: a failure there sticks)
        private static bool Linear
        {
            get
            {
                if (_linear < 0) _linear = QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0;
                return _linear == 1;
            }
        }

        private int Add(Vector2 p, Color c, Vector2 uv, float pattern)
        {
            _v.Add(p);
            _c.Add(Linear ? new Color(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b), c.a) : c);
            _uv.Add(uv);
            _uv2.Add(new Vector2(pattern, 0));
            return _v.Count - 1;
        }

        /// <summary>
        /// A strip of the given width along a polyline, with round-ish ends (half-discs). <paramref name="arcStart"/> is
        /// the arc length at the first point, so a pattern stays fixed to the rope as it slides.
        /// </summary>
        public void Strip(IReadOnlyList<Vector2> pts, float width, Color color, float pattern = -1, float arcStart = 0,
                          Vector2 offset = default, bool roundEnds = true)
        {
            int n = pts.Count;
            if (n < 2) return;
            float half = width * 0.5f, arc = arcStart;
            int prevL = -1, prevR = -1;
            for (int i = 0; i < n; i++)
            {
                Vector2 dirIn = i > 0 ? (pts[i] - pts[i - 1]).normalized : (pts[1] - pts[0]).normalized;
                Vector2 dirOut = i < n - 1 ? (pts[i + 1] - pts[i]).normalized : dirIn;
                Vector2 tangent = (dirIn + dirOut).normalized;
                if (tangent.sqrMagnitude < 1e-6f) tangent = dirOut;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float miter = Mathf.Clamp(1f / Mathf.Max(0.35f, Vector2.Dot(normal, new Vector2(-dirOut.y, dirOut.x))), 1f, 2f);
                if (i > 0) arc += Vector2.Distance(pts[i], pts[i - 1]);
                var p = pts[i] + offset;
                int l = Add(p + normal * half * miter, color, new Vector2(arc, 1), pattern);
                int r = Add(p - normal * half * miter, color, new Vector2(arc, 0), pattern);
                if (prevL >= 0)
                {
                    _t.Add(prevL); _t.Add(l); _t.Add(prevR);
                    _t.Add(prevR); _t.Add(l); _t.Add(r);
                }
                prevL = l; prevR = r;
            }
            if (!roundEnds) return;
            Cap(pts[0] + offset, -(pts[1] - pts[0]).normalized, half, color, pattern, arcStart);
            Cap(pts[n - 1] + offset, (pts[n - 1] - pts[n - 2]).normalized, half, color, pattern, arc);
        }

        /// <summary>A half-disc closing a strip end, facing <paramref name="dir"/>.</summary>
        private void Cap(Vector2 centre, Vector2 dir, float radius, Color color, float pattern, float arc)
        {
            const int Segments = 8;
            Vector2 normal = new Vector2(-dir.y, dir.x);
            int c = Add(centre, color, new Vector2(arc, 0.5f), pattern);
            int prev = -1;
            for (int i = 0; i <= Segments; i++)
            {
                float a = Mathf.PI * i / Segments;
                var p = centre + (normal * Mathf.Cos(a) + dir * Mathf.Sin(a)) * radius;
                int v = Add(p, color, new Vector2(arc, 0), pattern);   // the whole rim is an edge
                if (prev >= 0) { _t.Add(c); _t.Add(prev); _t.Add(v); }
                prev = v;
            }
        }

        /// <summary>A filled disc (anti-aliased rim).</summary>
        public void Disc(Vector2 centre, float radius, Color color, int segments = 32)
        {
            int c = Add(centre, color, new Vector2(0, 0.5f), -1);
            int first = -1, prev = -1;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2 * i / segments;
                int v = Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, new Vector2(0, 0), -1);
                if (prev >= 0) { _t.Add(c); _t.Add(v); _t.Add(prev); }
                else first = v;
                prev = v;
            }
            _t.Add(c); _t.Add(first); _t.Add(prev);
        }

        /// <summary>A ring between two radii (anti-aliased on both edges).</summary>
        public void Ring(Vector2 centre, float inner, float outer, Color color, int segments = 32)
        {
            int start = _v.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * 2 * i / segments;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Add(centre + d * outer, color, new Vector2(0, 1), -1);
                Add(centre + d * inner, color, new Vector2(0, 0), -1);
                if (i == 0) continue;
                int o0 = start + (i - 1) * 2, i0 = o0 + 1, o1 = o0 + 2, i1 = o0 + 3;
                _t.Add(o0); _t.Add(i0); _t.Add(o1);
                _t.Add(o1); _t.Add(i0); _t.Add(i1);
            }
        }

        /// <summary>A filled convex polygon (anti-aliased edges).</summary>
        public void Polygon(IReadOnlyList<Vector2> corners, Color color)
        {
            var centre = Vector2.zero;
            foreach (var p in corners) centre += p;
            centre /= corners.Count;
            int c = Add(centre, color, new Vector2(0, 0.5f), -1);
            int first = Add(corners[0], color, Vector2.zero, -1), prev = first;
            for (int i = 1; i < corners.Count; i++)
            {
                int v = Add(corners[i], color, Vector2.zero, -1);
                _t.Add(c); _t.Add(prev); _t.Add(v);
                prev = v;
            }
            _t.Add(c); _t.Add(prev); _t.Add(first);
        }

        /// <summary>A plain rectangle (no edge fading: for backgrounds that run off screen).</summary>
        public void Rect(Rect r, Color bottom, Color top)
        {
            int a = Add(new Vector2(r.xMin, r.yMin), bottom, new Vector2(0, 0.5f), -1);
            int b = Add(new Vector2(r.xMax, r.yMin), bottom, new Vector2(0, 0.5f), -1);
            int c = Add(new Vector2(r.xMax, r.yMax), top, new Vector2(0, 0.5f), -1);
            int d = Add(new Vector2(r.xMin, r.yMax), top, new Vector2(0, 0.5f), -1);
            _t.Add(a); _t.Add(c); _t.Add(b);
            _t.Add(a); _t.Add(d); _t.Add(c);
        }
    }
}
