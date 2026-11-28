using System;
using UnityEngine;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// Kamo's spotlight for the tutorials: the board dims except a circle round the rope, element or button Kamo is
    /// talking about, a gold ring pulses on it and (optionally) a gold arrow bounces above it. It sits behind the HUD's
    /// panels (the HUD stays bright) and never takes a tap, so the player taps straight through to the thing itself.
    /// The target is asked for every frame (a screen point and a radius in pixels), so it follows the board as it fits
    /// and the rope as the game moves on. With Reduce Motion the ring and arrow hold still.
    /// </summary>
    public class KamoSpot : MonoBehaviour
    {
        private const float DimAlpha = 0.5f;
        private RectTransform _root, _hole, _ring, _pointer;
        private readonly RectTransform[] _sides = new RectTransform[4];
        private Image _holeImg, _ringImg;
        private readonly Image[] _sideImgs = new Image[4];
        private Image[] _pointerImgs;
        private Canvas _canvas;
        private Func<Vector2?> _where;
        private Func<float> _radius;
        private bool _dim, _showPointer;
        private float _fade;
        private static Sprite _holeSprite;

        /// <summary>True while something is spotlit.</summary>
        public bool Active => _where != null;

        public static KamoSpot Create(Canvas canvas)
        {
            var rt = UiFactory.Rect("KamoSpot", canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.SetAsFirstSibling();   // behind the HUD's panels: the board dims, the HUD doesn't
            var spot = rt.gameObject.AddComponent<KamoSpot>();
            spot._canvas = canvas;
            spot.Build(rt);
            return spot;
        }

        private void Build(RectTransform root)
        {
            _root = root;
            _hole = Part("Hole", out _holeImg);
            _holeImg.sprite = HoleSprite;
            for (int i = 0; i < 4; i++) _sides[i] = Part("Side" + i, out _sideImgs[i]);
            _ring = Part("Ring", out _ringImg);
            _ringImg.sprite = UiFactory.RingSprite(0.09f);
            _pointer = UiFactory.Rect("Pointer", _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120, 120));
            var shadow = Ui.Icon("icon_play", _pointer, Art.Ink, 118, new Vector2(5, 52));
            shadow.transform.localRotation = Quaternion.Euler(0, 0, -90);
            var arrow = Ui.Icon("icon_play", _pointer, Art.Gold, 96, new Vector2(0, 58));
            arrow.transform.localRotation = Quaternion.Euler(0, 0, -90);
            _pointerImgs = new[] { shadow, arrow };
            foreach (var img in _pointerImgs) img.raycastTarget = false;
            Apply(0f);
        }

        private RectTransform Part(string name, out Image img)
        {
            var rt = UiFactory.Rect(name, _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = Art.WithAlpha(Art.Ink, 0f);
            return rt;
        }

        /// <summary>
        /// Spotlights a target: <paramref name="where"/> gives its centre in screen pixels (null = nothing to show this
        /// frame), <paramref name="radius"/> the circle's radius in pixels. <paramref name="dim"/>: dim the rest of the
        /// board; <paramref name="pointer"/>: the bouncing arrow.
        /// </summary>
        public void Show(Func<Vector2?> where, Func<float> radius, bool dim = true, bool pointer = true)
        {
            _where = where;
            _radius = radius;
            _dim = dim;
            _showPointer = pointer;
        }

        /// <summary>Keeps the spotlight where it is but lifts the dim (e.g. once the player has done the thing once).</summary>
        public void Undim() => _dim = false;

        public void Hide() => _where = null;

        private void LateUpdate()
        {
            float target = _where != null ? 1f : 0f;
            _fade = Mathf.MoveTowards(_fade, target, Time.unscaledDeltaTime / 0.25f);
            Apply(_fade);
        }

        private void Apply(float fade)
        {
            Vector2? p = _where?.Invoke();
            bool on = fade > 0.001f && p.HasValue;
            _hole.gameObject.SetActive(on && _dim);
            foreach (var s in _sides) s.gameObject.SetActive(on && _dim);
            _ring.gameObject.SetActive(on);
            _pointer.gameObject.SetActive(on && _showPointer);
            if (!on) return;

            float scale = _canvas != null ? Mathf.Max(0.01f, _canvas.scaleFactor) : 1f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, p.Value, null, out var c);
            float r = Mathf.Max(40f, (_radius?.Invoke() ?? 80f) / scale);
            bool still = MotionPrefs.Reduced;
            float t = Time.unscaledTime;

            if (_dim)
            {
                // The hole: a soft-edged clear circle in a dim square, the rest of the screen dimmed by four bands round it.
                float size = 2f * r / 0.84f;
                var dim = Art.WithAlpha(Art.Ink, DimAlpha * fade);
                _hole.anchoredPosition = c;
                _hole.sizeDelta = new Vector2(size, size);
                _holeImg.color = Art.WithAlpha(Color.white, fade);
                var half = _root.rect.size * 0.5f + new Vector2(4, 4);
                float x0 = c.x - size * 0.5f, x1 = c.x + size * 0.5f, y0 = c.y - size * 0.5f, y1 = c.y + size * 0.5f;
                Band(0, -half.x, y1, half.x, half.y, dim);          // above
                Band(1, -half.x, -half.y, half.x, y0, dim);         // below
                Band(2, -half.x, y0, x0, y1, dim);                  // left
                Band(3, x1, y0, half.x, y1, dim);                   // right
            }

            float pulse = still ? 1f : 0.75f + 0.25f * Mathf.Sin(t * 5f);
            _ring.anchoredPosition = c;
            _ring.sizeDelta = Vector2.one * (2f * r + 18f);
            _ringImg.color = Art.WithAlpha(UiFactory.FocusColor, pulse * fade);

            if (_showPointer)
            {
                float bounce = still ? 0f : Mathf.Abs(Mathf.Sin(t * 4f)) * 18f;
                _pointer.anchoredPosition = c + new Vector2(0, r + 6f + bounce);
                foreach (var img in _pointerImgs) img.color = Art.WithAlpha(img.color, fade);
            }
        }

        private void Band(int i, float x0, float y0, float x1, float y1, Color c)
        {
            var rt = _sides[i];
            float w = Mathf.Max(0f, x1 - x0), h = Mathf.Max(0f, y1 - y0);
            rt.anchoredPosition = new Vector2(x0 + w * 0.5f, y0 + h * 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            _sideImgs[i].color = c;
        }

        /// <summary>A dim square with a clear, soft-edged circle in it (radius 0.42 of the side).</summary>
        private static Sprite HoleSprite
        {
            get
            {
                if (_holeSprite) return _holeSprite;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Kamo spot hole" };
                var px = new Color32[n * n];
                var ink = (Color32)Art.Ink;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.46f, d)) * DimAlpha;
                        px[y * n + x] = new Color32(ink.r, ink.g, ink.b, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                _holeSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return _holeSprite;
            }
        }
    }
}
