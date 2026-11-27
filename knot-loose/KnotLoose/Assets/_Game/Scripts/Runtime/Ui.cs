using System;
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// Direction A's UI pieces on top of <see cref="UiFactory"/>: white panels with a thick ink border and a hard ink drop
    /// shadow, pill buttons that press down onto their shadow, icons and badges.
    /// </summary>
    public static class Ui
    {
        public const float Border = 7f, ShadowDrop = 10f;

        /// <summary>
        /// A panel: hard shadow, ink border, then the fill. Returns the fill (put content in it); the panel's root is
        /// the fill's parent.
        /// </summary>
        public static Image InkPanel(string name, Transform parent, Color fill, float radiusScale = 1f)
        {
            var root = UiFactory.Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var shadow = Rounded("Shadow", root, Art.Ink);
            ((RectTransform)shadow.transform).offsetMin = new Vector2(0, -ShadowDrop);
            ((RectTransform)shadow.transform).offsetMax = new Vector2(0, -ShadowDrop);
            Rounded("Border", root, Art.Ink);
            var body = Rounded("Fill", root, fill);
            UiFactory.Stretch((RectTransform)body.transform, Border);
            return body;
        }

        private static Image Rounded(string name, Transform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UiFactory.Stretch((RectTransform)go.transform);
            var img = go.AddComponent<Image>();
            img.sprite = UiFactory.Rounded;
            img.type = Image.Type.Sliced;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A panel that works as a button: it presses down onto its shadow, clicks, and shows the focus ring.</summary>
        public static Button InkButton(string name, Transform parent, Color fill, Action onClick)
        {
            var body = InkPanel(name, parent, fill);
            var root = body.transform.parent.gameObject;
            var hit = root.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);   // the whole panel takes the tap
            var b = root.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = hit;
            b.onClick.AddListener(() => { Sfx.Play("click", 0.6f, 0f); onClick?.Invoke(); });
            root.AddComponent<PressDown>();
            root.AddComponent<FocusRing>();
            return b;
        }

        public static Image Icon(string kind, Transform parent, Color color, float size, Vector2 pos = default)
        {
            var rt = UiFactory.Rect("Icon_" + kind, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            var tex = Resources.Load<Texture2D>("UI/" + Cosmetics.Resolve(kind));
            if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        /// <summary>
        /// A label on the type scale. It keeps its size unless the text can't fit at all, and then shrinks at most a
        /// step, so labels that sit side by side stay the same size (the old best fit gave every box its own size).
        /// </summary>
        public static TMP_Text Text(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true)
        {
            var t = UiFactory.Label(name, parent, text, size, color, anchor, bold ? FontStyle.Bold : FontStyle.Normal);
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Round(t.fontSize * 0.8f);
            return t;
        }

        /// <summary>A small red count badge (booster counts), top-right of its parent.</summary>
        public static TMP_Text Badge(Transform parent, float size = 64f)
        {
            var rt = UiFactory.Rect("Badge", parent, Vector2.one, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-6, -6), new Vector2(size, size));
            var ink = rt.gameObject.AddComponent<Image>();
            ink.sprite = UiFactory.Disc;
            ink.color = Art.Ink;
            ink.raycastTarget = false;
            var inner = UiFactory.Rect("Fill", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(inner, 5);
            var fill = inner.gameObject.AddComponent<Image>();
            fill.sprite = UiFactory.Disc;
            fill.color = Art.Red;
            fill.raycastTarget = false;
            return Text("Count", inner, "0", (int)(size * 0.55f), Color.white);
        }

        /// <summary>Lays a rect out by its top-left corner (y down from the top), in the parent's units.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform RootOf(Component c) => (RectTransform)c.transform.parent;

        /// <summary>A short message in a pill near the bottom of <paramref name="parent"/> that fades after a couple of seconds.</summary>
        public static void Toast(Transform parent, string message)
        {
            var fill = InkPanel("Toast", parent, Art.Ink);
            var root = RootOf(fill);
            Place(root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(Mathf.Min(900, 40 + message.Length * 22), 100));
            Text("Text", fill.transform, message, 34, Color.white);
            root.gameObject.AddComponent<ToastFade>();
        }

        /// <summary>Scales in from a little smaller with a slight overshoot (skipped with Reduce Motion).</summary>
        public static IEnumerator PopIn(Transform t, float duration = 0.25f)
        {
            if (MotionPrefs.Reduced) { t.localScale = Vector3.one; yield break; }
            t.localScale = Vector3.one * 0.85f;
            yield return Tween.Run(duration, e => { if (t) t.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, e); }, Tween.EaseOutBack);
        }
    }

    /// <summary>Moves a button's face down onto its shadow while pressed (Direction A's chunky buttons).</summary>
    public class PressDown : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform _border, _fill;
        private bool _down;

        private void Awake()
        {
            _border = transform.Find("Border") as RectTransform;
            _fill = transform.Find("Fill") as RectTransform;
        }

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);

        private void Set(bool down)
        {
            if (down == _down || _border == null) return;
            _down = down;
            var shift = new Vector2(0, down ? -Ui.ShadowDrop * 0.7f : 0);
            _border.anchoredPosition = shift;
            _fill.anchoredPosition = shift;
        }
    }

    /// <summary>Holds a toast for a moment, fades it out and removes it.</summary>
    public class ToastFade : MonoBehaviour
    {
        private float _t;
        private CanvasGroup _group;

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            _group.alpha = _t < 2f ? 1f : Mathf.Clamp01(1f - (_t - 2f) / 0.4f);
            if (_t > 2.4f) Destroy(gameObject);
        }
    }
}
