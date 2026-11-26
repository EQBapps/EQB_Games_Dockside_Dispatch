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
        private const int BackgroundOrder = 0, RopeOrderBase = 100, PostOrder = 1000, KnotOrder = 1050;

        public Board Board { get; private set; }
        public readonly Dictionary<int, RopeView> Ropes = new Dictionary<int, RopeView>();

        private Camera _cam;
        private Mesh _background, _posts, _knots;

        public void Build(Board board, Camera cam)
        {
            Board = board;
            _cam = cam;
            foreach (Transform child in transform) Destroy(child.gameObject);
            Ropes.Clear();

            _background = MakeLayer("Deck", BackgroundOrder, BuildDeck);
            _posts = MakeLayer("Posts", PostOrder, BuildPosts);
            _knots = MakeLayer("Knots", KnotOrder, mb => { });

            var depth = DepthOrder(board);
            float runOff = Mathf.Max(board.Width, board.Height) + 4f;
            for (int r = 0; r < board.RopeCount; r++)
            {
                var go = new GameObject($"Rope {r}");
                go.transform.SetParent(transform, false);
                var view = go.AddComponent<RopeView>();
                view.Init(r, new RopePath(board.Paths[r], board.TipDirs[r], runOff), board.Level.ropes[r].color, RopeOrderBase + depth[r] * 2);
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

            // Sky and sea above the rail (behind the top of the HUD on a phone).
            mb.Rect(new Rect(-far, railY + 1.6f, w + far * 2, far), Art.SkyBottom, Art.SkyTop);
            mb.Rect(new Rect(-far, railY + 0.3f, w + far * 2, 1.3f), Art.Sea, Art.SeaLight);

            // Vertical planks with seams, and the odd end joint, all the way down.
            const float plank = 1.5f, seam = 0.05f;
            var rng = new System.Random(Board.Level.number * 31 + 7);
            float x0 = Mathf.Floor((-far) / plank) * plank + (w % plank) * 0.5f;
            for (float x = x0; x < w + far; x += plank)
            {
                var c = rng.Next(3) == 0 ? Art.PlankAlt : Art.Plank;
                mb.Rect(new Rect(x, -far, plank, railY + far), c, c);
                mb.Rect(new Rect(x - seam * 0.5f, -far, seam, railY + far), Art.Seam, Art.Seam);
                for (float y = railY - 2f - (float)rng.NextDouble() * 6f; y > -far; y -= 5f + (float)rng.NextDouble() * 6f)
                    mb.Rect(new Rect(x, y, plank, seam), Art.Seam, Art.Seam);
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

            // The rail along the top of the deck.
            mb.Rect(new Rect(-far, railY, w + far * 2, 0.32f), Art.Rail, Art.Rail);
            mb.Rect(new Rect(-far, railY + 0.26f, w + far * 2, 0.06f), Art.Ink, Art.Ink);
        }

        private void BuildPosts(MeshBuilder mb)
        {
            for (int r = 0; r < Board.RopeCount; r++)
                Post(mb, RopePath.Centre(Board.Paths[r][0]), Art.BollardRadius, Art.Bollard, Art.BollardTop);
            for (int i = 0; i < Board.Level.PegCount; i++)
                Post(mb, RopePath.Centre(Board.Level.Peg(i)), Art.PegRadius, Art.Peg, Art.PegTop);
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
                float d = kv.Value.Path.DistanceTo(p);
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

        private void OnDestroy()
        {
            if (_background) Destroy(_background);
            if (_posts) Destroy(_posts);
            if (_knots) Destroy(_knots);
        }
    }
}
