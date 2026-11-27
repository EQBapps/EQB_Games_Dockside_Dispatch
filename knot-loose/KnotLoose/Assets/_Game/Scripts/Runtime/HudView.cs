using System;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The level screen's HUD in Direction A (GDD: "Screens"): pause, level pill with the port, hearts, Kamo's banner,
    /// "Ropes freed", and Snip / Peek / Mend.
    /// <list type="bullet">
    /// <item>Portrait (every phone, and tablets held upright): top bar, banner under it, progress and boosters at the
    /// bottom; the board gets the space between.</item>
    /// <item>Landscape (tablets, Chromebooks, TV): pause, level, hearts, banner and progress in a column on the left,
    /// boosters in a column on the right; the board fills the middle at full height.</item>
    /// </list>
    /// Everything sits inside the safe area (notches, rounded corners, TV overscan) and re-lays itself out whenever the
    /// screen or window changes shape. <see cref="BoardRect"/> is the space left for the board, in pixels.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        public event Action Paused;
        public event Action<BoosterType> BoosterPressed;

        private Canvas _canvas;
        private RectTransform _safe, _boardArea;
        private RectTransform _pause, _levelPill, _hearts, _banner, _progress, _boosterColumn;
        private TMP_Text _levelText, _portText, _progressText, _bannerTitle, _bannerBody;
        private Image _progressFill, _kamo;
        private readonly List<Image> _heartIcons = new List<Image>();
        private readonly Dictionary<BoosterType, Button> _boosters = new Dictionary<BoosterType, Button>();
        private readonly Dictionary<BoosterType, TMP_Text> _badges = new Dictionary<BoosterType, TMP_Text>();
        private readonly Dictionary<BoosterType, RectTransform> _boosterRoots = new Dictionary<BoosterType, RectTransform>();
        private bool _bannerShown;
        private Vector2Int _laidOutFor;
        private Rect _laidOutSafe;

        public RectTransform Root => _safe;
        public bool Landscape { get; private set; }

        public void Build()
        {
            _canvas = UiFactory.CreateCanvas("HUD");
            _canvas.transform.SetParent(transform, false);
            _safe = UiFactory.Rect("Safe", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _boardArea = UiFactory.Rect("BoardArea", _safe, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Pause
            var pause = Ui.InkButton("Pause", _safe, Art.Panel, () => Paused?.Invoke());
            _pause = (RectTransform)pause.transform;
            Ui.Icon("icon_pause", _pause.Find("Fill"), Art.Ink, 64);

            // Level pill: "LEVEL 18" over the port's name
            var pill = Ui.InkPanel("LevelPill", _safe, Art.Panel);
            _levelPill = Ui.RootOf(pill);
            _levelText = Ui.Text("Level", pill.transform, "LEVEL 1", 50, Art.Ink);
            Ui.Place((RectTransform)_levelText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(320, 62));
            _portText = Ui.Text("Port", pill.transform, "Seto Harbour", 28, Art.SubText);
            Ui.Place((RectTransform)_portText.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(320, 36));

            // Hearts
            var hearts = Ui.InkPanel("Hearts", _safe, Art.Panel);
            _hearts = Ui.RootOf(hearts);
            for (int i = 0; i < GameSession.MaxHearts; i++)
                _heartIcons.Add(Ui.Icon("icon_heart", hearts.transform, Art.Red, 58, new Vector2((i - 1) * 66, 0)));

            // Kamo's banner
            var banner = Ui.InkPanel("Banner", _safe, Art.Panel);
            _banner = Ui.RootOf(banner);
            _kamo = Ui.Icon("kamo_happy", banner.transform, Color.white, 128);
            _bannerTitle = Ui.Text("Title", banner.transform, "", 40, Art.Ink, TextAnchor.LowerLeft);
            _bannerTitle.fontSizeMin = 22;
            _bannerBody = Ui.Text("Body", banner.transform, "", 30, Art.SubText, TextAnchor.UpperLeft);
            _banner.gameObject.SetActive(false);

            // Ropes freed
            _progress = UiFactory.Rect("Progress", _safe, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var label = Ui.Text("Label", _progress, "ROPES FREED", TypeScale.Overline, Art.Ink, TextAnchor.MiddleLeft);
            Ui.Place((RectTransform)label.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, 0), new Vector2(360, 44));
            _progressText = Ui.Text("Count", _progress, "0 / 0", TypeScale.Body, Art.Ink, TextAnchor.MiddleRight);
            Ui.Place((RectTransform)_progressText.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, 0), new Vector2(200, 44));
            var track = Ui.InkPanel("Track", _progress, Art.Track);
            var trackRoot = Ui.RootOf(track);
            trackRoot.anchorMin = new Vector2(0, 0); trackRoot.anchorMax = new Vector2(1, 0);
            trackRoot.pivot = new Vector2(0.5f, 0); trackRoot.sizeDelta = new Vector2(0, 34); trackRoot.anchoredPosition = new Vector2(0, 10);
            var fillRt = UiFactory.Rect("Fill", track.transform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            _progressFill = fillRt.gameObject.AddComponent<Image>();
            _progressFill.sprite = UiFactory.Rounded;
            _progressFill.type = Image.Type.Sliced;
            _progressFill.color = Art.Red;
            _progressFill.raycastTarget = false;

            // Boosters
            _boosterColumn = UiFactory.Rect("Boosters", _safe, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            foreach (var (type, icon, name) in new[] { (BoosterType.Snip, "icon_snip", "Snip"), (BoosterType.Peek, "icon_peek", "Peek"), (BoosterType.Mend, "icon_mend", "Mend") })
            {
                var t = type;
                var b = Ui.InkButton(name, _boosterColumn, Art.Panel, () => BoosterPressed?.Invoke(t));
                var fill = b.transform.Find("Fill");
                Ui.Icon(icon, fill, Art.Ink, 84, new Vector2(0, 22));
                var text = Ui.Text("Name", fill, name, 32, Art.Ink);
                Ui.Place((RectTransform)text.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(220, 44));
                _boosters[type] = b;
                _boosterRoots[type] = (RectTransform)b.transform;
                _badges[type] = Ui.Badge(b.transform);
            }
            Layout();
        }

        private void Update()
        {
            if (_laidOutFor.x != Screen.width || _laidOutFor.y != Screen.height || _laidOutSafe != ScreenInfo.SafeArea) Layout();
        }

        /// <summary>Lays the HUD out for the screen's current shape. Called on build and whenever the screen changes.</summary>
        public void Layout()
        {
            if (_safe == null) return;
            _laidOutFor = new Vector2Int(Screen.width, Screen.height);
            var safe = _laidOutSafe = ScreenInfo.SafeArea;
            _canvas.GetComponent<OrientationScaler>().Apply();
            _safe.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safe.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
            Landscape = ScreenInfo.Landscape;
            if (Landscape) LayoutLandscape(); else LayoutPortrait();
            Canvas.ForceUpdateCanvases();
            LayoutChanged?.Invoke();
        }

        public event Action LayoutChanged;

        private void LayoutPortrait()
        {
            Canvas.ForceUpdateCanvases();
            float W = _safe.rect.width;
            const float m = 28, top = 24;
            float cw = Mathf.Min(W - 2 * m, 1000);
            float heartsW = 240, pauseW = 130;
            float pillW = Mathf.Clamp(W - 2 * m - pauseW - heartsW - 48, 240, 380);
            Ui.Place(_pause, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -top), new Vector2(pauseW, 130));
            Ui.Place(_levelPill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((pauseW - heartsW) * 0.25f, -top), new Vector2(pillW, 130));
            Ui.Place(_hearts, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m, -top - 10), new Vector2(heartsW, 110));
            float y = top + 130 + 30;
            if (_bannerShown)
            {
                Ui.Place(_banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -y), new Vector2(cw, 180));
                LayoutBannerContent(cw, 180);
                y += 180 + 24;
            }
            // Bottom: boosters, and "Ropes freed" above them.
            const float bh = 190, bottomPad = 34;
            float gap = 28, bw = Mathf.Min(290, (cw - 2 * gap) / 3);
            Ui.Place(_boosterColumn, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottomPad), new Vector2(cw, bh + 10));
            int i = 0;
            foreach (var rt in _boosterRoots.Values)
                Ui.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i++ - 1) * (bw + gap), 0), new Vector2(bw, bh));
            Ui.Place(_progress, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottomPad + bh + 36), new Vector2(cw, 96));
            float bottom = bottomPad + bh + 36 + 96 + 14;

            _boardArea.anchorMin = Vector2.zero;
            _boardArea.anchorMax = Vector2.one;
            _boardArea.offsetMin = new Vector2(10, bottom);
            _boardArea.offsetMax = new Vector2(-10, -y + 10);
        }

        private void LayoutLandscape()
        {
            Canvas.ForceUpdateCanvases();
            float W = _safe.rect.width;
            const float m = 30;
            float colW = Mathf.Clamp(W * 0.25f, 300, 420), rightW = Mathf.Clamp(W * 0.17f, 230, 300);
            float pillW = colW - 20;
            Ui.Place(_pause, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m), new Vector2(120, 120));
            Ui.Place(_levelPill, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m - 150), new Vector2(pillW, 130));
            Ui.Place(_hearts, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m - 310), new Vector2(240, 110));
            if (_bannerShown)
            {
                Ui.Place(_banner, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m - 460), new Vector2(pillW, 300));
                LayoutBannerContent(pillW, 300);
            }
            Ui.Place(_progress, new Vector2(0, 0), new Vector2(0, 0), new Vector2(m, m), new Vector2(pillW, 96));

            float bw = rightW - 50;
            Ui.Place(_boosterColumn, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-m, 0), new Vector2(bw, 660));
            int i = 0;
            foreach (var rt in _boosterRoots.Values)
                Ui.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, (1 - i++) * 220), new Vector2(bw, 190));

            _boardArea.anchorMin = Vector2.zero;
            _boardArea.anchorMax = Vector2.one;
            _boardArea.offsetMin = new Vector2(m + colW, 16);
            _boardArea.offsetMax = new Vector2(-(m + rightW), -16);
        }

        private void LayoutBannerContent(float w, float h)
        {
            bool tall = h > 200;
            var kamo = (RectTransform)_kamo.transform;
            var title = (RectTransform)_bannerTitle.transform;
            var body = (RectTransform)_bannerBody.transform;
            if (!tall)
            {
                Ui.Place(kamo, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(124, 124));
                Ui.Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -16), new Vector2(w - 180, 56));
                Ui.Place(body, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -74), new Vector2(w - 180, 86));
                _bannerTitle.alignment = TypeScale.Align(TextAnchor.MiddleLeft);
                _bannerBody.alignment = TypeScale.Align(TextAnchor.UpperLeft);
            }
            else
            {
                // Narrow column (landscape): a small Kamo beside the title, the text below across the full width.
                Ui.Place(kamo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(92, 92));
                Ui.Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -12), new Vector2(w - 128, 92));
                Ui.Place(body, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -116), new Vector2(w - 44, h - 130));
                _bannerTitle.alignment = TypeScale.Align(TextAnchor.MiddleLeft);
                _bannerBody.alignment = TypeScale.Align(TextAnchor.UpperLeft);
            }
        }

        /// <summary>The space the board may use, in screen pixels.</summary>
        public Rect BoardRect
        {
            get
            {
                var corners = new Vector3[4];
                _boardArea.GetWorldCorners(corners);
                return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }
        }

        public void SetLevel(int level, string port, bool hard)
        {
            _levelText.text = hard ? $"LEVEL {level} ★" : $"LEVEL {level}";
            _levelText.color = hard ? Art.Red : Art.Ink;
            _portText.text = port;
        }

        public void SetHearts(int hearts)
        {
            for (int i = 0; i < _heartIcons.Count; i++)
            {
                bool full = i < hearts;
                var tex = Resources.Load<Texture2D>(full ? "UI/icon_heart" : "UI/icon_heart_empty");
                if (tex) _heartIcons[i].sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                _heartIcons[i].color = full ? Art.Red : Art.Track;
            }
        }

        public void SetProgress(int freed, int total)
        {
            _progressText.text = $"{freed} / {total}";
            var rt = (RectTransform)_progressFill.transform;
            float f = total > 0 ? (float)freed / total : 0;
            rt.anchorMax = new Vector2(Mathf.Max(0.04f, f), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Booster counts; at zero the badge shows the coin price instead. Boosters not yet introduced are hidden.</summary>
        public void SetBooster(BoosterType t, int count, bool visible)
        {
            _boosterRoots[t].gameObject.SetActive(visible);
            _badges[t].text = count > 0 ? count.ToString() : "+";
        }

        public RectTransform BoosterRect(BoosterType t) => _boosterRoots[t];

        public void ShowBanner(string title, string body, string kamo = "kamo_happy")
        {
            _bannerTitle.text = title;
            _bannerBody.text = body;
            var tex = Resources.Load<Texture2D>("UI/" + Cosmetics.Resolve(kamo));
            if (tex) _kamo.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            bool was = _bannerShown;
            _bannerShown = true;
            _banner.gameObject.SetActive(true);
            if (!was) Layout();
        }

        public void HideBanner()
        {
            if (!_bannerShown) return;
            _bannerShown = false;
            _banner.gameObject.SetActive(false);
            Layout();
        }

        public Transform CanvasRoot => _safe;
        public Canvas Canvas => _canvas;
    }
}
