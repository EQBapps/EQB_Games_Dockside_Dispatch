using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// TextMeshPro font assets for the game's two typefaces (M PLUS Rounded 1c Bold and ExtraBold), saved in
    /// Resources/Fonts so builds carry their shader. The game is English only (30 Nov 2026), so the atlases are static and
    /// hold just the characters the game uses: the font files (with their Japanese glyphs) stay out of the build, in
    /// Assets/_Game/Fonts. Rerun after adding text with new symbols. Menu: KnotLoose > Build Text Fonts.
    /// </summary>
    public static class TextFonts
    {
        private const string Folder = "Assets/_Game/Resources/Fonts";
        private const string Sources = "Assets/_Game/Fonts";

        [MenuItem("KnotLoose/Build Text Fonts")]
        public static void Build()
        {
            // Every character the game's own text uses, so the common glyphs are baked in rather than drawn on the device.
            var chars = new System.Collections.Generic.HashSet<char>();
            for (char c = ' '; c <= '~'; c++) chars.Add(c);
            foreach (char c in "·…–—’‘“”×✓★♥←→↑↓") chars.Add(c);
            // Store prices come in the player's own currency and format (worldwide launch): accented Latin letters
            // (zł, Kč, lei...) and the currency signs, baked where the font has them. Anything else falls back to
            // TextMeshPro's dynamic Liberation Sans (below).
            for (char c = (char)0xA0; c <= (char)0x17F; c++) chars.Add(c);
            foreach (char c in "€₹₩₱₫₺₴₽₦₪฿₸₡₲₵₭₮₼₾₨") chars.Add(c);
            foreach (var file in Directory.GetFiles("Assets/_Game/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (char c in File.ReadAllText(file)) if (c > '~' && c < 0x2E80) chars.Add(c);
            string all = new string(chars.ToArray());

            foreach (var name in new[] { "MPLUSRounded1c-Bold", "MPLUSRounded1c-ExtraBold" })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{Sources}/{name}.ttf");
                if (font == null) { Debug.LogError($"[KnotLoose] Font not found: {Sources}/{name}.ttf"); continue; }
                string path = $"{Folder}/{name} SDF.asset";
                AssetDatabase.DeleteAsset(path);
                var fa = TMP_FontAsset.CreateFontAsset(font, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = name + " SDF";
                fa.TryAddCharacters(all, out string missing);
                // Static: nothing is added on the device, so the build doesn't need the font file.
                fa.atlasPopulationMode = AtlasPopulationMode.Static;
                var fallback = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
                if (fallback != null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
                var shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
                if (shader != null) fa.material.shader = shader;
                AssetDatabase.CreateAsset(fa, path);
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    fa.atlasTextures[i].name = $"{name} Atlas {i}";
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
                }
                fa.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                // Keep the baked glyphs in builds (TextMeshPro clears a dynamic font's data on build by default, which
                // would leave the device to draw every glyph the first time it shows). Not public: set the field.
                var so = new SerializedObject(fa);
                var clear = so.FindProperty("m_ClearDynamicDataOnBuild");
                if (clear != null) { clear.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                EditorUtility.SetDirty(fa);
                Debug.Log($"[KnotLoose] {path}: {fa.characterTable.Count} characters, {fa.atlasTextures.Length} atlas(es)" +
                          (string.IsNullOrEmpty(missing) ? "" : $", missing {missing.Length}"));
            }
            AssetDatabase.SaveAssets();
        }
    }
}
