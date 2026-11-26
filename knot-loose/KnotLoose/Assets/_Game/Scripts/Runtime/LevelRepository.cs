using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Levels baked to Resources/Levels/level_NNN.json (KnotLoose > Bake Levels). A missing or invalid file is generated
    /// on the spot from the same seed. Past the last level the late levels repeat, as in Dockside.
    /// </summary>
    public static class LevelRepository
    {
        public const string Folder = "Levels";
        public static string FileName(int n) => $"level_{n:000}";

        /// <summary>The level number whose content is played at <paramref name="level"/> (late levels repeat after the launch set).</summary>
        public static int Canonical(int level)
        {
            int last = Curriculum.LaunchLevels;
            if (level <= last) return Mathf.Max(1, level);
            const int repeat = 40;   // the last 40 levels go round again
            return last - repeat + 1 + (level - last - 1) % repeat;
        }

        public static LevelData Get(int level)
        {
            int n = Canonical(level);
            var asset = Resources.Load<TextAsset>($"{Folder}/{FileName(n)}");
            LevelData data = null;
            if (asset != null)
            {
                data = JsonUtility.FromJson<LevelData>(asset.text);
                string error = data?.Validate();
                if (error != null)
                {
                    Debug.LogWarning($"[KnotLoose] Baked level {n} is invalid ({error}); generating instead.");
                    data = null;
                }
            }
            data ??= Curriculum.Build(n);
            data.number = level;
            data.hard = Curriculum.IsHard(level);
            return data;
        }
    }
}
