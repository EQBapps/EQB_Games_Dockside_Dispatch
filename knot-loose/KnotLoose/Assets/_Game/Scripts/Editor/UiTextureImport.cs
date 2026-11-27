using UnityEditor;

namespace KnotLoose.EditorTools
{
    /// <summary>
    /// UI art in Resources/UI is drawn at its own shape: no rounding to power-of-two sizes (which squeezed the 900 x 742
    /// logo to 1024 x 512 on the harbour screen and softened the 160 px icons), clean transparent edges, and mipmaps so
    /// big art scales down smoothly on small screens.
    /// </summary>
    public class UiTextureImport : AssetPostprocessor
    {
        private const string Folder = "Assets/_Game/Resources/UI/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
