using TMPro;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// The game's type system (UI review, 27 Nov): one rounded typeface in two weights, six sizes, letter spacing on
    /// capitals, and a soft ink shadow under light text on colour. Sizes are in canvas units (1080 x 1920 reference).
    /// Every label goes through <see cref="Apply"/>, so a size asked for anywhere lands on the scale.
    /// </summary>
    public static class TypeScale
    {
        /// <summary>Big moments: LEVEL CLEARED, the PLAY button.</summary>
        public const int Display = 84;
        /// <summary>Hero labels a step below Display (the level number, PLAY on small layouts).</summary>
        public const int Hero = 64;
        /// <summary>Screen and card titles (capitals).</summary>
        public const int Title = 54;
        /// <summary>Panel headings and primary button labels.</summary>
        public const int Heading = 40;
        /// <summary>Running text and secondary button labels.</summary>
        public const int Body = 33;
        /// <summary>Sub-labels and supporting lines.</summary>
        public const int Caption = 28;
        /// <summary>Small capitals tags ("PORT 1 OF 4").</summary>
        public const int Overline = 24;

        /// <summary>The step of the scale nearest a size asked for.</summary>
        public static int Snap(int size) =>
            size >= 75 ? Display : size >= 59 ? Hero : size >= 47 ? Title : size >= 37 ? Heading :
            size >= 31 ? Body : size >= 26 ? Caption : Overline;

        private static TMP_FontAsset _regular, _heavy;
        private static Material _shadowRegular, _shadowHeavy;

        /// <summary>M PLUS Rounded 1c: ExtraBold for titles, numbers and labels; Bold for running text.</summary>
        public static TMP_FontAsset Font(bool heavy)
        {
            if (heavy) return _heavy ? _heavy : (_heavy = Load("MPLUSRounded1c-ExtraBold"));
            return _regular ? _regular : (_regular = Load("MPLUSRounded1c-Bold"));
        }

        private static TMP_FontAsset Load(string name)
        {
            var fa = Resources.Load<TMP_FontAsset>($"Fonts/{name} SDF");
            if (fa != null) return fa;
            // No baked asset (KnotLoose > Build Text Fonts): make one from the font file on the spot.
            var font = Resources.Load<Font>($"Fonts/{name}");
            return font != null ? TMP_FontAsset.CreateFontAsset(font) : TMP_Settings.defaultFontAsset;
        }

        /// <summary>The font's material with a soft ink drop shadow (underlay), shared by every light label.</summary>
        public static Material Shadowed(TMP_FontAsset fa, bool heavy)
        {
            ref Material m = ref heavy ? ref _shadowHeavy : ref _shadowRegular;
            if (m != null) return m;
            m = new Material(fa.material) { name = fa.name + " Shadow" };
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(Art.Ink.r, Art.Ink.g, Art.Ink.b, 0.45f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.15f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
            return m;
        }

        public static TextAlignmentOptions Align(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
            _ => TextAlignmentOptions.Center,
        };

        /// <summary>
        /// Styles a label: the size snapped to the scale, the weight, letter spacing for capitals (tight at display sizes,
        /// open on small tags), and the shadow under light text.
        /// </summary>
        public static void Apply(TMP_Text t, int size, Color color, bool heavy)
        {
            int s = Snap(size);
            var fa = Font(heavy);
            t.font = fa;
            t.fontSize = s;
            t.color = color;
            bool light = color.grayscale > 0.8f && color.a > 0.5f;
            t.fontSharedMaterial = light ? Shadowed(fa, heavy) : fa.material;
            Spacing(t);
        }

        /// <summary>Letter spacing by case and size; call again after changing the text.</summary>
        public static void Spacing(TMP_Text t)
        {
            string s = t.text ?? "";
            bool caps = s.Length > 1 && s == s.ToUpperInvariant() && s != s.ToLowerInvariant();
            t.characterSpacing = !caps ? 0f : t.fontSize >= Title ? 2f : t.fontSize >= Body ? 4f : 8f;
        }
    }
}
