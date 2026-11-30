using System.Collections.Generic;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Sound effects from Resources/Audio (original sounds synthesised for this game).
    /// A small pool of AudioSources lets sounds overlap; slight pitch variation keeps repeats from sounding robotic.
    /// The on/off setting is saved in PlayerPrefs ("kl.sound").
    /// </summary>
    public static class Sfx
    {
        private const string Key = "kl.sound";
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static AudioSource[] _pool;
        private static int _next;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private static void EnsurePool()
        {
            if (_pool != null && _pool[0]) return;
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            _pool = new AudioSource[8];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = go.AddComponent<AudioSource>();
                _pool[i].playOnAwake = false;
                _pool[i].spatialBlend = 0f;
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor only: called for every sound played (the promo-video recorder logs these to rebuild the audio).</summary>
        public static System.Action<string, float> EditorPlayed;
#endif

        public static void Play(string name, float volume = 1f, float pitchJitter = 0.04f) =>
            PlayPitched(name, volume, 1f + Random.Range(-pitchJitter, pitchJitter));

        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };

        /// <summary>Pitch for the n-th step up a major scale (0 = as recorded): each rope freed plays the next note.</summary>
        public static float ScaleStep(int n)
        {
            n = Mathf.Clamp(n, 0, 14);
            int semis = MajorScale[n % 7] + 12 * (n / 7);
            return Mathf.Pow(2f, semis / 12f);
        }

        /// <summary>Kamo's voice as he pops in (GDD "Audio": chirps and squawks, no words), by his pose.</summary>
        public static void Kamo(string pose)
        {
            string p = pose ?? "";
            if (p.Contains("cheer")) Play("kamo_cheer", 0.55f, 0.06f);
            else if (p.Contains("oops")) Play("kamo_squawk", 0.45f, 0.06f);
            else Play("kamo_chirp", 0.5f, 0.08f);
        }

        public static void PlayPitched(string name, float volume, float pitch)
        {
            if (!Enabled) return;
#if UNITY_EDITOR
            EditorPlayed?.Invoke(name, volume);
#endif
            if (!Clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                Clips[name] = clip;
            }
            if (clip == null) return;
            EnsurePool();
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }
    }
}
