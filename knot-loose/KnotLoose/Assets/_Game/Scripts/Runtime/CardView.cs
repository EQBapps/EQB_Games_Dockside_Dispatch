using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// A modal card in Direction A (win, lose, pause): the screen dims, a white ink-bordered card pops in with a coloured
    /// title banner, then text, stars and buttons stacked down it. The first button is selected for remotes and keyboards.
    /// </summary>
    public class CardView : MonoBehaviour
    {
        private RectTransform _card, _content, _fit;
        private bool _kamo;   // Kamo stands on the card's top edge (the card needs that much more room)
        private float _y;
        private readonly List<Button> _buttons = new List<Button>();
        public static CardView Current { get; private set; }

        public const float Width = 820;

        /// <param name="width">The card's width (a wider card for the tips list in landscape).</param>
        public static CardView Open(Transform parent, string title, Color bannerColor, float width = Width)
        {
            Current?.Close();
            var root = UiFactory.Rect("Card", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // The dim layer spreads past the safe area so the whole screen darkens.
            root.offsetMin = new Vector2(-400, -400);
            root.offsetMax = new Vector2(400, 400);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Art.WithAlpha(Art.Ink, 0.55f);
            var view = root.gameObject.AddComponent<CardView>();
            view.Build(title, bannerColor, width);
            // A remote's focus stays on the card: it can't wander onto the screen underneath.
            FocusKeeper.Add(root.gameObject, root, () => view._buttons.Count > 0 && view._buttons[0] ? view._buttons[0].gameObject : null);
            Current = view;
            return view;
        }

        private void Build(string title, Color bannerColor, float width)
        {
            var parentRect = ((RectTransform)transform.parent).rect;
            float w = Mathf.Min(width, parentRect.width - 60);
            // The card sits in a holder that shrinks it to fit a short screen (see Grow).
            _fit = UiFactory.Rect("Fit", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fill = Ui.InkPanel("Panel", _fit, Art.Panel);
            _card = Ui.RootOf(fill);
            Ui.Place(_card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, 400));
            _content = (RectTransform)fill.transform;

            var banner = Ui.InkPanel("Banner", _card, bannerColor);
            var bannerRoot = Ui.RootOf(banner);
            Ui.Place(bannerRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(Mathf.Min(560, w - 120), 110));
            Ui.Text("Title", banner.transform, title, 52, Color.white);
            _y = 80;
            StartCoroutine(Ui.PopIn(_card));
        }

        public TMP_Text AddText(string text, int size = 38, Color? color = null, float height = 0)
        {
            float h = height > 0 ? height : size * 1.6f;
            var t = Ui.Text("Text", _content, text, size, color ?? Art.Ink);
            t.enableAutoSizing = false;
            Ui.Place((RectTransform)t.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(_content.rect.width - 60, h));
            _y += h + 12;
            Grow();
            return t;
        }

        /// <summary>A reward line: the coin, "+30" in gold, and a caption after it ("coins · 230 in all").</summary>
        public void AddReward(int amount, string caption)
        {
            var row = UiFactory.Rect("Reward", _content, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(_content.rect.width - 60, 70));
            string sub = ColorUtility.ToHtmlStringRGB(Art.SubText);
            var t = Ui.Text("Text", row, $"+{amount}  <size=70%><color=#{sub}>{caption}</color></size>", TypeScale.Heading, Art.Ink);
            t.enableAutoSizing = false;
            t.ForceMeshUpdate();
            // The coin sits just left of the centred text; the text shifts right by half the coin so the pair is centred.
            Ui.Icon("icon_coin", row, Art.Gold, 56, new Vector2(-t.preferredWidth * 0.5f - 6, 2));
            ((RectTransform)t.transform).offsetMin = new Vector2(30, 0);
            ((RectTransform)t.transform).offsetMax = new Vector2(30, 0);
            _y += 70 + 16;
            Grow();
        }

        public void AddStars(int stars)
        {
            var row = UiFactory.Rect("Stars", _content, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(420, 130));
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 130 : 104;
                Ui.Icon("icon_star", row, Art.Ink, size + 14, new Vector2((i - 1) * 132, i == 1 ? -2 : -16));
                Ui.Icon("icon_star", row, i < stars ? Art.Gold : Art.Track, size, new Vector2((i - 1) * 132, i == 1 ? 0 : -14));
            }
            _y += 150;
            Grow();
        }

        public Button AddButton(string label, Color color, Action onClick, string icon = null)
        {
            var b = Ui.InkButton("Button_" + label, _content, color, () => { onClick?.Invoke(); });
            var rt = (RectTransform)b.transform;
            Ui.Place(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(Mathf.Min(560, _content.rect.width - 80), 120));
            var fill = rt.Find("Fill");
            bool light = color == Art.Panel;
            // One line always: a long label ("+2 hearts · Watch a video") steps down to body size rather than wrapping.
            var text = Ui.Text("Label", fill, label, TypeScale.Heading, light ? Art.Ink : Color.white);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSizeMin = TypeScale.Caption;
            ((RectTransform)text.transform).offsetMax = new Vector2(-24, 0);
            if (icon != null)
            {
                Ui.Icon(icon, fill, light ? Art.Ink : Color.white, 56, new Vector2(-rt.sizeDelta.x * 0.5f + 60, 0));
                ((RectTransform)text.transform).offsetMin = new Vector2(96, 0);
            }
            else ((RectTransform)text.transform).offsetMin = new Vector2(24, 0);
            _y += 120 + 30;
            _buttons.Add(b);
            Grow();
            if (_buttons.Count == 1 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
            return b;
        }

        /// <summary>A settings row: the label on the left, an on / off switch on the right; the whole row toggles.</summary>
        public Button AddToggle(string label, bool on, Action onClick)
        {
            var b = Ui.InkButton("Toggle_" + label, _content, Art.Panel, () => { onClick?.Invoke(); });
            var rt = (RectTransform)b.transform;
            Ui.Place(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(_content.rect.width - 80, 110));
            var fill = rt.Find("Fill");
            var text = Ui.Text("Label", fill, label, TypeScale.Body, Art.Ink, TextAnchor.MiddleLeft);
            var tr = (RectTransform)text.transform;
            tr.offsetMin = new Vector2(32, 0);
            tr.offsetMax = new Vector2(-150, 0);
            // The switch: a pill track, blue when on, with a white knob at that end.
            var track = UiFactory.Rect("Switch", fill, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(104, 60));
            var ti = track.gameObject.AddComponent<Image>();
            ti.sprite = UiFactory.Rounded; ti.type = Image.Type.Sliced; ti.color = on ? Art.Blue : Art.Track; ti.raycastTarget = false;
            var knob = UiFactory.Rect("Knob", track, new Vector2(on ? 1 : 0, 0.5f), new Vector2(on ? 1 : 0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(on ? -30 : 30, 0), new Vector2(48, 48));
            var ki = knob.gameObject.AddComponent<Image>();
            ki.sprite = UiFactory.Disc; ki.color = Color.white; ki.raycastTarget = false;
            _y += 110 + 20;
            _buttons.Add(b);
            Grow();
            if (_buttons.Count == 1 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
            return b;
        }

        private void Grow()
        {
            float h = _y + 40 + Ui.Border * 2;
            _card.sizeDelta = new Vector2(_card.sizeDelta.x, h);
            // A tall card (Settings with the privacy switches, the tips list) shrinks to fit a short screen (landscape,
            // TV) rather than running off it.
            var parent = (RectTransform)transform.parent;
            float avail = parent.rect.height - 80;
            float need = h + 60 + (_kamo ? 130 : 0);
            _fit.localScale = Vector3.one * (avail > 0 ? Mathf.Min(1f, avail / need) : 1f);
        }

        /// <summary>Kamo standing on the card's top-left corner, beside the title, and a sticker on its top-right corner.</summary>
        public void PinKamo(string pose, string sticker = null)
        {
            _kamo = true;
            var holder = UiFactory.Rect("Kamo", _card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0f), new Vector2(96, -46), new Vector2(170, 170));
            var img = Ui.Icon(pose, holder, Color.white, 170);
            UiFactory.Stretch((RectTransform)img.transform);
            img.gameObject.AddComponent<Bob>().Set(5f, 2f, 1.9f);
            StartCoroutine(Ui.PopIn(holder, 0.35f));
            if (sticker != null)
            {
                var sh = UiFactory.Rect("Sticker", _card, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-64, 4), new Vector2(110, 110));
                var si = Ui.Icon(sticker, sh, Color.white, 110);
                UiFactory.Stretch((RectTransform)si.transform);
                si.gameObject.AddComponent<Bob>().Set(4f, 8f, 1.6f);
                StartCoroutine(Ui.PopIn(sh, 0.4f));
            }
            Grow();
        }

        /// <summary>One of Kamo's tips in full: Kamo and the sticker on the left, the title and the words beside them.</summary>
        public void AddKamoTip(string pose, string sticker, string title, string body)
        {
            // As tall as the words need at body size (at least room for Kamo): the remote's guide is long.
            float textW = _content.rect.width - 60 - 240;
            var probe = Ui.Text("Probe", _content, body, TypeScale.Body, Art.Ink, TextAnchor.UpperLeft, false);
            probe.enableAutoSizing = false;
            float need = probe.GetPreferredValues(body, textW, 0).y;
            Destroy(probe.gameObject);
            float h = Mathf.Max(300, 86 + need + 12);
            var row = UiFactory.Rect("Tip", _content, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -_y), new Vector2(_content.rect.width - 60, h));
            // (Bob moves the image inside its holder, so each image fills a holder placed where it goes.)
            var kh = UiFactory.Rect("Kamo", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100, h > 300 ? h * 0.5f - 160 : -20), new Vector2(190, 190));
            var k = Ui.Icon(pose, kh, Color.white, 190);
            UiFactory.Stretch((RectTransform)k.transform);
            k.gameObject.AddComponent<Bob>().Set(5f, 2f, 1.9f);
            if (sticker != null)
            {
                var sh = UiFactory.Rect("Sticker", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(176, h > 300 ? h * 0.5f - 52 : 88), new Vector2(96, 96));
                var st = Ui.Icon(sticker, sh, sticker.StartsWith("icon_") ? Art.Ink : Color.white, 96);
                UiFactory.Stretch((RectTransform)st.transform);
                st.gameObject.AddComponent<Bob>().Set(4f, 8f, 1.6f);
            }
            var t = Ui.Text("Title", row, title, TypeScale.Heading, Art.Red, TextAnchor.UpperLeft);
            Ui.Place((RectTransform)t.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(230, -10), new Vector2(row.sizeDelta.x - 240, 60));
            var b = Ui.Text("Body", row, body, TypeScale.Body, Art.Ink, TextAnchor.UpperLeft, false);
            b.fontSizeMin = TypeScale.Caption - 2;
            Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(230, -76), new Vector2(row.sizeDelta.x - 240, h - 86));
            _y += h + 16;
            Grow();
        }

        /// <summary>
        /// Small buttons in columns, each a sticker and a short label (Kamo's tips list). They join the card's
        /// buttons, so a remote moves between them.
        /// </summary>
        public void AddTipGrid(IList<(string label, string sticker, Action onClick)> items, int columns = 2)
        {
            const float bh = 104, gap = 18;
            float cw = _content.rect.width - 80, w = (cw - gap * (columns - 1)) / columns;
            for (int i = 0; i < items.Count; i++)
            {
                var (label, sticker, onClick) = items[i];
                var b = Ui.InkButton("Tip_" + label, _content, Art.Panel, () => onClick?.Invoke());
                var rt = (RectTransform)b.transform;
                int col = i % columns, row = i / columns;
                Ui.Place(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - (columns - 1) * 0.5f) * (w + gap), -_y - row * (bh + gap)), new Vector2(w, bh));
                var fill = rt.Find("Fill");
                if (sticker != null) Ui.Icon(sticker, fill, sticker.StartsWith("icon_") ? Art.Ink : Color.white, 74, new Vector2(-w * 0.5f + 52, 0));
                var text = Ui.Text("Label", fill, label, TypeScale.Body, Art.Ink, TextAnchor.MiddleLeft);
                text.fontSizeMin = TypeScale.Caption - 2;
                var tr = (RectTransform)text.transform;
                tr.offsetMin = new Vector2(100, 0);
                tr.offsetMax = new Vector2(-12, 0);
                _buttons.Add(b);
                if (_buttons.Count == 1 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
            }
            int rows = (items.Count + columns - 1) / columns;
            _y += rows * (bh + gap) + 12;
            Grow();
        }

        public void Close()
        {
            if (Current == this) Current = null;
            if (this) Destroy(gameObject);
        }

        private void OnDestroy() { if (Current == this) Current = null; }
    }
}
