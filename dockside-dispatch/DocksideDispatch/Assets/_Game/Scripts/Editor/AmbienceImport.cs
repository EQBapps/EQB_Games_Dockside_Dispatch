using UnityEditor;
using UnityEngine;

namespace Dockside.EditorTools
{
    /// <summary>
    /// Import settings for the harbour ambience (Resources/Ambience, Tools/make_ambience.py): the two 64 s loops are
    /// streamed from disk (Vorbis, 32 kHz) so they cost almost no memory; the short horns stay compressed in memory.
    /// </summary>
    public class AmbienceImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Ambience/")) return;
            var importer = (AudioImporter)assetImporter;
            bool loop = assetPath.Contains("amb_load") || assetPath.Contains("amb_unload");
            var s = importer.defaultSampleSettings;
            s.loadType = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = loop ? 0.3f : 0.5f;
            s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            s.sampleRateOverride = 32000;
            s.preloadAudioData = !loop;
            importer.defaultSampleSettings = s;
            importer.forceToMono = false;
            importer.loadInBackground = loop;
        }
    }
}
