using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// The deck: sky and sea at the top, the rail, wooden planks, bollards and pegs, and a <see cref="RopeView"/> per rope.
    /// World units are cells: the board runs from (0, 0) to (width, height). <see cref="Fit"/> places the orthographic
    /// camera so the board fills a given screen rectangle (the space the HUD leaves), whatever the screen's shape.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        /// <summary>Space kept round the board for arrowheads, bollards and the rope loops, in cells.</summary>
        public const float Margin = 0.45f;
        private const int BackgroundOrder = 0, RopeOrderBase = 100, PostOrder = 1000, TarpOrder = 1020, KnotOrder = 1050, LinkOrder = 1040;

        public Board Board { get; private set; }
        public readonly Dictionary<int, RopeView> Ropes = new Dictionary<int, RopeView>();

        private Camera _cam;
        private Mesh _background, _posts, _knots, _links, _tarps, _water;
        private readonly MeshBuilder _waterMb = new MeshBuilder();
        private float[] _tarpAlpha = new float[0];

        public void Build(Board board, Camera cam)
        {
            Board = board;
            _cam = cam;
            foreach (Transform child in transform) Destroy(child.gameObject);
            Ropes.Clear();

            _background = MakeLayer("Deck", BackgroundOrder, BuildDeck);
            _posts = MakeLayer("Posts", PostOrder, BuildPosts);
            _knots = MakeLayer("Knots", KnotOrder, mb => { });
            _water = MakeLayer("Water", BackgroundOrder + 1, mb => { });
            _links = MakeLayer("Links", LinkOrder, mb => { });
            _tarps = MakeLayer("Tarps", TarpOrder, mb => { });
            _tarpAlpha = new float[board.Level.TarpCount];
            for (int i = 0; i < _tarpAlpha.Length; i++) _tarpAlpha[i] = 1;
            BuildTarps();

            var depth = DepthOrder(board);
            float runOff = Mathf.Max(board.Width, board.Height) + 4f;
            for (int r = 0; r < board.RopeCount; r++)
            {
                var go = new GameObject($"Rope {r}");
                go.transform.SetParent(transform, false);
                var view = go.AddComponent<RopeView>();
                view.Init(r, new RopePath(board.Paths[r], board.TipDirs[r], runOff), board.Level.ropes[r].color, RopeOrderBase + depth[r] * 2);
                if (board.LeaderOf[r] >= 0) view.OnBollard = false;
                Ropes[r] = view;
            }
        }

        private Mesh MakeLayer(string name, int order, System.Action<MeshBuilder> build)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name };
            var mb = new MeshBuilder();
            build(mb);
            mb.ApplyTo(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Material;
            mr.sortingOrder = order;
            return mesh;
        }

        /// <summary>
        /// Drawing order: at every crossing the rope on top is drawn later. The generator only builds boards where this
        /// order exists (it is the reverse of a removal order).
        /// </summary>
        private static int[] DepthOrder(Board board)
        {
            int n = board.RopeCount;
            var above = new List<int>[n];
            var below = new int[n];
            for (int i = 0; i < n; i++) above[i] = new List<int>();
            foreach (var x in board.Level.crossings) { above[x.under].Add(x.top); below[x.top]++; }
            var depth = new int[n];
            var queue = new Queue<int>();
            for (int i = 0; i < n; i++) if (below[i] == 0) queue.Enqueue(i);
            int next = 0;
            var placed = new bool[n];
            while (queue.Count > 0)
            {
                int r = queue.Dequeue();
                placed[r] = true;
                depth[r] = next++;
                foreach (int t in above[r]) if (--below[t] == 0) queue.Enqueue(t);
            }
            for (int i = 0; i < n; i++) if (!placed[i]) depth[i] = next++;   // only if a hand-made board has a cycle
            return depth;
        }

        private void BuildDeck(MeshBuilder mb)
        {
            float w = Board.Width, h = Board.Height;
            const float far = 80f;
            float railY = h + Margin + 0.05f;

            // Sky and sea above the rail (behind the top of the HUD on a phone): the port's islands on the horizon, clouds,
            // a sailing boat (Direction A's harbour, as on the home screen).
            float horizon = railY + 1.6f;
            mb.Rect(new Rect(-far, horizon, w + far * 2, far), Art.SkyBottom, Art.SkyTop);
            var rng = new System.Random(Board.Level.number * 31 + 7);
            for (int i = 0; i < 6; i++)
            {
                float cx = -3f + (float)rng.NextDouble() * (w + 6f), cy = horizon + 2.2f + (float)rng.NextDouble() * 4f, k = 0.5f + (float)rng.NextDouble() * 0.4f;
                var white = Art.WithAlpha(Color.white, 0.9f);
                mb.Disc(new Vector2(cx - 0.9f * k, cy), 0.7f * k, white);
                mb.Disc(new Vector2(cx, cy + 0.35f * k), 0.95f * k, white);
                mb.Disc(new Vector2(cx + 0.95f * k, cy + 0.05f * k), 0.75f * k, white);
                mb.Strip(new[] { new Vector2(cx - 1.3f * k, cy - 0.3f * k), new Vector2(cx + 1.4f * k, cy - 0.3f * k) }, 0.8f * k, white);
            }
            for (int i = 0; i < 5; i++)
            {
                float r = 0.9f + (float)rng.NextDouble() * 1.3f;
                mb.Disc(new Vector2(-2f + (float)rng.NextDouble() * (w + 4f), horizon - r * 0.55f), r, Art.Hex(i % 2 == 0 ? "9CCBC4" : "8DBFB5"), 40);
            }
            mb.Rect(new Rect(-far, railY + 0.3f, w + far * 2, 1.3f), Art.Sea, Art.SeaLight);
            var boat = new Vector2(w * 0.72f, railY + 0.75f);
            mb.Polygon(new[] { boat + new Vector2(-0.55f, 0.2f), boat + new Vector2(0.6f, 0.2f), boat + new Vector2(0.42f, -0.1f), boat + new Vector2(-0.42f, -0.1f) }, Art.Ink);
            mb.Polygon(new[] { boat + new Vector2(-0.48f, 0.16f), boat + new Vector2(0.52f, 0.16f), boat + new Vector2(0.38f, -0.05f), boat + new Vector2(-0.38f, -0.05f) }, Art.Red);
            mb.Rect(new Rect(boat.x - 0.025f, boat.y + 0.18f, 0.05f, 0.9f), Art.Ink, Art.Ink);
            mb.Polygon(new[] { boat + new Vector2(0.05f, 1.05f), boat + new Vector2(0.05f, 0.27f), boat + new Vector2(0.55f, 0.27f) }, Color.white);

            // Vertical planks: two tones, a light edge and grain lines, seams, and end joints with their nail heads.
            const float plank = 1.5f, seam = 0.05f;
            float x0 = Mathf.Floor((-far) / plank) * plank + (w % plank) * 0.5f;
            var grain = Art.WithAlpha(Art.Seam, 0.45f);
            var edge = Art.WithAlpha(Color.white, 0.18f);
            for (float x = x0; x < w + far; x += plank)
            {
                var c = rng.Next(3) == 0 ? Art.PlankAlt : Art.Plank;
                mb.Rect(new Rect(x, -far, plank, railY + far), c, c);
                mb.Rect(new Rect(x + seam * 0.5f, -far, 0.06f, railY + far), edge, edge);
                for (int g = 0; g < 2; g++)
                {
                    float gx = x + 0.3f + (float)rng.NextDouble() * (plank - 0.6f);
                    mb.Rect(new Rect(gx, -far, 0.025f, railY + far), grain, grain);
                }
                mb.Rect(new Rect(x - seam * 0.5f, -far, seam, railY + far), Art.Seam, Art.Seam);
                for (float y = railY - 2f - (float)rng.NextDouble() * 6f; y > -far; y -= 5f + (float)rng.NextDouble() * 6f)
                {
                    mb.Rect(new Rect(x, y, plank, seam), Art.Seam, Art.Seam);
                    if (x < -12f || x > w + 12f || y < -12f) continue;   // nail heads only near the board
                    foreach (float nx in new[] { 0.25f, plank - 0.25f })
                        foreach (float ny in new[] { 0.14f, -0.14f })
                            mb.Disc(new Vector2(x + nx, y + ny), 0.045f, Art.WithAlpha(Art.Ink, 0.45f), 10);
                }
            }

            // The play area: a little shade round it, lighter boards inside, and a rope frame with brass rings at the corners.
            var area = new Rect(-Margin + 0.1f, -Margin + 0.1f, w + Margin * 2 - 0.2f, h + Margin * 2 - 0.2f);
            var shadeOut = Art.WithAlpha(Art.Ink, 0.08f);
            mb.Rect(new Rect(-far, -far, w + far * 2, area.yMin + far), shadeOut, shadeOut);
            mb.Rect(new Rect(-far, area.yMax, w + far * 2, railY - area.yMax), shadeOut, shadeOut);
            mb.Rect(new Rect(-far, area.yMin, area.xMin + far, area.height), shadeOut, shadeOut);
            mb.Rect(new Rect(area.xMax, area.yMin, far, area.height), shadeOut, shadeOut);
            var lift = Art.WithAlpha(Color.white, 0.1f);
            mb.Rect(area, lift, Art.WithAlpha(Color.white, 0.16f));
            var frame = new[] { new Vector2(area.xMin, area.yMin), new Vector2(area.xMax, area.yMin), new Vector2(area.xMax, area.yMax),
                                new Vector2(area.xMin, area.yMax), new Vector2(area.xMin, area.yMin) };
            mb.Strip(frame, 0.24f, Art.WithAlpha(Art.Ink, 0.2f), -1, 0, new Vector2(Art.ShadowOffset, -Art.ShadowOffset));
            mb.Strip(frame, 0.24f, Art.Ink);
            mb.Strip(frame, 0.15f, Art.Hex("D9A75A"), 0);
            foreach (var corner in new[] { frame[0], frame[1], frame[2], frame[3] })
            {
                mb.Disc(corner, 0.2f, Art.Ink);
                mb.Ring(corner, 0.07f, 0.16f, Art.Gold);
            }

            // Hatches: a square trapdoor in the deck with slats in its rope's colour and pattern.
            for (int i = 0; i < Board.Level.HatchCount; i++)
            {
                var c = RopePath.Centre(Board.Level.Hatch(i));
                int colour = Board.Level.HatchColor(i);
                const float hs = 0.42f;
                mb.Rect(new Rect(c.x - hs + Art.ShadowOffset, c.y - hs - Art.ShadowOffset, hs * 2, hs * 2), Art.WithAlpha(Art.Ink, 0.25f), Art.WithAlpha(Art.Ink, 0.25f));
                mb.Rect(new Rect(c.x - hs, c.y - hs, hs * 2, hs * 2), Art.Ink, Art.Ink);
                mb.Rect(new Rect(c.x - hs + 0.06f, c.y - hs + 0.06f, hs * 2 - 0.12f, hs * 2 - 0.12f), Art.Rail, Art.Rail);
                for (int k = 0; k < 3; k++)
                {
                    float y = c.y - 0.27f + k * 0.21f;
                    var slat = new[] { new Vector2(c.x - 0.28f, y), new Vector2(c.x + 0.28f, y) };
                    mb.Strip(slat, 0.15f, Art.Ink);
                    mb.Strip(slat, 0.1f, Art.Rope(colour), colour % Art.Ropes.Length);
                }
            }

            // Pulleys: an iron wheel with spokes, on a block.
            for (int i = 0; i < Board.Level.PulleyCount; i++)
            {
                var c = RopePath.Centre(Board.Level.Pulley(i));
                mb.Disc(c + new Vector2(Art.ShadowOffset, -Art.ShadowOffset), 0.4f, Art.WithAlpha(Art.Ink, 0.25f));
                mb.Disc(c, 0.4f, Art.Ink);
                mb.Disc(c, 0.33f, Art.Hex("8C93A6"));
                mb.Ring(c, 0.18f, 0.24f, Art.Ink);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.3f;
                    mb.Strip(new[] { c - d, c + d }, 0.06f, Art.Ink);
                }
                mb.Disc(c, 0.09f, Art.Gold);
            }

            // The rail along the top of the deck.
            mb.Rect(new Rect(-far, railY, w + far * 2, 0.32f), Art.Rail, Art.Rail);
            mb.Rect(new Rect(-far, railY + 0.26f, w + far * 2, 0.06f), Art.Ink, Art.Ink);
        }

        private void BuildPosts(MeshBuilder mb)
        {
            for (int r = 0; r < Board.RopeCount; r++)
            {
                if (Board.LeaderOf[r] < 0)   // a linked rope's tail is tied to its leader's, not to a bollard
                    Post(mb, RopePath.Centre(Board.Paths[r][0]), Art.BollardRadius, Art.Bollard, Art.BollardTop);
                if (!Board.Reversed[r]) continue;
                // A rope that leaves tail first (a pulley ahead): a small arrow behind its bollard, pointing the way out.
                var tail = RopePath.Centre(Board.Paths[r][0]);
                var step = Board.Paths[r][0] - Board.Paths[r][1];
                var dir = new Vector2(step.X, step.Y);
                var n = new Vector2(-dir.y, dir.x);
                var tip = tail + dir * 0.62f;
                mb.Polygon(new[] { tip + dir * 0.12f, tip - dir * 0.2f + n * 0.24f, tip - dir * 0.2f - n * 0.24f }, Art.Ink);
                mb.Polygon(new[] { tip + dir * 0.04f, tip - dir * 0.15f + n * 0.16f, tip - dir * 0.15f - n * 0.16f }, Art.Rope(Board.Level.ropes[r].color));
            }
            for (int i = 0; i < Board.Level.PegCount; i++)
                Post(mb, RopePath.Centre(Board.Level.Peg(i)), Art.PegRadius, Art.Peg, Art.PegTop);
        }

        /// <summary>Glints drifting across the sea strip, and now and then a gull (skipped with Reduce Motion).</summary>
        private void Update()
        {
            if (_water == null || Board == null || MotionPrefs.Reduced) return;
            float w = Board.Width, railY = Board.Height + Margin + 0.05f, t = Time.time;
            _waterMb.Clear();
            var glint = Art.WithAlpha(Color.white, 0.6f);
            for (int i = 0; i < 18; i++)
            {
                float speed = 0.15f + (i % 5) * 0.05f;
                float x = Mathf.Repeat(i * 2.7f + t * speed, w + 8f) - 4f;
                float y = railY + 0.45f + (i * 0.37f % 1.0f);
                float len = 0.25f + (i % 3) * 0.2f;
                float a = 0.35f + 0.35f * Mathf.Sin(t * 1.3f + i);
                _waterMb.Rect(new Rect(x, y, len, 0.05f), Art.WithAlpha(glint, a), Art.WithAlpha(glint, a));
            }
            // A gull gliding across the sky every so often.
            float cycle = Mathf.Repeat(t, 14f);
            if (cycle < 9f)
            {
                var g = new Vector2(-3f + cycle / 9f * (w + 6f), railY + 3.2f + Mathf.Sin(t * 0.9f) * 0.25f);
                float flap = 0.18f * Mathf.Sin(t * 6f);
                var wing = new[] { g + new Vector2(-0.42f, 0.12f + flap), g + new Vector2(-0.15f, 0.12f), g, g + new Vector2(0.15f, 0.12f), g + new Vector2(0.42f, 0.12f + flap) };
                _waterMb.Strip(wing, 0.07f, Art.WithAlpha(Art.Ink, 0.7f));
            }
            _waterMb.ApplyTo(_water);
        }

        /// <summary>
        /// Linked ropes: a short cord from the leader's bollard to the follower's tail, with a little knot at each end,
        /// for as long as both are on the deck.
        /// </summary>
        public void RefreshLinks(GameSession session)
        {
            var mb = new MeshBuilder();
            for (int l = 0; l < Board.RopeCount; l++)
            {
                int f = Board.FollowerOf[l];
                if (f < 0 || !session.OnDeck[l] || !session.OnDeck[f] || !Ropes.TryGetValue(f, out var fv) || !fv) continue;
                var a = RopePath.Centre(Board.Paths[l][0]);
                var b = fv.Path.At(fv.Offset);
                var mid = (a + b) * 0.5f + new Vector2(0, -0.25f);   // the cord sags a little
                var pts = new System.Collections.Generic.List<Vector2>();
                for (int k = 0; k <= 12; k++)
                {
                    float t = k / 12f;
                    pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b);
                }
                var colour = Art.Rope(Board.Level.ropes[f].color);
                mb.Strip(pts, 0.2f, Art.Ink);
                mb.Strip(pts, 0.11f, colour, Board.Level.ropes[f].color % Art.Ropes.Length);
                mb.Disc(b, 0.17f, Art.Ink);
                mb.Disc(b, 0.11f, colour);
            }
            mb.ApplyTo(_links);
        }

        /// <summary>Tarps lifted on the last move fade away; the rest stay over their crossings.</summary>
        public System.Collections.IEnumerator LiftTarps(System.Collections.Generic.List<int> lifted)
        {
            if (lifted.Count == 0) yield break;
            yield return Tween.Run(0.45f, e =>
            {
                foreach (int i in lifted) _tarpAlpha[i] = 1 - e;
                BuildTarps();
            }, Tween.EaseOutCubic);
        }

        /// <summary>A canvas tarp over each covered area: stitched edges, a rope tie at each corner.</summary>
        private void BuildTarps()
        {
            var mb = new MeshBuilder();
            var level = Board.Level;
            var canvas = Art.Hex("E9D9B0");
            var shade = Art.Hex("D6C190");
            for (int i = 0; i < level.TarpCount; i++)
            {
                float a = _tarpAlpha[i];
                if (a <= 0.01f) continue;
                var t = level.Tarp(i);
                var r = new Rect(t.x + 0.05f, t.y + 0.05f, t.w - 0.1f, t.h - 0.1f);
                mb.Rect(new Rect(r.x + 0.1f, r.y - 0.12f, r.width, r.height), Art.WithAlpha(Art.Ink, 0.25f * a), Art.WithAlpha(Art.Ink, 0.25f * a));
                mb.Rect(new Rect(r.x - 0.06f, r.y - 0.06f, r.width + 0.12f, r.height + 0.12f), Art.WithAlpha(Art.Ink, a), Art.WithAlpha(Art.Ink, a));
                mb.Rect(r, Art.WithAlpha(shade, a), Art.WithAlpha(canvas, a));
                // Folds and stitching.
                for (float y = r.yMin + 0.7f; y < r.yMax - 0.3f; y += 0.9f)
                    mb.Rect(new Rect(r.xMin + 0.15f, y, r.width - 0.3f, 0.05f), Art.WithAlpha(shade, a), Art.WithAlpha(shade, a));
                var inner = new Rect(r.x + 0.14f, r.y + 0.14f, r.width - 0.28f, r.height - 0.28f);
                for (float x = inner.xMin; x < inner.xMax - 0.1f; x += 0.24f)
                {
                    mb.Rect(new Rect(x, inner.yMin, 0.12f, 0.035f), Art.WithAlpha(Art.Ink, 0.45f * a), Art.WithAlpha(Art.Ink, 0.45f * a));
                    mb.Rect(new Rect(x, inner.yMax - 0.035f, 0.12f, 0.035f), Art.WithAlpha(Art.Ink, 0.45f * a), Art.WithAlpha(Art.Ink, 0.45f * a));
                }
                foreach (var c in new[] { new Vector2(r.xMin + 0.15f, r.yMin + 0.15f), new Vector2(r.xMax - 0.15f, r.yMin + 0.15f),
                                          new Vector2(r.xMin + 0.15f, r.yMax - 0.15f), new Vector2(r.xMax - 0.15f, r.yMax - 0.15f) })
                {
                    mb.Disc(c, 0.13f, Art.WithAlpha(Art.Ink, a));
                    mb.Disc(c, 0.08f, Art.WithAlpha(Art.Red, a));
                }
            }
            mb.ApplyTo(_tarps);
        }

        /// <summary>
        /// The knots of tied ropes still knotted: two small interlocked rings in the two ropes' colours over their
        /// crossing. Called whenever a knot is loosened or a rope leaves.
        /// </summary>
        public void RefreshKnots(GameSession session)
        {
            var mb = new MeshBuilder();
            var level = Board.Level;
            for (int i = 0; i < level.crossings.Count; i++)
            {
                var x = level.crossings[i];
                if (!session.Knotted[i] || !session.OnDeck[x.top] || !session.OnDeck[x.under]) continue;
                if (session.Hidden(x.Cell)) continue;   // under a tarp: the knot is hidden too
                var c = RopePath.Centre(x.Cell);
                var a = c + new Vector2(-0.15f, 0.13f);
                var b = c + new Vector2(0.15f, -0.13f);
                // A gold medallion behind, so the knot stands out from the ropes.
                mb.Disc(c + new Vector2(Art.ShadowOffset, -Art.ShadowOffset), 0.5f, Art.WithAlpha(Art.Ink, 0.25f));
                mb.Disc(c, 0.5f, Art.Ink);
                mb.Disc(c, 0.43f, Art.Gold);
                mb.Ring(a, 0.12f, 0.31f, Art.Ink);
                mb.Ring(b, 0.12f, 0.31f, Art.Ink);
                mb.Ring(a, 0.16f, 0.27f, Art.Rope(level.ropes[x.under].color));
                mb.Ring(b, 0.16f, 0.27f, Art.Rope(level.ropes[x.top].color));
                // ...linked: the first ring passes back over the second on one side.
                var arc = new System.Collections.Generic.List<Vector2>();
                for (int k = 0; k <= 6; k++)
                {
                    float t = Mathf.Lerp(-0.2f, 1.1f, k / 6f);
                    arc.Add(a + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 0.215f);
                }
                mb.Strip(arc, 0.19f, Art.Ink, -1, 0, default, false);
                mb.Strip(arc, 0.11f, Art.Rope(level.ropes[x.under].color), -1, 0, default, false);
            }
            mb.ApplyTo(_knots);
        }

        private static void Post(MeshBuilder mb, Vector2 c, float radius, Color body, Color top)
        {
            mb.Disc(c + new Vector2(Art.ShadowOffset, -Art.ShadowOffset), radius + 0.05f, new Color(Art.Ink.r, Art.Ink.g, Art.Ink.b, 0.25f));
            mb.Disc(c, radius + 0.05f, Art.Ink);
            mb.Disc(c, radius, body);
            mb.Disc(c + new Vector2(-0.04f, 0.05f), radius * 0.55f, top);
        }

        /// <summary>
        /// Points the orthographic camera so the board (with its margin) fills <paramref name="screenRect"/> (pixels) as
        /// large as it fits, centred in it.
        /// </summary>
        public void Fit(Rect screenRect)
        {
            if (_cam == null || Board == null) return;
            float bw = Board.Width + Margin * 2, bh = Board.Height + Margin * 2;
            float ppu = Mathf.Min(screenRect.width / bw, screenRect.height / bh);
            ppu = Mathf.Max(1f, ppu);
            _cam.orthographic = true;
            _cam.orthographicSize = Screen.height / ppu * 0.5f;
            var boardCentre = new Vector2(Board.Width * 0.5f, Board.Height * 0.5f);
            var offsetPx = screenRect.center - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var camPos = boardCentre - offsetPx / ppu;
            _cam.transform.position = new Vector3(camPos.x, camPos.y, -10f);
            _cam.transform.rotation = Quaternion.identity;
        }

        /// <summary>Pixels per cell at the current fit (for touch tolerances).</summary>
        public float PixelsPerCell => _cam ? Screen.height / (_cam.orthographicSize * 2f) : 1f;

        public Vector2 ScreenToBoard(Vector2 screen)
        {
            var w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            return new Vector2(w.x, w.y);
        }

        public Vector2 BoardToScreen(Vector2 board) => _cam.WorldToScreenPoint(new Vector3(board.x, board.y, 0));

        /// <summary>
        /// The rope under a tap: the nearest within half a cell (at least 24 dp), preferring the rope on top where two
        /// are about as near (at a crossing the player sees the top one). -1 for none.
        /// </summary>
        public int HitTest(Vector2 screenPos, bool[] onDeck)
        {
            var p = ScreenToBoard(screenPos);
            float dpCells = 24f * (Screen.dpi > 0 ? Screen.dpi / 160f : 1f) / PixelsPerCell;
            float reach = Mathf.Max(0.5f, dpCells);
            int best = -1;
            float bestD = float.MaxValue;
            int bestOrder = -1;
            foreach (var kv in Ropes)
            {
                if (!onDeck[kv.Key] || kv.Value == null || kv.Value.Busy) continue;
                float d = kv.Value.Path.DistanceTo(p, kv.Value.Offset);
                if (d > reach) continue;
                int order = kv.Value.GetComponent<MeshRenderer>().sortingOrder;
                bool clearlyNearer = d < bestD - 0.12f;
                bool aboutAsNear = Mathf.Abs(d - bestD) <= 0.12f;
                if (best < 0 || clearlyNearer || (aboutAsNear && order > bestOrder))
                {
                    best = kv.Key;
                    bestD = d;
                    bestOrder = order;
                }
            }
            return best;
        }

        /// <summary>How far past its tip a rope must slide to be off the board (its lane plus the margin).</summary>
        public float ExitDistance(int rope) => Board.Lanes[rope].Length + Margin + 0.5f;

        /// <summary>Where a pulled rope leaves the board (for the sparkle): past its tip, or behind its tail if it backs out.</summary>
        public Vector2 ExitPoint(int rope, RopeView view)
        {
            float lane = Board.Lanes[rope].Length + 0.5f;
            return Board.Reversed[rope] ? view.Path.At(-lane) : view.Path.At(view.Path.Length + lane);
        }

        private void OnDestroy()
        {
            if (_background) Destroy(_background);
            if (_posts) Destroy(_posts);
            if (_knots) Destroy(_knots);
            if (_water) Destroy(_water);
            if (_links) Destroy(_links);
            if (_tarps) Destroy(_tarps);
        }
    }
}
