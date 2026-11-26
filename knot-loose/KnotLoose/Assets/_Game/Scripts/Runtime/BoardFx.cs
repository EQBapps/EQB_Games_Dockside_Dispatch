using System.Collections;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Direction A's anime touches on the board (GDD: "Art direction"): speed lines behind a pulled rope's tip, a sparkle
    /// where a rope leaves the deck, and a bigger burst when the deck is clear. Each effect is a short-lived mesh drawn
    /// with the board material, above the ropes. Reduce Motion skips the speed lines and keeps the sparkles small.
    /// </summary>
    public class BoardFx : MonoBehaviour
    {
        private const int Order = 1100;

        /// <summary>A few white streaks trailing behind a point, pointing back along <paramref name="dir"/>.</summary>
        public void SpeedLines(Vector2 at, Vector2 dir)
        {
            if (MotionPrefs.Reduced) return;
            StartCoroutine(Run(0.28f, (mb, e) =>
            {
                var n = new Vector2(-dir.y, dir.x);
                float a = 1f - e;
                for (int i = -2; i <= 2; i++)
                {
                    float side = i * 0.22f;
                    float len = 0.9f - Mathf.Abs(i) * 0.18f;
                    var start = at - dir * (0.5f + e * 0.6f) + n * side;
                    mb.Strip(new[] { start, start - dir * len }, 0.06f, Art.WithAlpha(Color.white, 0.85f * a), -1);
                }
            }));
        }

        /// <summary>Little four-pointed stars flying out from a point.</summary>
        public void Sparkle(Vector2 at, float scale = 1f, int count = 6, Color? tint = null)
        {
            var c = tint ?? Art.Gold;
            float seed = Random.value * 10f;
            StartCoroutine(Run(0.5f, (mb, e) =>
            {
                float a = 1f - e * e;
                float spread = (MotionPrefs.Reduced ? 0.4f : 1.2f) * scale * Tween.EaseOutCubic(e);
                for (int i = 0; i < count; i++)
                {
                    float ang = (i / (float)count + seed) * Mathf.PI * 2f;
                    var p = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spread;
                    Star(mb, p, 0.2f * scale * (1f - 0.5f * e), Art.WithAlpha(Art.Ink, a));
                    Star(mb, p, 0.14f * scale * (1f - 0.5f * e), Art.WithAlpha(i % 2 == 0 ? c : Color.white, a));
                }
            }));
        }

        private static void Star(MeshBuilder mb, Vector2 c, float r, Color color)
        {
            float t = r * 0.32f;
            mb.Polygon(new[] { c + new Vector2(0, r), c + new Vector2(t, t), c + new Vector2(r, 0), c + new Vector2(t, -t),
                               c + new Vector2(0, -r), c + new Vector2(-t, -t), c + new Vector2(-r, 0), c + new Vector2(-t, t) }, color);
        }

        private IEnumerator Run(float duration, System.Action<MeshBuilder, float> draw)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(transform, false);
            var mesh = new Mesh();
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Material;
            mr.sortingOrder = Order;
            var mb = new MeshBuilder();
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                mb.Clear();
                draw(mb, Mathf.Clamp01(t / duration));
                mb.ApplyTo(mesh);
                yield return null;
            }
            Destroy(mesh);
            Destroy(go);
        }
    }
}
