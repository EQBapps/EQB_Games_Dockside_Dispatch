using System.Collections;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Background music (GDD: "Audio"): a theme per port, played on its levels and on the harbour home when it is the
    /// player's port, and a calm theme for the lessons, Tie-it and the Knot Log. Hoshi Reef, the night port, shares the
    /// calm theme. Tracks are licensed stock music, trimmed with a fade at each end so they loop cleanly, in
    /// Resources/Music (streamed from disk, Vorbis, so they cost little memory and bundle size).
    /// Changing track crossfades; the same track carries on. Its own switch in Settings ("kl.music"), apart from sound effects.
    /// </summary>
    public static class Music
    {
        private const string Key = "kl.music";
        /// <summary>Music sits under the sound effects.</summary>
        private const float Volume = 0.38f;
        private const float Fade = 1.6f;

        private static readonly string[] PortThemes = { "music_seto", "music_lantern", "music_kujira", "music_calm" };
        public const string Calm = "music_calm";

        private static MusicPlayer _player;
        private static string _wanted;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) { if (_wanted != null) Play(_wanted); }
                else if (_player != null) _player.FadeTo(null);
            }
        }

        /// <summary>The theme of a port (chapter 0..3).</summary>
        public static void Port(int chapter) => Play(PortThemes[((chapter % PortThemes.Length) + PortThemes.Length) % PortThemes.Length]);

        public static void Lesson() => Play(Calm);

        public static void Play(string track)
        {
            _wanted = track;
            if (!Enabled) return;
            if (_player == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                _player = go.AddComponent<MusicPlayer>();
            }
            _player.FadeTo(track);
        }

        /// <summary>Two sources so one track fades out while the next fades in.</summary>
        private class MusicPlayer : MonoBehaviour
        {
            private AudioSource _a, _b;
            private string _current;

            private void Awake()
            {
                _a = Make();
                _b = Make();
            }

            private AudioSource Make()
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 0;
                return s;
            }

            public void FadeTo(string track)
            {
                if (track == _current && (track == null || _a.isPlaying)) return;
                _current = track;
                StopAllCoroutines();
                StartCoroutine(Crossfade(track));
            }

            private IEnumerator Crossfade(string track)
            {
                // _a is the one playing; the new track starts on _b, then they swap. A fade cut short leaves _b still
                // sounding: stop it first.
                if (_b.isPlaying) _b.Stop();
                (_a, _b) = (_b, _a);
                var outgoing = _b;
                AudioClip clip = null;
                if (track != null)
                {
                    var req = Resources.LoadAsync<AudioClip>("Music/" + track);
                    yield return req;
                    clip = req.asset as AudioClip;
                }
                float startOut = outgoing.volume, t = 0f;
                if (clip != null)
                {
                    _a.clip = clip;
                    _a.volume = 0f;
                    _a.Play();
                }
                while (t < Fade)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / Fade);
                    outgoing.volume = startOut * (1f - k);
                    if (clip != null) _a.volume = Volume * k;
                    yield return null;
                }
                outgoing.Stop();
                var old = outgoing.clip;
                outgoing.clip = null;
                if (old != null && old != clip) Resources.UnloadAsset(old);
            }
        }
    }
}
