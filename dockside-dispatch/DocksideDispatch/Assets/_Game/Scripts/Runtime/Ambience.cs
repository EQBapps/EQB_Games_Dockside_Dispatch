using System.Collections;
using Dockside.Core;
using UnityEngine;

namespace Dockside
{
    /// <summary>
    /// The harbour's background sound (0.8.0), in place of music: a calm loop per mode, synthesised for the game
    /// (Tools/make_ambience.py, Resources/Ambience, streamed Vorbis).
    /// <list type="bullet">
    /// <item>Load: ocean waves and a light wind, small birds chirping as each wave runs back; now and then a ship's horn far off.</item>
    /// <item>Unload: ocean waves and the calm hum of the town behind the dock road; now and then a truck's or a car's horn,
    /// or a ship's.</item>
    /// </list>
    /// The horns are separate clips played at random intervals, so they never repeat on the loop's beat. Changing mode
    /// crossfades. Its own switch ("Music" in the pause menu, "dd.music"), apart from the sound effects.
    /// </summary>
    public static class Ambience
    {
        private const string Key = "dd.music";
        // A quiet bed (team tests, 30 Nov): the first version was too loud, the second vanished on a phone speaker. The
        // loops are levelled as a phone plays them (make_ambience.py, -25 dB); at this volume they average -32 dB on a
        // phone speaker (the team's choice), about 14 dB under the taps, with each wave swelling in and out around that.
        private const float Volume = 0.49f, Fade = 4f, HornVolume = 0.5f;

        private static AmbiencePlayer _player;
        private static GameMode? _mode;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) { if (_mode.HasValue) Play(_mode.Value); }
                else if (_player != null) _player.FadeTo(null, null);
            }
        }

        /// <summary>The loop for a mode (the same mode again carries on without a restart).</summary>
        public static void Play(GameMode mode)
        {
            _mode = mode;
            if (!Enabled) return;
            if (_player == null)
            {
                var go = new GameObject("Ambience");
                Object.DontDestroyOnLoad(go);
                _player = go.AddComponent<AmbiencePlayer>();
            }
            if (mode == GameMode.Unload) _player.FadeTo("amb_unload", new[] { "amb_truckhorn", "amb_carhorn", "amb_shiphorn" });
            else _player.FadeTo("amb_load", new[] { "amb_shiphorn" });
        }

        /// <summary>Two sources so one loop fades out while the next fades in, and a third for the horns.</summary>
        private class AmbiencePlayer : MonoBehaviour
        {
            private AudioSource _a, _b, _horn;
            private string _current;
            private string[] _horns;
            private float _nextHorn;

            private void Awake()
            {
                _a = Make(true);
                _b = Make(true);
                _horn = Make(false);
                _nextHorn = Time.unscaledTime + Random.Range(90f, 150f);
            }

            private AudioSource Make(bool loop)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = loop;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 0;
                return s;
            }

            public void FadeTo(string loop, string[] horns)
            {
                _horns = horns;
                if (loop == _current && (loop == null || _a.isPlaying)) return;
                _current = loop;
                StopAllCoroutines();
                StartCoroutine(Crossfade(loop));
            }

            private void Update()
            {
                // An occasional horn, far off and soft: every 2-4 minutes, a random one of the mode's horns, from a side.
                if (_current == null || _horns == null || _horns.Length == 0 || Time.unscaledTime < _nextHorn) return;
                _nextHorn = Time.unscaledTime + Random.Range(120f, 240f);
                var clip = Resources.Load<AudioClip>("Ambience/" + _horns[Random.Range(0, _horns.Length)]);
                if (clip == null) return;
                _horn.panStereo = Random.Range(-0.6f, 0.6f);
                _horn.pitch = Random.Range(0.96f, 1.04f);
                _horn.PlayOneShot(clip, Volume * HornVolume);
            }

            private IEnumerator Crossfade(string loop)
            {
                // A fade cut short leaves _b still sounding: stop it first. Then the new loop starts on the idle source.
                if (_b.isPlaying) _b.Stop();
                (_a, _b) = (_b, _a);
                var outgoing = _b;
                AudioClip clip = null;
                if (loop != null)
                {
                    var req = Resources.LoadAsync<AudioClip>("Ambience/" + loop);
                    yield return req;
                    clip = req.asset as AudioClip;
                }
                if (clip != null)
                {
                    _a.clip = clip;
                    _a.volume = 0f;
                    // Start somewhere in the loop, so the first seconds differ each time.
                    _a.time = Random.Range(0f, clip.length * 0.8f);
                    _a.Play();
                }
                float startOut = outgoing.volume, t = 0f;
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
                if (loop == null) _horn.Stop();
            }
        }
    }
}
