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
                if ((look.Night || look.Lanterns) && rng.Next(3) > 0) x = streakX + ((float)rng.NextDouble() - 0.5f) * 2.4f;
                float w = 0.3f + (float)rng.NextDouble() * 0.9f;
                mb.Rect(new Rect(x, y, w, 0.06f), look.Streak, look.Streak);
            }
        }

        /// <summary>A lighthouse standing at <paramref name="b"/>: white with red bands, its lamp lit (and glowing at night).</summary>
        public static void Lighthouse(MeshBuilder mb, Vector2 b, bool night)
        {
            if (night)
            {
                // The beam sweeps out to sea, away from the middle of the view.
                mb.Polygon(new[] { b + new Vector2(0f, 1.72f), b + new Vector2(6.5f, 2.6f), b + new Vector2(6.5f, 1.3f) }, Art.WithAlpha(Art.Hex("FFE27A"), 0.16f));
                mb.Disc(b + new Vector2(0f, 1.72f), 0.7f, Art.WithAlpha(Art.Hex("FFE27A"), 0.25f), 24);
            }
            mb.Polygon(new[] { b + new Vector2(-0.36f, -0.04f), b + new Vector2(0.36f, -0.04f), b + new Vector2(0.24f, 1.5f), b + new Vector2(-0.24f, 1.5f) }, Art.Ink);
            mb.Polygon(new[] { b + new Vector2(-0.29f, 0.02f), b + new Vector2(0.29f, 0.02f), b + new Vector2(0.19f, 1.44f), b + new Vector2(-0.19f, 1.44f) }, Color.white);
            foreach (var y in new[] { 0.35f, 0.95f })
                mb.Polygon(new[] { b + new Vector2(-0.29f + y * 0.07f, y), b + new Vector2(0.29f - y * 0.07f, y), b + new Vector2(0.28f - (y + 0.22f) * 0.07f, y + 0.22f), b + new Vector2(-0.28f + (y + 0.22f) * 0.07f, y + 0.22f) }, Art.Red);
            mb.Rect(new Rect(b.x - 0.3f, b.y + 1.44f, 0.6f, 0.1f), Art.Ink, Art.Ink);
            mb.Rect(new Rect(b.x - 0.17f, b.y + 1.54f, 0.34f, 0.34f), Art.Ink, Art.Ink);
            mb.Rect(new Rect(b.x - 0.11f, b.y + 1.59f, 0.22f, 0.24f), Art.Hex("FFE27A"), Art.Hex("FFE27A"));
            mb.Polygon(new[] { b + new Vector2(-0.24f, 1.88f), b + new Vector2(0.24f, 1.88f), b + new Vector2(0f, 2.14f) }, Art.Red);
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

        /// <summary>A little sailing boat at <paramref name="boat"/> (the waterline's middle), <paramref name="k"/> its size.</summary>
        public static void Boat(MeshBuilder mb, Vector2 boat, float k, bool lantern = false)
        {
            Vector2 P(float x, float y) => boat + new Vector2(x, y) * k;
            mb.Polygon(new[] { P(-1.25f, 0.45f), P(1.35f, 0.45f), P(0.95f, -0.2f), P(-0.95f, -0.2f) }, Art.Ink);
            mb.Polygon(new[] { P(-1.1f, 0.38f), P(1.2f, 0.38f), P(0.88f, -0.12f), P(-0.88f, -0.12f) }, Art.Red);
            mb.Rect(new Rect(boat.x - 0.05f * k, boat.y + 0.4f * k, 0.1f * k, 2.0f * k), Art.Ink, Art.Ink);
            mb.Polygon(new[] { P(0.1f, 2.35f), P(0.1f, 0.6f), P(1.25f, 0.6f) }, Color.white);
            mb.Polygon(new[] { P(-0.1f, 2.0f), P(-0.1f, 0.65f), P(-0.95f, 0.65f) }, Art.Hex("FFF3D6"));
            if (lantern) mb.Disc(P(1.15f, 0.8f), 0.16f * k, Art.Hex("FFE27A"), 12);
        }
    }
}
