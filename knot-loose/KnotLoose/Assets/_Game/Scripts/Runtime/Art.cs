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

        /// <summary>Rope colours. Each also has its own twist pattern (the same index), so colour is never the only cue.</summary>
        public static readonly Color[] Ropes =
        {
            Hex("F0504A"), // red      - diagonal twist
            Hex("FFC93C"), // yellow   - dots
            Hex("FFF3D6"), // cream    - dashes
            Hex("2F9BE0"), // blue     - long dashes
            Hex("2DB37A"), // green    - double twist
            Hex("4B4FC9"), // indigo   - chevrons
        };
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
