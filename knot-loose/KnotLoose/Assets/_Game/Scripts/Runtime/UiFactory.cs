using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace KnotLoose
{
    /// <summary>Builds uGUI elements in code (no prefabs or imported fonts needed for the prototype).</summary>
    public static class UiFactory
    {
        private static Sprite _rounded;
        private static Font _font, _fontBold;

        /// <summary>M PLUS Rounded 1c Bold (body text): Latin and Japanese in one family. Falls back to Unity's built-in font.</summary>
        public static Font Font => _font ? _font : (_font = Resources.Load<Font>("Fonts/MPLUSRounded1c-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>M PLUS Rounded 1c ExtraBold (titles, numbers, labels).</summary>
        public static Font FontBold => _fontBold ? _fontBold : (_fontBold = Resources.Load<Font>("Fonts/MPLUSRounded1c-ExtraBold") ?? Font);

        /// <summary>White rounded-rectangle sprite, 9-sliced, generated at runtime.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded) return _rounded;
                const int size = 64, radius = 24;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px);
                tex.Apply();
                _rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius));
                return _rounded;
            }
        }

        private static Sprite _outline;

        /// <summary>White rounded-rectangle outline (the focus ring), 9-sliced, generated at runtime.</summary>
        public static Sprite RoundedOutline
        {
            get
            {
                if (_outline) return _outline;
                const int size = 80, radius = 32;
                const float thickness = 9f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Signed distance to the rounded rectangle's edge (negative inside).
                    float qx = Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                    float qy = Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                    float a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + thickness + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                tex.SetPixels32(px);
                tex.Apply();
                _outline = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius));
                return _outline;
            }
        }

        /// <summary>Colour of the focus ring around the selected button or container (remote, gamepad, keyboard).</summary>
        public static readonly Color FocusColor = new Color(1f, 0.82f, 0.2f);

        private static Sprite _disc;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> Rings = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Anti-aliased white disc.</summary>
        public static Sprite Disc => _disc ? _disc : (_disc = Annulus(0f));

        /// <summary>Anti-aliased white ring; thickness is a fraction of the diameter.</summary>
        public static Sprite RingSprite(float thickness)
        {
            int key = Mathf.RoundToInt(thickness * 1000);
            if (Rings.TryGetValue(key, out var s) && s) return s;
            return Rings[key] = Annulus(thickness);
        }

        private static Sprite Annulus(float thickness)
        {
            const int size = 128;
            float rOut = size * 0.5f - 1f, rIn = thickness <= 0 ? -1f : rOut - thickness * size;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                float a = Mathf.Clamp01(rOut - d + 0.5f) * (rIn < 0 ? 1f : Mathf.Clamp01(d - rIn + 0.5f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            go.AddComponent<OrientationScaler>().Apply();
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                         Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(string name, Transform parent, Color color, Color? shadow = null, float shadowOffset = 10f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            if (shadow.HasValue)
            {
                var s = go.AddComponent<Shadow>();
                s.effectColor = shadow.Value;
                s.effectDistance = new Vector2(0, -shadowOffset);
            }
            return img;
        }

        /// <summary>A TextMeshPro label on the type scale (<see cref="TypeScale"/>), stretched over its parent.</summary>
        public static TMP_Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter,
                                     FontStyle style = FontStyle.Bold)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            // ExtraBold for labels and titles, Bold for running text: real weights, never synthetic bold.
            TypeScale.Apply(t, size, color, style == FontStyle.Bold);
            t.alignment = TypeScale.Align(anchor);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            Stretch((RectTransform)go.transform);
            return t;
        }

        public static Button Button(string name, Transform parent, Color bg, Color shadow, Action onClick, string accessibleName)
        {
            var img = Panel(name, parent, bg, shadow, 10f);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.highlightedColor = Color.white;
            b.colors = colors;
            b.onClick.AddListener(() => { Sfx.Play("click", 0.6f, 0f); onClick?.Invoke(); });
            img.gameObject.name = $"Button_{accessibleName}";
            img.gameObject.AddComponent<FocusRing>();
            return b;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Simple icons drawn from rectangles (pause, plus, hook, undo) so no icon font is needed.</summary>
        public static void Icon(string kind, Transform parent, Color color, float size)
        {
            var root = Rect("Icon_" + kind, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            // Outline icons drawn to match the art direction (Resources/UI/icon_*.png, white, tinted here).
            var tex = Resources.Load<Texture2D>("UI/icon_" + kind);
            if (tex != null)
            {
                var img = root.gameObject.AddComponent<Image>();
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                img.color = color;
                img.raycastTarget = false;
                return;
            }
            void Bar(float x, float y, float w, float h, float rot = 0)
            {
                var r = Rect("Bar", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y) * size, new Vector2(w, h) * size);
                r.localRotation = Quaternion.Euler(0, 0, rot);
                var img = r.gameObject.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
            }
            switch (kind)
            {
                case "pause": Bar(-0.17f, 0, 0.18f, 0.7f); Bar(0.17f, 0, 0.18f, 0.7f); break;
                case "berth": Bar(0, 0, 0.7f, 0.14f); Bar(0, 0, 0.14f, 0.7f); break;
                case "crane": Bar(0, 0.22f, 0.14f, 0.5f); Bar(0, 0.47f, 0.6f, 0.12f); Bar(0.12f, -0.12f, 0.36f, 0.12f); Bar(0.24f, -0.02f, 0.12f, 0.24f); break;
                case "undo": Bar(0.05f, 0.22f, 0.6f, 0.12f); Bar(-0.3f, 0.32f, 0.3f, 0.12f, 40); Bar(-0.3f, 0.12f, 0.3f, 0.12f, -40); Bar(0.3f, 0, 0.12f, 0.5f); Bar(0.05f, -0.22f, 0.6f, 0.12f); break;
                case "retry": Bar(0, 0.25f, 0.5f, 0.12f); Bar(-0.25f, 0, 0.12f, 0.5f); Bar(0, -0.25f, 0.5f, 0.12f); Bar(0.25f, 0.12f, 0.12f, 0.26f); break;
            }
        }
    }

    /// <summary>
    /// Gold ring around a button while it is selected and the player is using a remote, gamepad or keyboard
    /// (NavInput.NavMode); the button also grows a little. Touch and mouse players never see it.
    /// </summary>
    public class FocusRing : MonoBehaviour
    {
        private Image _ring;
        private Button _button;
        private bool _on;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _button = GetComponent<Button>();
            var rt = UiFactory.Rect("FocusRing", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(-16, -16); rt.offsetMax = new Vector2(16, 16);
            _ring = rt.gameObject.AddComponent<Image>();
            _ring.sprite = UiFactory.RoundedOutline;
            _ring.type = Image.Type.Sliced;
            _ring.color = UiFactory.FocusColor;
            _ring.raycastTarget = false;
            _ring.enabled = false;
        }

        private void LateUpdate()
        {
            var es = EventSystem.current;
            bool on = NavInput.NavMode && es != null && es.currentSelectedGameObject == gameObject && _button && _button.IsInteractable();
            if (on != _on)
            {
                _on = on;
                _ring.enabled = on;
                if (on) { _baseScale = transform.localScale; _ring.transform.SetAsLastSibling(); }
                else transform.localScale = _baseScale;
            }
            if (on) transform.localScale = _baseScale * (MotionPrefs.Reduced ? 1.04f : 1.04f + 0.015f * Mathf.Sin(Time.unscaledTime * 5f));
        }
    }

    /// <summary>
    /// Keeps the remote's focus on a button that can be seen and pressed, on one screen or card. Unity's automatic
    /// navigation can carry the selection to a button the player can't see (behind a card, or on a hidden canvas), or a
    /// click on nothing can clear it; with a remote the player would then be stuck. Each frame in nav mode this puts the
    /// selection back on the last good button under <see cref="Root"/>, else on <see cref="Fallback"/>.
    /// </summary>
    public class FocusKeeper : MonoBehaviour
    {
        public Transform Root;
        public Func<GameObject> Fallback;
        /// <summary>True while something else (a card on top) owns the focus.</summary>
        public Func<bool> Paused;
        private GameObject _last;

        public static FocusKeeper Add(GameObject host, Transform root, Func<GameObject> fallback, Func<bool> paused = null)
        {
            var k = host.AddComponent<FocusKeeper>();
            k.Root = root;
            k.Fallback = fallback;
            k.Paused = paused;
            return k;
        }

        private void LateUpdate()
        {
            var es = EventSystem.current;
            if (es == null || Root == null || (Paused != null && Paused())) return;
            var cur = es.currentSelectedGameObject;
            if (Valid(cur)) { _last = cur; return; }
            if (!NavInput.NavMode) return;
            var to = Valid(_last) ? _last : Fallback?.Invoke();
            if (Valid(to)) es.SetSelectedGameObject(to);
        }

        private bool Valid(GameObject g) =>
            g != null && g.activeInHierarchy && g.transform.IsChildOf(Root) && g.TryGetComponent<Selectable>(out var s) && s.IsInteractable();
    }
}
