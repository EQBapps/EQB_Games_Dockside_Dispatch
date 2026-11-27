using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// TextMeshPro font assets for the game's two typefaces (M PLUS Rounded 1c Bold and ExtraBold), saved next to the font
    /// files in Resources/Fonts so builds carry their shader. Dynamic and multi-atlas: anything not prefilled here (rare
    /// Japanese) is added on the device. Menu: KnotLoose > Build Text Fonts.
    /// </summary>
    public static class TextFonts
    {
        private const string Folder = "Assets/_Game/Resources/Fonts";

        [MenuItem("KnotLoose/Build Text Fonts")]
        public static void Build()
        {
            // Every character the game's own text uses, so the common glyphs are baked in rather than drawn on the device.
            var chars = new System.Collections.Generic.HashSet<char>();
            for (char c = ' '; c <= '~'; c++) chars.Add(c);
            foreach (char c in "·…–—’‘“”×✓★♥←→↑↓") chars.Add(c);
            foreach (var file in Directory.GetFiles("Assets/_Game/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (char c in File.ReadAllText(file)) if (c > 0x2E80) chars.Add(c);
            string all = new string(chars.ToArray());

            foreach (var name in new[] { "MPLUSRounded1c-Bold", "MPLUSRounded1c-ExtraBold" })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/{name}.ttf");
                if (font == null) { Debug.LogError($"[KnotLoose] Font not found: {Folder}/{name}.ttf"); continue; }
                string path = $"{Folder}/{name} SDF.asset";
                AssetDatabase.DeleteAsset(path);
                var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                fa.name = name + " SDF";
                fa.TryAddCharacters(all, out string missing);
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
