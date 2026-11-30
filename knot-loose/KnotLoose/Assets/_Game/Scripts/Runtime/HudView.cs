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
        private CanvasGroup _group;
        private RectTransform _pause, _levelPill, _hearts, _banner, _progress, _boosterColumn;
        private TMP_Text _levelText, _portText, _progressText, _bannerTitle, _bannerBody;
        private Image _progressFill, _kamo, _sticker, _stickerDisc, _stickerIcon;
        private RectTransform _bubble, _tail, _kamoHolder, _stickerHolder;
        private KamoSpot _spot;
        private string _shownKey;                 // what the banner shows now (title, body, pose, sticker): a change pops Kamo in
        private Coroutine _sayRoutine;
        private bool _floating;                   // a one-off message shown over the board without changing the layout
        private bool _floatLow;                   // ...shown low (above "Ropes freed"), clear of what it points at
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
            _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            _safe = UiFactory.Rect("Safe", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _boardArea = UiFactory.Rect("BoardArea", _safe, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Pause
            var pause = Ui.InkButton("Pause", _safe, Art.Panel, () => Paused?.Invoke());
            pause.navigation = new Navigation { mode = Navigation.Mode.None };   // the remote's Back pauses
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

            // Kamo's bubble (the tutorials): Kamo, who pops in and bobs, beside a speech bubble whose tail points at him,
            // and a sticker (Kamo's "emoji") on the bubble's corner that pops in and wobbles.
            _banner = UiFactory.Rect("Banner", _safe, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _tail = Ui.RootOf(Ui.InkPanel("Tail", _banner, Art.Panel, 0.4f));
            _tail.localRotation = Quaternion.Euler(0, 0, 45);
            var bubble = Ui.InkPanel("Bubble", _banner, Art.Panel);
            _bubble = Ui.RootOf(bubble);
            _kamoHolder = UiFactory.Rect("Kamo", _banner, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            _kamo = Ui.Icon("kamo_happy", _kamoHolder, Color.white, 128);
            UiFactory.Stretch((RectTransform)_kamo.transform);
            _kamo.gameObject.AddComponent<Bob>().Set(5f, 2f, 1.9f);
            _bannerTitle = Ui.Text("Title", bubble.transform, "", TypeScale.Heading, Art.Red, TextAnchor.LowerLeft);
            _bannerTitle.fontSizeMin = TypeScale.Body;
            _bannerBody = Ui.Text("Body", bubble.transform, "", TypeScale.Body, Art.Ink, TextAnchor.UpperLeft, false);
            _bannerBody.fontSizeMin = TypeScale.Caption - 2;
            _stickerHolder = UiFactory.Rect("Sticker", _banner, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));
            var stickerRoot = UiFactory.Rect("Wobble", _stickerHolder, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            stickerRoot.gameObject.AddComponent<Bob>().Set(4f, 8f, 1.6f);
            _sticker = Ui.Icon("stk_sparkle", stickerRoot, Color.white, 104);
            UiFactory.Stretch((RectTransform)_sticker.transform);
            // A booster's own icon as a sticker: on a white disc with an ink rim.
            var discRim = Ui.Icon("ring", stickerRoot, Art.Ink, 100);
            discRim.sprite = UiFactory.Disc;
            _stickerDisc = discRim;
            var discFill = Ui.Icon("ring", discRim.transform, Color.white, 86);
            discFill.sprite = UiFactory.Disc;
            _stickerIcon = Ui.Icon("icon_peek", discRim.transform, Art.Ink, 60);
            _banner.gameObject.SetActive(false);
            _spot = KamoSpot.Create(_canvas);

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
                // The remote reaches the boosters from the board (GameController.HandleNav moves between them), so
                // Unity's automatic navigation leaves them alone.
                b.navigation = new Navigation { mode = Navigation.Mode.None };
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
            if (_bannerShown || _floating) PlaceBanner();
            if (_bannerShown) y += BannerH + 24;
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
            if (_bannerShown || _floating) PlaceBanner();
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

        private const float BannerH = 210, BannerLandH = 360;

        /// <summary>Puts Kamo's bubble in its slot: under the top bar (portrait), or in the left column (landscape).</summary>
        private void PlaceBanner()
        {
            float W = _safe.rect.width;
            if (!Landscape)
            {
                const float m = 28, top = 24;
                float cw = Mathf.Min(W - 2 * m, 1000);
                if (_floating && _floatLow && !_bannerShown)
                    Ui.Place(_banner, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34 + 190 + 36 + 96 + 24), new Vector2(cw, BannerH));
                else
                    Ui.Place(_banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -(top + 130 + 30)), new Vector2(cw, BannerH));
                LayoutBannerContent(cw, BannerH);
            }
            else
            {
                // Between the hearts and "Ropes freed", as tall as that space allows (a TV keeps its edges clear).
                const float m = 30, top = m + 440;
                float colW = Mathf.Clamp(W * 0.25f, 300, 420), pillW = colW - 20;
                float h = Mathf.Clamp(_safe.rect.height - top - (m + 96 + 24), 220, BannerLandH);
                Ui.Place(_banner, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -top), new Vector2(pillW, h));
                LayoutBannerContent(pillW, h);
            }
        }

        private void LayoutBannerContent(float w, float h)
        {
            bool tall = Landscape;
            var title = (RectTransform)_bannerTitle.transform;
            var body = (RectTransform)_bannerBody.transform;
            _bannerTitle.alignment = TypeScale.Align(TextAnchor.MiddleLeft);
            _bannerBody.alignment = TypeScale.Align(TextAnchor.UpperLeft);
            if (!tall)
            {
                // Kamo stands at the left, his feet on the bubble's bottom line; the bubble's tail points at him.
                const float kamoW = 190, pad = 26;
                Ui.Place(_kamoHolder, new Vector2(0, 0), new Vector2(0.5f, 0f), new Vector2(kamoW * 0.5f - 6, -8), new Vector2(kamoW, kamoW));
                float bx = kamoW - 4;
                Ui.Place(_bubble, new Vector2(0, 0), new Vector2(0, 0), new Vector2(bx, 0), new Vector2(w - bx, h));
                _tail.gameObject.SetActive(true);
                Ui.Place(_tail, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(bx + 4, h * 0.42f), new Vector2(40, 40));
                Ui.Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad, -14), new Vector2(w - bx - pad - 96, 58));
                Ui.Place(body, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad, -74), new Vector2(w - bx - pad * 2, h - 86));
                Ui.Place(_stickerHolder, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-48, -26), new Vector2(104, 104));
            }
            else
            {
                // Narrow column (landscape): the bubble fills the slot; Kamo at its top left with the title beside him,
                // the text below across the bubble; the sticker on the top-right corner.
                const float kamoW = 118, pad = 22;
                Ui.Place(_bubble, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(w, h));
                _tail.gameObject.SetActive(false);
                Ui.Place(_kamoHolder, new Vector2(0, 1), new Vector2(0.5f, 0f), new Vector2(kamoW * 0.5f + 6, -kamoW - 6), new Vector2(kamoW, kamoW));
                Ui.Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(kamoW + 10, -14), new Vector2(w - kamoW - 10 - 44, kamoW - 8));
                Ui.Place(body, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad, -kamoW - 14), new Vector2(w - pad * 2, h - kamoW - 26));
                Ui.Place(_stickerHolder, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -10), new Vector2(84, 84));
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

        /// <summary>True for one of the booster buttons.</summary>
        public bool IsBooster(GameObject g) => g != null && g.transform.IsChildOf(_boosterColumn);

        /// <summary>The boosters on show, in order (left to right in portrait, top to bottom in landscape).</summary>
        public List<(BoosterType type, Button button)> VisibleBoosters()
        {
            var list = new List<(BoosterType, Button)>();
            foreach (var t in new[] { BoosterType.Snip, BoosterType.Peek, BoosterType.Mend })
                if (_boosterRoots[t].gameObject.activeInHierarchy) list.Add((t, _boosters[t]));
            return list;
        }

        /// <summary>
        /// Shows or hides the HUD (hidden while a knot screen or the harbour is open). Hidden, its buttons can't be
        /// pressed or selected either, so a remote's focus can never land on one the player can't see.
        /// </summary>
        public void SetShown(bool on)
        {
            _canvas.enabled = on;
            _group.interactable = on;
            _group.blocksRaycasts = on;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (!on && es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.transform.IsChildOf(_canvas.transform))
                es.SetSelectedGameObject(null);
        }

        /// <summary>
        /// Kamo's bubble for the level (it stays while the level lasts, and the board fits below it).
        /// <paramref name="kamo"/>: his pose (kamo_happy, kamo_thinking, kamo_point, kamo_cheer, kamo_oops; the player's
        /// outfit is applied). <paramref name="sticker"/>: a sticker (stk_*) or a booster icon (icon_*), or none.
        /// </summary>
        public void ShowBanner(string title, string body, string kamo = "kamo_happy", string sticker = null)
        {
            StopSay();
            bool was = _bannerShown;
            _bannerShown = true;
            Fill(title, body, kamo, sticker);
            if (!was) { Layout(); Sfx.Kamo(kamo); }
        }

        public void HideBanner()
        {
            StopSay();
            if (!_bannerShown) return;
            _bannerShown = false;
            _banner.gameObject.SetActive(false);
            _shownKey = null;
            Layout();
        }

        /// <summary>
        /// A one-off line from Kamo (a reaction, a tip), for <paramref name="seconds"/>: in the level's bubble if there is
        /// one (the level's own words come back after), otherwise floating in the bubble's place over the board, so the
        /// board doesn't move (<paramref name="low"/>: on a phone, low over the board instead, clear of a spotlight near the top).
        /// </summary>
        public void Say(string title, string body, string kamo, string sticker, float seconds = 4.5f, bool low = false)
        {
            StopSay();
            _floatLow = low;
            var restore = _bannerShown ? (_bannerTitle.text, _bannerBody.text, _pose, _stickerName) : default;
            bool hadBanner = _bannerShown;
            if (!hadBanner) { _floating = true; PlaceBanner(); }
            Fill(title, body, kamo, sticker);
            Sfx.Kamo(kamo);
            _sayRoutine = StartCoroutine(SayFor(seconds, hadBanner, restore));
        }

        private System.Collections.IEnumerator SayFor(float seconds, bool hadBanner, (string title, string body, string pose, string sticker) restore)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _sayRoutine = null;
            if (hadBanner && _bannerShown) Fill(restore.title, restore.body, restore.pose, restore.sticker);
            else if (_floating) { _floating = false; _banner.gameObject.SetActive(false); _shownKey = null; }
        }

        private void StopSay()
        {
            if (_sayRoutine != null) { StopCoroutine(_sayRoutine); _sayRoutine = null; }
            if (_floating && !_bannerShown) { _banner.gameObject.SetActive(false); _shownKey = null; }
            _floating = false;
        }

        private string _pose = "kamo_happy", _stickerName;

        private void Fill(string title, string body, string kamo, string sticker)
        {
            _bannerTitle.text = title;
            _bannerBody.text = body;
            _pose = kamo;
            _stickerName = sticker;
            var tex = Resources.Load<Texture2D>("UI/" + Cosmetics.Resolve(kamo));
            if (tex) _kamo.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            bool icon = sticker != null && sticker.StartsWith("icon_");
            _stickerHolder.gameObject.SetActive(sticker != null);
            _sticker.gameObject.SetActive(sticker != null && !icon);
            _stickerDisc.gameObject.SetActive(icon);
            if (sticker != null)
            {
                var st = Resources.Load<Texture2D>("UI/" + sticker);
                if (st)
                {
                    var sp = Sprite.Create(st, new Rect(0, 0, st.width, st.height), new Vector2(0.5f, 0.5f), 100f);
                    if (icon) _stickerIcon.sprite = sp; else _sticker.sprite = sp;
                }
            }
            _banner.gameObject.SetActive(true);
            string key = title + "|" + body + "|" + kamo + "|" + sticker;
            if (key != _shownKey && isActiveAndEnabled) StartCoroutine(PopIn());
            _shownKey = key;
        }

        /// <summary>Kamo springs up into place, then the sticker pops on with a twist.</summary>
        private System.Collections.IEnumerator PopIn()
        {
            if (MotionPrefs.Reduced) { _kamoHolder.localScale = Vector3.one; _stickerHolder.localScale = Vector3.one; yield break; }
            _stickerHolder.localScale = Vector3.zero;
            yield return Tween.Run(0.32f, e => { if (_kamoHolder) _kamoHolder.localScale = Vector3.one * Mathf.LerpUnclamped(0.55f, 1f, e); }, Tween.EaseOutBack);
            yield return Tween.Run(0.28f, e =>
            {
                if (!_stickerHolder) return;
                _stickerHolder.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, e);
                _stickerHolder.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(-35f, 0f, e));
            }, Tween.EaseOutBack);
        }

        /// <summary>True while a one-off line from Kamo is showing.</summary>
        public bool Saying => _sayRoutine != null;

        /// <summary>Kamo's spotlight over the board (see <see cref="KamoSpot"/>).</summary>
        public KamoSpot Spot => _spot;

        public Transform CanvasRoot => _safe;
        public Canvas Canvas => _canvas;
    }

    /// <summary>A gentle idle motion: bobbing up and down and rocking a little (still with Reduce Motion).</summary>
    public class Bob : MonoBehaviour
    {
        private float _height, _angle, _period, _phase;

        public void Set(float height, float angle, float period)
        {
            _height = height; _angle = angle; _period = period;
            _phase = UnityEngine.Random.value * 6.28f;
        }

        private void Update()
        {
            var rt = (RectTransform)transform;
            if (MotionPrefs.Reduced || _period <= 0f) { rt.anchoredPosition = Vector2.zero; transform.localRotation = Quaternion.identity; return; }
            float t = Time.unscaledTime * Mathf.PI * 2f / _period + _phase;
            rt.anchoredPosition = new Vector2(0f, _height * Mathf.Sin(t));
            transform.localRotation = Quaternion.Euler(0, 0, _angle * Mathf.Sin(t * 0.5f));
        }
    }
}
