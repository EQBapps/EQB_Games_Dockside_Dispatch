using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// The pieces of a port's harbour (GDD: "Places"), drawn into a mesh: sky, sun or moon, stars, clouds, islands, the
    /// sea, and each port's landmark (Seto's torii, Lantern Bay's paper lanterns, Kujira Point's whale, Hoshi Reef's lit
    /// lighthouse). The home screen draws the full view; the level draws a strip of it above the board.
    /// </summary>
    public static class HarbourArt
    {
        /// <summary>The sky from the horizon up, with the sun (or the moon and stars) in it.</summary>
        public static void Sky(MeshBuilder mb, Art.PortLook look, float horizon, float left, float right, Vector2 sun, int seed)
        {
            mb.Rect(new Rect(left, horizon, right - left, 16f), look.SkyBottom, look.SkyTop);
            mb.Rect(new Rect(left, horizon + 16f, right - left, 60f), look.SkyTop, look.SkyTop);
            if (look.Night)
            {
                var rng = new System.Random(seed);
                for (int i = 0; i < 70; i++)
                {
                    float x = left + (float)rng.NextDouble() * (right - left), y = horizon + 1.2f + (float)rng.NextDouble() * 14f;
                    float r = 0.03f + (float)rng.NextDouble() * 0.06f;
                    mb.Disc(new Vector2(x, y), r, Art.WithAlpha(Color.white, 0.55f + (float)rng.NextDouble() * 0.45f), 8);
                }
                // A crescent moon: the pale disc with a disc of sky over one side.
                mb.Disc(sun, look.SunSize * 1.9f, Art.WithAlpha(look.Sun, 0.10f), 40);
                mb.Disc(sun, look.SunSize, look.Sun, 40);
                mb.Disc(sun + new Vector2(look.SunSize * 0.42f, look.SunSize * 0.22f), look.SunSize * 0.86f, Color.Lerp(look.SkyTop, look.SkyBottom, 0.35f), 40);
                return;
            }
            mb.Disc(sun, look.SunSize * 2.2f, Art.WithAlpha(Color.white, look.Overcast ? 0.10f : 0.18f), 48);
            mb.Disc(sun, look.SunSize * 1.55f, Art.WithAlpha(Color.white, look.Overcast ? 0.16f : 0.28f), 48);
            mb.Disc(sun, look.SunSize, look.Sun, 48);
            if (look.SunsetBars)
            {
                // Long thin clouds drawn across the setting sun (as in Dockside's golden hour).
                var bar = Art.WithAlpha(Color.Lerp(look.Cloud, look.SkyTop, 0.25f), 0.9f);
                float r = look.SunSize;
                mb.Strip(new[] { sun + new Vector2(-r * 1.9f, r * 0.18f), sun + new Vector2(r * 1.2f, r * 0.18f) }, r * 0.1f, bar);
                mb.Strip(new[] { sun + new Vector2(-r * 0.6f, r * 0.46f), sun + new Vector2(r * 2.1f, r * 0.46f) }, r * 0.07f, bar);
                mb.Strip(new[] { sun + new Vector2(-r * 1.3f, -r * 0.1f), sun + new Vector2(r * 0.5f, -r * 0.1f) }, r * 0.06f, bar);
            }
        }

        /// <summary>A cloud: overlapping discs on a flat base.</summary>
        public static void Cloud(MeshBuilder mb, Vector2 c, float k, Color col)
        {
            mb.Disc(new Vector2(c.x - 0.9f * k, c.y), 0.7f * k, col);
            mb.Disc(new Vector2(c.x, c.y + 0.35f * k), 0.95f * k, col);
            mb.Disc(new Vector2(c.x + 0.95f * k, c.y + 0.05f * k), 0.75f * k, col);
            mb.Strip(new[] { new Vector2(c.x - 1.3f * k, c.y - 0.3f * k), new Vector2(c.x + 1.4f * k, c.y - 0.3f * k) }, 0.8f * k, col);
        }

        /// <summary>A gull far off: a little ink tick (not at night).</summary>
        public static void Gull(MeshBuilder mb, Vector2 g, float k)
        {
            mb.Strip(new[] { new Vector2(g.x - 0.32f * k, g.y + 0.12f * k), new Vector2(g.x - 0.12f * k, g.y + 0.02f * k), new Vector2(g.x, g.y - 0.06f * k),
                             new Vector2(g.x + 0.12f * k, g.y + 0.02f * k), new Vector2(g.x + 0.32f * k, g.y + 0.12f * k) }, 0.07f * k, Art.Ink);
        }

        /// <summary>The sea from <paramref name="bottom"/> to the horizon, with light streaks (moonlight at night).</summary>
        public static void Sea(MeshBuilder mb, Art.PortLook look, float bottom, float horizon, float left, float right, int seed, float streakX = 0f)
        {
            mb.Rect(new Rect(left, bottom, right - left, horizon - bottom), look.SeaDeep, look.SeaLight);
            var rng = new System.Random(seed);
            int n = (int)((right - left) * 1.6f);
            for (int i = 0; i < n; i++)
            {
                float x = left + (float)rng.NextDouble() * (right - left), y = bottom + 0.3f + (float)rng.NextDouble() * (horizon - bottom - 0.5f);
                // At night and at sunset the streaks gather under the moon or the sun.
                if (look.LowLight && rng.Next(3) > 0) x = streakX + ((float)rng.NextDouble() - 0.5f) * 2.4f;
                float w = 0.3f + (float)rng.NextDouble() * 0.9f;
                mb.Rect(new Rect(x, y, w, 0.06f), look.Streak, look.Streak);
            }
        }

        /// <summary>A vermilion torii standing in the sea at <paramref name="t"/> (the foot of its pillars), with its reflection.</summary>
        public static void Torii(MeshBuilder mb, Vector2 t, float k = 1f)
        {
            var verm = Art.Hex("E4483A");
            var reflect = Art.WithAlpha(verm, 0.28f);
            Vector2 P(float x, float y) => t + new Vector2(x, y) * k;
            foreach (var dx in new[] { -0.62f, 0.62f })
                mb.Rect(new Rect(t.x + (dx - 0.13f) * k, t.y - 0.5f * k, 0.26f * k, 0.4f * k), reflect, reflect);
            foreach (var dx in new[] { -0.62f, 0.62f })
            {
                mb.Rect(new Rect(t.x + (dx - 0.15f) * k, t.y, 0.3f * k, 2.1f * k), Art.Ink, Art.Ink);
                mb.Rect(new Rect(t.x + (dx - 0.09f) * k, t.y + 0.04f * k, 0.18f * k, 2.02f * k), verm, verm);
            }
            mb.Rect(new Rect(t.x - 0.98f * k, t.y + 1.46f * k, 1.96f * k, 0.26f * k), Art.Ink, Art.Ink);
            mb.Rect(new Rect(t.x - 0.92f * k, t.y + 1.5f * k, 1.84f * k, 0.18f * k), verm, verm);
            mb.Polygon(new[] { P(-1.32f, 2.32f), P(1.32f, 2.32f), P(1.12f, 2.02f), P(-1.12f, 2.02f) }, Art.Ink);
            mb.Polygon(new[] { P(-1.18f, 2.2f), P(1.18f, 2.2f), P(1.06f, 2.08f), P(-1.06f, 2.08f) }, verm);
            mb.Polygon(new[] { P(-1.4f, 2.44f), P(1.4f, 2.44f), P(1.32f, 2.3f), P(-1.32f, 2.3f) }, Art.Ink);
        }

        /// <summary>A whale's tail rising from the sea at <paramref name="w"/>, with a splash ring.</summary>
        public static void WhaleTail(MeshBuilder mb, Vector2 w, float k = 1f)
        {
            var body = Art.Hex("3A4E6B");
            Vector2 P(float x, float y) => w + new Vector2(x, y) * k;
            mb.Ring(P(0f, 0.02f), 0.55f * k, 0.66f * k, Art.WithAlpha(Color.white, 0.6f), 24);
            // The stock, then the two flukes, each in ink with the body colour inside.
            mb.Polygon(new[] { P(-0.2f, 0f), P(0.2f, 0f), P(0.12f, 0.95f), P(-0.12f, 0.95f) }, Art.Ink);
            mb.Polygon(new[] { P(-0.13f, 0.04f), P(0.13f, 0.04f), P(0.07f, 0.92f), P(-0.07f, 0.92f) }, body);
            mb.Polygon(new[] { P(0f, 0.85f), P(-1.05f, 1.45f), P(-0.85f, 1.05f), P(-0.15f, 0.8f) }, Art.Ink);
            mb.Polygon(new[] { P(0f, 0.85f), P(1.05f, 1.45f), P(0.85f, 1.05f), P(0.15f, 0.8f) }, Art.Ink);
            mb.Polygon(new[] { P(-0.04f, 0.88f), P(-0.95f, 1.36f), P(-0.8f, 1.1f), P(-0.15f, 0.86f) }, body);
            mb.Polygon(new[] { P(0.04f, 0.88f), P(0.95f, 1.36f), P(0.8f, 1.1f), P(0.15f, 0.86f) }, body);
        }

        /// <summary>A string of paper lanterns hung between two points, sagging in the middle.</summary>
        public static void Lanterns(MeshBuilder mb, Vector2 a, Vector2 b, int count, float sag)
        {
            var pts = new Vector2[17];
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / (float)(pts.Length - 1);
                pts[i] = Vector2.Lerp(a, b, t) + new Vector2(0f, -sag * 4f * t * (1f - t));
            }
            mb.Strip(pts, 0.05f, Art.Ink);
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)(count + 1);
                var c = Vector2.Lerp(a, b, t) + new Vector2(0f, -sag * 4f * t * (1f - t) - 0.38f);
                var col = i % 3 == 0 ? Art.Hex("FFC94A") : Art.Hex("F0504A");
                mb.Disc(c, 0.42f, Art.WithAlpha(Art.Hex("FFD27A"), 0.22f), 20);   // glow
                mb.Rect(new Rect(c.x - 0.05f, c.y + 0.2f, 0.1f, 0.18f), Art.Ink, Art.Ink);
                mb.Disc(c, 0.27f, Art.Ink, 20);
                mb.Disc(c, 0.21f, col, 20);
                mb.Rect(new Rect(c.x - 0.21f, c.y - 0.02f, 0.42f, 0.04f), Art.WithAlpha(Art.Ink, 0.35f), Art.WithAlpha(Art.Ink, 0.35f));
                mb.Rect(new Rect(c.x - 0.1f, c.y - 0.34f, 0.2f, 0.08f), Art.Ink, Art.Ink);
            }
        }

        // ---- Ink-outlined shapes: each shape's fill on a slightly larger ink copy (Direction A's cel line). ----

        private const float InkLine = 0.06f;

        /// <summary>A convex shape with an ink outline <paramref name="ink"/> wide (0 = no outline).</summary>
        public static void Shape(MeshBuilder mb, Vector2[] pts, Color fill, float ink = InkLine)
        {
            if (ink > 0f) mb.Polygon(Outset(pts, ink), Art.Ink);
            mb.Polygon(pts, fill);
        }

        /// <summary>A convex polygon pushed out by <paramref name="d"/> along its edges' normals (either winding).</summary>
        private static Vector2[] Outset(Vector2[] p, float d)
        {
            int n = p.Length;
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            float sgn = area >= 0f ? 1f : -1f;
            var o = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = p[(i + n - 1) % n], cur = p[i], next = p[(i + 1) % n];
                Vector2 e1 = (cur - prev).normalized, e2 = (next - cur).normalized;
                Vector2 n1 = new Vector2(e1.y, -e1.x) * sgn, n2 = new Vector2(e2.y, -e2.x) * sgn;
                Vector2 m = (n1 + n2).normalized;
                o[i] = cur + m * (d / Mathf.Max(0.35f, Vector2.Dot(m, n1)));
            }
            return o;
        }

        /// <summary>Draws in a local frame: <c>o</c> the origin (a boat's waterline middle), <c>k</c> the size.</summary>
        private readonly struct Pen
        {
            private readonly MeshBuilder _mb;
            private readonly Vector2 _o;
            private readonly float _k;
            public Pen(MeshBuilder mb, Vector2 o, float k) { _mb = mb; _o = o; _k = k; }
            public Vector2 P(float x, float y) => _o + new Vector2(x, y) * _k;
            public Vector2[] Q(params float[] c)
            {
                var v = new Vector2[c.Length / 2];
                for (int i = 0; i < v.Length; i++) v[i] = P(c[2 * i], c[2 * i + 1]);
                return v;
            }
            /// <summary>An ink-outlined convex shape.</summary>
            public void S(Color fill, params float[] c) => Shape(_mb, Q(c), fill, InkLine * _k);
            /// <summary>A flat shape with no outline (stripes and windows inside an outlined shape).</summary>
            public void F(Color fill, params float[] c) => _mb.Polygon(Q(c), fill);
            public void Box(Color fill, float x0, float y0, float x1, float y1, bool ink = true)
            {
                if (ink) S(fill, x0, y0, x1, y0, x1, y1, x0, y1);
                else F(fill, x0, y0, x1, y0, x1, y1, x0, y1);
            }
            public void Line(Color c, float w, float x0, float y0, float x1, float y1) => _mb.Strip(new[] { P(x0, y0), P(x1, y1) }, w * _k, c);
            public void Dot(Color c, float x, float y, float r) => _mb.Disc(P(x, y), r * _k, c, 16);
        }

        private static readonly Color HullWhite = Art.Hex("F4F1EA"), Cream = Art.Hex("FFF3D6"), Lamp = Art.Hex("FFE27A");

        /// <summary>
        /// The port's boat at <paramref name="pos"/> (its waterline's middle), <paramref name="k"/> its size, facing right.
        /// Each is a boat you would see in a real Japanese harbour of that kind: a Seto Inland Sea fishing boat, a
        /// yakatabune (the roofed party boat hung with lanterns), a whale-watching boat, and Okinawa's sabani sailing canoe.
        /// </summary>
        public static void Boat(MeshBuilder mb, Art.PortLook look, Vector2 pos, float k)
        {
            var p = new Pen(mb, pos, k);
            // The wake along the waterline.
            p.Line(Art.WithAlpha(Color.white, look.Night ? 0.25f : 0.5f), 0.1f, -2.1f, -0.08f, 1.2f, -0.08f);
            p.Line(Art.WithAlpha(Color.white, look.Night ? 0.18f : 0.35f), 0.07f, -2.8f, -0.22f, -1.4f, -0.2f);
            switch (look.Port)
            {
                case 1: Yakatabune(p, look); break;
                case 2: WhaleWatcher(p, look); break;
                case 3: Sabani(p, look); break;
                default: FishingBoat(p, look); break;
            }
        }

        private static void FishingBoat(Pen p, Art.PortLook look)
        {
            var blue = Art.Hex("2F5BD9");
            // Mizzen and its little steadying sail at the stern.
            p.Line(Art.Ink, 0.06f, -1.18f, 0.45f, -1.18f, 1.6f);
            p.S(Cream, -1.15f, 0.62f, -1.15f, 1.52f, -0.9f, 0.7f);
            // Hull: white, a red boot-top at the waterline, a blue rubbing strake, the bow raised.
            p.S(HullWhite, -1.3f, 0.5f, -1.12f, -0.12f, 1.0f, -0.12f, 1.5f, 0.62f);
            p.F(Art.Hex("C93A33"), -1.15f, 0.02f, -1.12f, -0.12f, 1.0f, -0.12f, 1.1f, 0.02f);
            p.Line(blue, 0.08f, -1.25f, 0.43f, 1.43f, 0.55f);
            // Wheelhouse with three windows, its roof, the mast with radar and a masthead light.
            p.Box(HullWhite, -0.85f, 0.5f, -0.1f, 1.2f);
            var glass = look.Lit ? Lamp : Art.Hex("3A4E6B");
            for (int i = 0; i < 3; i++) p.Box(glass, -0.76f + i * 0.22f, 0.84f, -0.6f + i * 0.22f, 1.06f, false);
            p.Box(blue, -0.95f, 1.2f, 0f, 1.32f);
            p.Line(Art.Ink, 0.07f, -0.45f, 1.32f, -0.45f, 2.3f);
            p.Box(HullWhite, -0.7f, 1.9f, -0.2f, 1.99f);
            if (look.Lit) p.Dot(Art.WithAlpha(Lamp, 0.35f), -0.45f, 2.33f, 0.2f);
            p.Dot(look.Lit ? Lamp : Color.white, -0.45f, 2.33f, 0.07f);
            // A line of pennants from the masthead down to the bow.
            p.Line(Art.Ink, 0.03f, -0.45f, 2.25f, 1.46f, 0.66f);
            var flags = new[] { Art.Red, Art.Gold, blue, Color.white, Art.Red };
            for (int i = 0; i < flags.Length; i++)
            {
                float t = (i + 1) / 6.5f, x = Mathf.Lerp(-0.45f, 1.46f, t), y = Mathf.Lerp(2.25f, 0.66f, t);
                p.F(flags[i], x, y, x + 0.13f, y - 0.1f, x + 0.03f, y - 0.2f);
            }
        }

        private static void Yakatabune(Pen p, Art.PortLook look)
        {
            // A long low wooden hull with a gold trim line.
            p.S(Art.Hex("6B3A2A"), -1.75f, 0.32f, -1.52f, -0.12f, 1.42f, -0.12f, 1.85f, 0.45f);
            p.Line(Art.Hex("D9A441"), 0.06f, -1.7f, 0.26f, 1.8f, 0.39f);
            // The cabin: shoji-style windows (warm light from sunset on), the dark curved roof, red lanterns under the eave.
            p.Box(Art.Hex("F4E4C4"), -1.45f, 0.3f, 1.28f, 0.98f);
            var pane = look.Lit ? Art.Hex("FFD27A") : Art.Hex("B9CFDC");
            for (int i = 0; i < 7; i++)
            {
                float x = -1.36f + i * 0.375f;
                p.Box(pane, x, 0.44f, x + 0.28f, 0.8f, false);
                p.Line(Art.WithAlpha(Art.Ink, 0.35f), 0.02f, x + 0.14f, 0.44f, x + 0.14f, 0.8f);
            }
            p.S(Art.Hex("3A2E3F"), -1.78f, 0.98f, 1.6f, 0.98f, 1.4f, 1.24f, -1.58f, 1.24f);
            p.Line(Art.Hex("5A4A60"), 0.05f, -1.5f, 1.16f, 1.32f, 1.16f);
            for (int i = 0; i < 8; i++)
            {
                float x = -1.45f + i * 0.39f;
                if (look.Lit) p.Dot(Art.WithAlpha(Art.Hex("FFD27A"), 0.3f), x, 0.86f, 0.22f);
                p.Dot(Art.Ink, x, 0.86f, 0.12f);
                p.Dot(i % 3 == 1 ? Art.Gold : Art.Red, x, 0.86f, 0.09f);
            }
        }

        private static void WhaleWatcher(Pen p, Art.PortLook look)
        {
            var navy = Art.Hex("1F3F7A");
            p.S(HullWhite, -1.35f, 0.5f, -1.2f, -0.12f, 1.05f, -0.12f, 1.55f, 0.62f);
            p.F(navy, -1.24f, 0.05f, -1.2f, -0.12f, 1.05f, -0.12f, 1.16f, 0.05f);
            p.Line(Art.Hex("2BB3B1"), 0.07f, -1.3f, 0.44f, 1.48f, 0.55f);
            // Cabin with its window band; the open upper deck with passengers at the rail, under a canopy.
            p.Box(HullWhite, -1.0f, 0.5f, 0.75f, 1.05f);
            p.Box(look.Lit ? Lamp : Art.Hex("2E4A6B"), -0.9f, 0.66f, 0.65f, 0.9f, false);
            var people = new[] { Art.Red, Art.Gold, Art.Hex("2F5BD9"), Art.Hex("2BB3B1") };
            for (int i = 0; i < people.Length; i++)
            {
                float x = -0.82f + i * 0.4f;
                p.Box(people[i], x - 0.09f, 1.05f, x + 0.09f, 1.3f);
                p.Dot(Art.Ink, x, 1.39f, 0.095f);
                p.Dot(Art.Hex("FFD9B8"), x, 1.39f, 0.07f);
            }
            p.Line(Art.Ink, 0.04f, -1.0f, 1.3f, 0.75f, 1.3f);
            for (float x = -1.0f; x <= 0.76f; x += 0.35f) p.Line(Art.Ink, 0.03f, x, 1.05f, x, 1.3f);
            p.Line(Art.Ink, 0.04f, -0.95f, 1.3f, -0.95f, 1.66f);
            p.Line(Art.Ink, 0.04f, 0.15f, 1.3f, 0.15f, 1.66f);
            p.S(Art.Hex("E8763A"), -1.12f, 1.64f, 0.3f, 1.64f, 0.24f, 1.78f, -1.06f, 1.78f);
            // Mast with radar and a flag.
            p.Line(Art.Ink, 0.06f, 0.55f, 1.05f, 0.55f, 2.0f);
            p.Box(HullWhite, 0.33f, 1.8f, 0.77f, 1.88f);
            p.F(Art.Red, 0.57f, 2.0f, 0.86f, 1.94f, 0.57f, 1.86f);
            if (look.Lit) p.Dot(Lamp, 0.55f, 2.04f, 0.07f);
        }

        private static void Sabani(Pen p, Art.PortLook look)
        {
            // Okinawa's sabani: a slender wooden hull, a sculling oar at the stern, a tall batten sail.
            p.Line(Art.Ink, 0.05f, -1.3f, 0.22f, -1.62f, -0.3f);
            p.S(Art.Hex("A0603A"), -1.45f, 0.26f, -1.2f, -0.1f, 1.2f, -0.1f, 1.68f, 0.4f);
            p.Line(Art.Hex("D49A62"), 0.07f, -1.38f, 0.2f, 1.6f, 0.34f);
            p.Line(Art.Ink, 0.07f, 0.05f, 0.3f, 0.05f, 2.78f);
            p.S(Art.Hex("F3E2B8"), 0.12f, 0.55f, 1.3f, 0.62f, 1.44f, 2.36f, 0.12f, 2.64f);
            foreach (float y in new[] { 1.0f, 1.45f, 1.9f })
            {
                float right = 1.3f + 0.14f * (y - 0.62f) / 1.74f;
                p.Line(Art.Hex("C9A878"), 0.04f, 0.14f, y + 0.05f, right - 0.02f, y - 0.03f);
            }
            if (look.Lit)
            {
                p.Dot(Art.WithAlpha(Lamp, 0.35f), -1.1f, 0.55f, 0.24f);
                p.Dot(Lamp, -1.1f, 0.55f, 0.08f);
            }
        }

        /// <summary>
        /// A breakwater with its harbour light at <paramref name="tip"/> (the light's foot): Japanese harbours mark their
        /// entrance with a red light on one side and a white one on the other. The concrete wall runs from the tip off the
        /// side of the view (<paramref name="dir"/> +1 to the right, -1 to the left), with blocks heaped along its foot.
        /// </summary>
        public static void Breakwater(MeshBuilder mb, Art.PortLook look, Vector2 tip, float dir, float k, bool red)
        {
            var p = new Pen(mb, tip, k);
            var conc = Color.Lerp(Art.Hex("D3CEC5"), look.SeaDeep, look.Night ? 0.6f : 0.12f);
            var face = Color.Lerp(conc, Art.Ink, 0.22f);
            float d = dir, len = 40f;
            // The wall (top and its darker face), then the heaped blocks along its foot.
            p.S(conc, 0f, 0f, 0f, -0.32f, d * len, -0.32f, d * len, 0f);
            p.Box(face, Mathf.Min(0f, d * len), -0.32f, Mathf.Max(0f, d * len), -0.12f, false);
            // Rough concrete blocks heaped along the foot, two rows of uneven sizes, the waterline foaming against them.
            var rng = new System.Random(17);
            var rock = Color.Lerp(face, Art.Ink, 0.12f);
            for (int row = 0; row < 2; row++)
                for (float x = 0.05f + row * 0.12f; x < 22f; x += 0.2f + (float)rng.NextDouble() * 0.14f)
                {
                    float r = 0.12f + (float)rng.NextDouble() * 0.08f, y = -0.3f - row * 0.1f + (float)rng.NextDouble() * 0.04f;
                    var pts = new float[10];
                    float a0 = (float)rng.NextDouble() * 6.28f;
                    for (int v = 0; v < 5; v++)
                    {
                        float a = a0 + v * 1.2566f, rr = r * (0.8f + (float)rng.NextDouble() * 0.3f);
                        pts[2 * v] = d * x + Mathf.Cos(a) * rr; pts[2 * v + 1] = y + Mathf.Sin(a) * rr * 0.8f;
                    }
                    p.S(row == 0 ? rock : face, pts);
                }
            p.Line(Art.WithAlpha(Color.white, look.Night ? 0.3f : 0.6f), 0.05f, d * -0.1f, -0.5f, d * 22f, -0.5f);
            // The light: a round tower, its gallery, the lantern (lit from sunset on) and its cap; a glow and a
            // reflection after dark.
            var body = red ? Art.Hex("E4483A") : HullWhite;
            var lamp = red ? Art.Hex("FF8A7A") : Lamp;
            if (look.Lit)
            {
                p.Dot(Art.WithAlpha(lamp, 0.22f), d * 0.35f, 1.42f, 0.7f);
                for (int i = 0; i < 4; i++)   // its reflection: broken glints under it, fading down
                    p.Box(Art.WithAlpha(lamp, 0.4f - i * 0.08f), d * 0.35f - 0.22f + i * 0.04f, -0.62f - i * 0.22f, d * 0.35f + 0.22f - i * 0.04f, -0.57f - i * 0.22f, false);
            }
            float cx = d * 0.35f;
            p.S(body, cx - 0.24f, 0f, cx + 0.24f, 0f, cx + 0.17f, 1.12f, cx - 0.17f, 1.12f);
            p.Box(red ? Color.white : Art.Red, cx - 0.21f, 0.38f, cx + 0.21f, 0.48f, false);
            p.Box(Art.Ink, cx - 0.26f, 1.12f, cx + 0.26f, 1.2f, false);
            p.Box(look.Lit ? lamp : Art.Hex("9DB7C9"), cx - 0.12f, 1.2f, cx + 0.12f, 1.48f);
            p.S(body, cx - 0.17f, 1.48f, cx + 0.17f, 1.48f, cx, 1.68f);
        }

        /// <summary>
        /// The islands on the horizon, in two layers (far ones paler, in the haze), each port's way: Seto's wooded islands
        /// with pines, Lantern Bay's hills with houses (lit from sunset), Kujira Point's high headlands, Hoshi Reef's low
        /// sandy islets.
        /// </summary>
        public static void Islands(MeshBuilder mb, Art.PortLook look, float horizon, float left, float right, int seed)
        {
            var rng = new System.Random(seed);
            var haze = Color.Lerp(look.IslandB, look.SkyBottom, 0.5f);
            for (float x = left; x < right; x += 1.6f + (float)rng.NextDouble() * 1.8f)
            {
                float r = 0.9f + (float)rng.NextDouble() * 1.0f;
                mb.Disc(new Vector2(x, horizon - r * (look.Port == 3 ? 0.85f : 0.72f)), r, haze, 40);
            }
            float lift = look.Port == 2 ? 0.3f : look.Port == 3 ? 0.78f : 0.55f;   // how much of each island sinks below the horizon
            var near = new[] { (-9.2f, 2.6f), (-5.6f, 1.9f), (-1.8f, 1.3f), (2.6f, 1.6f), (6.6f, 2.8f), (10.4f, 2.2f) };
            for (int i = 0; i < near.Length; i++)
            {
                var (cx, r) = near[i];
                if (cx + r < left || cx - r > right) continue;
                var c = new Vector2(cx, horizon - r * lift);
                var col = i % 2 == 0 ? look.IslandA : look.IslandB;
                if (look.Port == 3) mb.Disc(c + new Vector2(0f, -0.1f), r + 0.14f, Color.Lerp(Art.Hex("F2E2B6"), look.SeaDeep, look.Night ? 0.6f : 0f), 48);
                mb.Disc(c, r, col, 48);
                float top = c.y + r;
                var dark = Color.Lerp(col, Art.Ink, 0.3f);
                if (look.Port == 0)
                {
                    // Pines along the crown.
                    for (int t = -1; t <= 1; t++)
                    {
                        float tx = cx + t * r * 0.32f, ty = c.y + Mathf.Sqrt(Mathf.Max(0f, r * r - (tx - cx) * (tx - cx))) - 0.05f;
                        mb.Polygon(new[] { new Vector2(tx - 0.2f, ty), new Vector2(tx + 0.2f, ty), new Vector2(tx, ty + 0.42f) }, dark);
                        mb.Polygon(new[] { new Vector2(tx - 0.15f, ty + 0.2f), new Vector2(tx + 0.15f, ty + 0.2f), new Vector2(tx, ty + 0.55f) }, dark);
                    }
                }
                else if (look.Port == 1 && i % 2 == 1)
                {
                    // A few houses on the slope, their windows lit from sunset on.
                    for (int h = 0; h < 3; h++)
                    {
                        float hx = cx - r * 0.45f + h * r * 0.42f, hy = horizon + 0.05f + (1 - Mathf.Abs(h - 1)) * r * 0.18f;
                        var wall = Color.Lerp(Art.Hex("F4E4C4"), col, 0.35f);
                        mb.Rect(new Rect(hx - 0.2f, hy, 0.4f, 0.3f), wall, wall);
                        mb.Polygon(new[] { new Vector2(hx - 0.27f, hy + 0.3f), new Vector2(hx + 0.27f, hy + 0.3f), new Vector2(hx, hy + 0.5f) }, dark);
                        var win = look.Lit ? Art.Hex("FFD27A") : Color.Lerp(wall, Art.Ink, 0.35f);
                        mb.Rect(new Rect(hx - 0.07f, hy + 0.08f, 0.14f, 0.12f), win, win);
                    }
                }
            }
        }

        /// <summary>Hoshi Reef's turquoise shallows over the reef, in front of the islets (by day).</summary>
        public static void Shallows(MeshBuilder mb, Art.PortLook look, float horizon)
        {
            if (look.Port != 3 || look.Night) return;
            var col = Art.WithAlpha(Art.Hex("54D6C8"), look.Lit ? 0.45f : 0.8f);
            foreach (var (cx, r) in new[] { (-5.6f, 1.9f), (2.6f, 1.6f), (10.4f, 2.2f) })
            {
                var pts = new Vector2[12];
                for (int i = 0; i < pts.Length; i++)
                {
                    float a = Mathf.PI * i / (pts.Length - 1);
                    pts[i] = new Vector2(cx + Mathf.Cos(a) * r * 1.35f, horizon - 0.02f - Mathf.Sin(a) * 0.32f);
                }
                mb.Polygon(pts, col);
            }
        }
    }
}
