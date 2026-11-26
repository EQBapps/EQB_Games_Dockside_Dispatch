using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Draws a knot (Tie-it, and the lesson's step diagrams) in Direction A: the object it is tied round, each rope with an
    /// ink outline and twist pattern, and the rope on top redrawn at every crossing so over and under read by shape. The
    /// working rope is drawn only as far as <see cref="Laid"/>; the guide path, the step rings and the over / under lanes
    /// at the next crossing are drawn on request.
    /// </summary>
    public class KnotView : MonoBehaviour
    {
        public const float Body = 0.36f, InkWidth = 0.54f, Shadow = 0.08f;
        private const float PatchHalf = 0.44f;

        public KnotGeometry G { get; private set; }

        /// <summary>The working rope is laid up to this arc length.</summary>
        public float Laid;
        /// <summary>Lesson diagrams: everything laid before this arc (and the other ropes) is drawn faded; the rest is this step.</summary>
        public float FocusFrom = -1;
        public bool ShowGuide, ShowRings, ShowArrow, ShowEnd;
        /// <summary>Rings are drawn for this step onwards; this one pulses.</summary>
        public int NextStep;
        /// <summary>The over / under lanes at a crossing ahead (Tie-it).</summary>
        public bool LanesActive;
        public float LaneArc;
        /// <summary>+1: the over lane is on the left of the way the rope is going; -1: on the right.</summary>
        public int OverSide = 1;
        /// <summary>Kamo's hint: the right lane is drawn gold. 0 none, 1 over, -1 under.</summary>
        public int HintLane;
        /// <summary>Pulls the knot towards its middle (1 = as laid). Used for the pull-tight cinch.</summary>
        public float Tight = 1;

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private readonly MeshBuilder _mb = new MeshBuilder();
        private readonly List<Vector2> _tmp = new List<Vector2>();
        private readonly List<Vector2> _tmp2 = new List<Vector2>();

        public void Init(KnotGeometry geometry, int sortingOrder)
        {
            G = geometry;
            Laid = G.WorkingLength;
            _mesh = new Mesh { name = "Knot" };
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = Art.Material;
            _renderer.sortingOrder = sortingOrder;
            Rebuild();
        }

        private void LateUpdate()
        {
            // Pulsing rings, the glowing end and the lanes animate; a static diagram is built once.
            if (ShowRings || ShowEnd || LanesActive) Rebuild();
            var c = G.Bounds.center;
            transform.localScale = new Vector3(Tight, Tight, 1);
            transform.localPosition = new Vector3(c.x * (1 - Tight), c.y * (1 - Tight), 0) + _offset;
        }

        private Vector3 _offset;

        /// <summary>Where the diagram sits in its parent (the knot's own coordinates are kept).</summary>
        public void Place(Vector2 offset)
        {
            _offset = offset;
            transform.localPosition = offset;
        }

        public void Rebuild()
        {
            if (G == null) return;
            _mb.Clear();
            var def = G.Def;
            int w = G.Working;
            float laid = Mathf.Clamp(Laid, 0, G.WorkingLength);

            if (def.Object != KnotObject.None) DrawObject();
            if (LanesActive) DrawLane(false);   // the under lane goes beneath the rope it crosses

            // Shadows, then each rope in the order it was laid.
            for (int s = 0; s < G.Paths.Length; s++)
            {
                float to = s == w ? laid : G.Paths[s].Length;
                if (to <= 0.01f) continue;
                G.Paths[s].Slice(0, to, _tmp);
                _mb.Strip(_tmp, InkWidth, Art.WithAlpha(Art.Ink, 0.2f), -1, 0, new Vector2(Shadow, -Shadow));
            }
            for (int s = 0; s < G.Paths.Length; s++)
            {
                float to = s == w ? laid : G.Paths[s].Length;
                if (to <= 0.01f) continue;
                DrawRope(s, 0, to, true);
            }

            // At each crossing, the stretch on top is drawn again over the one beneath.
            foreach (var x in def.Crossings)
            {
                bool overIsLater = x.LaterOver;
                int overS = overIsLater ? x.LaterStrand : x.FirstStrand;
                int overI = overIsLater ? x.LaterIndex : x.FirstIndex;
                // Only once both stretches are down (the working rope may not have reached it yet).
                if (x.LaterStrand == w && G.ArcOf(w, x.LaterIndex) > laid - 0.05f) continue;
                if (overS < 0) { ObjectPatch(RopePath.Centre(x.Cell)); continue; }
                float arc = G.ArcOf(overS, overI);
                float to = overS == w ? Mathf.Min(arc + PatchHalf, laid) : arc + PatchHalf;
                DrawRope(overS, arc - PatchHalf, to, false);
            }

            if (ShowGuide) DrawGuide(laid);
            if (ShowRings) DrawRings();
            if (LanesActive) DrawLane(true);

            var end = G.WorkingPath.At(laid);
            var dir = G.Tangent(w, Mathf.Max(0.05f, laid - 0.1f));
            var color = Art.Rope(def.Working.Color);
            if (ShowArrow) Arrow(end, dir, color);
            else if (ShowEnd)
            {
                float pulse = MotionPrefs.Reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
                _mb.Ring(end, 0.36f + 0.05f * pulse, 0.46f + 0.05f * pulse, Art.WithAlpha(Color.white, 0.55f + 0.35f * pulse));
                _mb.Disc(end, 0.3f, Art.Ink);
                _mb.Disc(end, 0.22f, color);
                _mb.Disc(end + new Vector2(-0.06f, 0.07f), 0.08f, Art.WithAlpha(Color.white, 0.8f));
            }
            _mb.ApplyTo(_mesh);
        }

        private Color RopeColor(int s, bool faded)
        {
            var c = Art.Rope(G.Def.Strands[s].Color);
            return faded ? Color.Lerp(c, Art.Plank, 0.5f) : c;
        }

        /// <summary>Ink outline and coloured body between two arc lengths (faded where a lesson diagram says so).</summary>
        private void DrawRope(int s, float from, float to, bool roundEnds)
        {
            if (to - from < 0.01f) return;
            var path = G.Paths[s];
            bool focusing = FocusFrom >= 0;
            if (!focusing || s != G.Working || to <= FocusFrom || from >= FocusFrom)
            {
                bool faded = focusing && (s != G.Working || to <= FocusFrom);
                path.Slice(from, to, _tmp);
                var ink = faded ? Color.Lerp(Art.Ink, Art.Plank, 0.45f) : Art.Ink;
                _mb.Strip(_tmp, InkWidth, ink, -1, 0, default, roundEnds);
                _mb.Strip(_tmp, Body, RopeColor(s, faded), G.Def.Strands[s].Color % Art.Ropes.Length, from, default, roundEnds);
                return;
            }
            DrawRope(s, from, FocusFrom, roundEnds);
            DrawRope(s, FocusFrom, to, roundEnds);
        }

        private void DrawObject()
        {
            var def = G.Def;
            if (def.Object == KnotObject.Rail)
            {
                var (a, b) = G.ObjectEnds(1.4f);
                Bar(a, b, 0.62f, Art.Rail, Art.Hex("A9653D"), true);
            }
            else if (def.Object == KnotObject.Cleat)
            {
                var (a, b) = G.ObjectEnds(0.25f);
                var mid = (a + b) * 0.5f;
                // The cleat's base under the middle, then the bar with its two horns.
                _mb.Disc(mid + new Vector2(Shadow, -Shadow), 0.75f, Art.WithAlpha(Art.Ink, 0.2f));
                _mb.Disc(mid, 0.75f, Art.Ink);
                _mb.Disc(mid, 0.66f, Art.Hex("8C93A6"));
                Bar(a, b, 0.6f, Art.Hex("B9BFCC"), Art.Hex("E1E5EE"), true);
            }
        }

        private void Bar(Vector2 a, Vector2 b, float width, Color body, Color light, bool shadow)
        {
            _tmp2.Clear();
            _tmp2.Add(a);
            _tmp2.Add(b);
            if (shadow) _mb.Strip(_tmp2, width + 0.14f, Art.WithAlpha(Art.Ink, 0.2f), -1, 0, new Vector2(Shadow, -Shadow));
            _mb.Strip(_tmp2, width + 0.14f, Art.Ink);
            _mb.Strip(_tmp2, width, body);
            var n = new Vector2(-(b - a).normalized.y, (b - a).normalized.x);
            _mb.Strip(_tmp2, width * 0.22f, Art.WithAlpha(light, 0.9f), -1, 0, n * width * 0.22f);
        }

        /// <summary>The object drawn again across a rope that passes under it.</summary>
        private void ObjectPatch(Vector2 c)
        {
            var (a, b) = G.ObjectEnds(0);
            var d = (b - a).normalized;
            bool rail = G.Def.Object == KnotObject.Rail;
            float width = rail ? 0.62f : 0.6f;
            _tmp2.Clear();
            _tmp2.Add(c - d * PatchHalf);
            _tmp2.Add(c + d * PatchHalf);
            _mb.Strip(_tmp2, width + 0.14f, Art.Ink, -1, 0, default, false);
            _mb.Strip(_tmp2, width, rail ? Art.Rail : Art.Hex("B9BFCC"), -1, 0, default, false);
            var n = new Vector2(-d.y, d.x);
            var light = rail ? Art.Hex("A9653D") : Art.Hex("E1E5EE");
            _mb.Strip(_tmp2, width * 0.22f, Art.WithAlpha(light, 0.9f), -1, 0, n * width * 0.22f, false);
        }

        /// <summary>Dots along the rest of the working rope's path: bright to the next ring, faint after it.</summary>
        private void DrawGuide(float laid)
        {
            var path = G.WorkingPath;
            float next = G.StepEnd(Mathf.Clamp(NextStep, 0, G.Def.Steps.Count - 1));
            for (float s = laid + 0.35f; s < path.Length; s += 0.3f)
            {
                var p = path.At(s);
                bool near = s <= next;
                _mb.Disc(p, near ? 0.1f : 0.075f, Art.WithAlpha(Art.Ink, near ? 0.55f : 0.25f), 12);
                _mb.Disc(p, near ? 0.065f : 0.045f, Art.WithAlpha(Color.white, near ? 1f : 0.6f), 12);
            }
        }

        private void DrawRings()
        {
            float pulse = MotionPrefs.Reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            for (int k = Mathf.Max(0, NextStep); k < G.Def.Steps.Count; k++)
            {
                var p = G.WorkingPath.At(G.StepEnd(k));
                float grow = k == NextStep ? 0.06f * pulse : 0f;
                float alpha = k == NextStep ? 1f : 0.5f;
                _mb.Ring(p, 0.3f + grow, 0.44f + grow, Art.WithAlpha(Art.Ink, alpha));
                _mb.Ring(p, 0.33f + grow, 0.41f + grow, Art.WithAlpha(Art.Gold, alpha));
            }
        }

        /// <summary>
        /// The two lanes at the next crossing: they split off the guide path to either side and rejoin it past the
        /// crossing. The over lane is drawn on top of everything, the under lane beneath the rope it crosses.
        /// </summary>
        private void DrawLane(bool over)
        {
            int side = over ? OverSide : -OverSide;
            var path = G.WorkingPath;
            _tmp.Clear();
            const float half = 0.9f, spread = 0.58f;
            for (float t = -half; t <= half + 0.001f; t += 0.08f)
            {
                float s = LaneArc + t;
                var p = path.At(s);
                var tan = G.Tangent(G.Working, s);
                var n = new Vector2(-tan.y, tan.x);
                float bulge = Mathf.Sin((t + half) / (2 * half) * Mathf.PI);
                _tmp.Add(p + n * side * spread * bulge);
            }
            bool hinted = HintLane != 0 && (HintLane > 0) == over;
            float pulse = MotionPrefs.Reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            var fill = hinted ? Art.WithAlpha(Art.Gold, pulse) : Art.WithAlpha(Color.white, over ? 0.95f : 0.8f);
            if (over)
            {
                _mb.Strip(_tmp, 0.26f, Art.Ink);
                _mb.Strip(_tmp, 0.16f, fill);
                return;
            }
            // Under: dashed, so it reads as passing beneath.
            for (int i = 0; i + 2 < _tmp.Count; i += 4)
            {
                _tmp2.Clear();
                _tmp2.Add(_tmp[i]);
                _tmp2.Add(_tmp[i + 1]);
                _tmp2.Add(_tmp[i + 2]);
                _mb.Strip(_tmp2, 0.24f, Art.WithAlpha(Art.Ink, 0.8f));
                _mb.Strip(_tmp2, 0.14f, fill);
            }
        }

        private void Arrow(Vector2 tip, Vector2 dir, Color c)
        {
            var n = new Vector2(-dir.y, dir.x);
            float len = 0.5f, width = 0.72f;
            var basePt = tip - dir * 0.05f;
            _mb.Polygon(new[] { basePt + dir * (len + 0.1f), basePt + n * (width + 0.16f) * 0.5f, basePt - n * (width + 0.16f) * 0.5f }, Art.Ink);
            _mb.Polygon(new[] { basePt + dir * len, basePt + n * width * 0.5f, basePt - n * width * 0.5f }, c);
        }

        private void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
        }
    }
}
