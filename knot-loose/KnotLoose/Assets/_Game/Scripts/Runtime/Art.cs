using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Direction A, Sunlit Cel Harbour (GDD: "Art direction"): the palette, rope sizes and the one material everything on
    /// the board is drawn with (Resources/Shaders/Rope2D: vertex colours, anti-aliased edges, twist patterns).
    /// </summary>
    public static class Art
    {
        public static readonly Color Ink = Hex("2A2140");
        public static readonly Color SkyTop = Hex("6EC4FF"), SkyBottom = Hex("D6F0FF");
        public static readonly Color Sea = Hex("2B8FD6"), SeaLight = Hex("5FB3EA");
        public static readonly Color Plank = Hex("EDBE82"), PlankAlt = Hex("E8B678"), Seam = Hex("D9A266"), Rail = Hex("8C4B2A");
        public static readonly Color Bollard = Hex("4A3A4F"), BollardTop = Hex("6B5A70"), Peg = Hex("A8643A"), PegTop = Hex("C9844F");
        public static readonly Color Panel = Color.white, Blue = Hex("2F5BD9"), Red = Hex("F0504A"), Gold = Hex("FFC93C");
        public static readonly Color SubText = Hex("6C6480"), Track = Hex("E7E1EE");

        /// <summary>
        /// How a port's harbour looks (GDD: "Places"): Seto Harbour in the morning, Lantern Bay at sunset, Kujira Point
        /// under cloud, Hoshi Reef at night. The home screen and the sky above the board both use it.
        /// </summary>
        public struct PortLook
        {
            public Color SkyTop, SkyBottom, SeaDeep, SeaLight, IslandA, IslandB, Cloud, Sun, Streak;
            /// <summary>The sun (or moon) height above the horizon, and its size.</summary>
            public float SunHeight, SunSize;
            public bool Night, Overcast, Lanterns, Whale, Torii;
        }

        public static PortLook Look(int chapter)
        {
            switch (((chapter % 4) + 4) % 4)
            {
                case 1:   // Lantern Bay: sunset, paper lanterns.
                    return new PortLook
                    {
                        SkyTop = Hex("7A63D6"), SkyBottom = Hex("FFB98A"), SeaDeep = Hex("3D4A9C"), SeaLight = Hex("E98F72"),
                        IslandA = Hex("9A78B4"), IslandB = Hex("85669F"), Cloud = WithAlpha(Hex("FFE0CC"), 0.9f), Sun = Hex("FFD47E"),
                        Streak = WithAlpha(Hex("FFD9B0"), 0.6f), SunHeight = 1.6f, SunSize = 1.5f, Lanterns = true,
                    };
                case 2:   // Kujira Point: overcast, whale-watching boats.
                    return new PortLook
                    {
                        SkyTop = Hex("8EA6B9"), SkyBottom = Hex("DCE5EA"), SeaDeep = Hex("33667F"), SeaLight = Hex("6F9DB2"),
                        IslandA = Hex("87A4A0"), IslandB = Hex("769490"), Cloud = WithAlpha(Hex("F3F6F8"), 0.96f), Sun = WithAlpha(Color.white, 0.55f),
                        Streak = WithAlpha(Color.white, 0.4f), SunHeight = 7.5f, SunSize = 0.9f, Overcast = true, Whale = true,
                    };
                case 3:   // Hoshi Reef: a starry night.
                    return new PortLook
                    {
                        SkyTop = Hex("10173A"), SkyBottom = Hex("2D3A7C"), SeaDeep = Hex("0C1A44"), SeaLight = Hex("26468A"),
                        IslandA = Hex("223265"), IslandB = Hex("1B2958"), Cloud = WithAlpha(Hex("B9C3F0"), 0.18f), Sun = Hex("FFF3C4"),
                        Streak = WithAlpha(Hex("FFF3C4"), 0.35f), SunHeight = 7.8f, SunSize = 0.85f, Night = true,
                    };
                default:  // Seto Harbour: morning, a torii in the sea.
                    return new PortLook
                    {
                        SkyTop = SkyTop, SkyBottom = SkyBottom, SeaDeep = Hex("2378C9"), SeaLight = SeaLight,
                        IslandA = Hex("9CCBC4"), IslandB = Hex("8DBFB5"), Cloud = WithAlpha(Color.white, 0.95f), Sun = Hex("FFF4C8"),
                        Streak = WithAlpha(Color.white, 0.55f), SunHeight = 7.5f, SunSize = 1.1f, Torii = true,
                    };
            }
        }

        /// <summary>
        /// Rope colours: red, yellow, cream, blue, green, indigo, in the rope style the player has chosen
        /// (<see cref="Cosmetics"/>). Each also has its own twist pattern (the same index), so colour is never the only cue.
        /// </summary>
        public static Color[] Ropes => Cosmetics.RopeColors;
        public static readonly string[] RopeNames = { "red", "yellow", "cream", "blue", "green", "indigo" };

        public static Color Rope(int i) => Ropes[Mathf.Abs(i) % Ropes.Length];

        // Sizes in cells (the board's world unit).
        public const float BodyWidth = 0.30f, InkWidth = 0.44f, ShadowOffset = 0.07f;
        public const float ArrowLength = 0.42f, ArrowWidth = 0.62f;
        public const float BollardRadius = 0.2f, PegRadius = 0.26f;

        private static Material _material;

        /// <summary>The shared board material (transparent, unlit, vertex colours).</summary>
        public static Material Material
        {
            get
            {
                if (_material) return _material;
                var shader = Resources.Load<Shader>("Shaders/Rope2D");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _material = new Material(shader) { name = "Rope2D (runtime)" };
                return _material;
            }
        }

        public static Color Hex(string hex)
        {
            int v = System.Convert.ToInt32(hex, 16);
            return new Color(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f, (v & 0xFF) / 255f, 1f);
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
