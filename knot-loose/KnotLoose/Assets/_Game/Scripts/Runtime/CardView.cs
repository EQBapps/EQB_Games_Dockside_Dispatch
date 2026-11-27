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
        private RectTransform _card, _content;
        private float _y;
        private readonly List<Button> _buttons = new List<Button>();
        public static CardView Current { get; private set; }

        public const float Width = 820;

        public static CardView Open(Transform parent, string title, Color bannerColor)
        {
            Current?.Close();
            var root = UiFactory.Rect("Card", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // The dim layer spreads past the safe area so the whole screen darkens.
            root.offsetMin = new Vector2(-400, -400);
            root.offsetMax = new Vector2(400, 400);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = Art.WithAlpha(Art.Ink, 0.55f);
            var view = root.gameObject.AddComponent<CardView>();
            view.Build(title, bannerColor);
            Current = view;
            return view;
        }

        private void Build(string title, Color bannerColor)
        {
            var parentRect = ((RectTransform)transform.parent).rect;
            float w = Mathf.Min(Width, parentRect.width - 60);
            var fill = Ui.InkPanel("Panel", transform, Art.Panel);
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
            _card.sizeDelta = new Vector2(_card.sizeDelta.x, _y + 40 + Ui.Border * 2);
        }

        public void Close()
        {
            if (Current == this) Current = null;
            if (this) Destroy(gameObject);
        }

        private void OnDestroy() { if (Current == this) Current = null; }
    }
}
