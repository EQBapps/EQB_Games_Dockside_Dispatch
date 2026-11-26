using System;
using KnotLoose.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The home screen (GDD: "Screens", the harbour map): the harbour view behind, the logo, coins, the current port's
    /// card (levels and knots learned there), Play with the level number, the daily knot with its streak, and the Knot
    /// Log. The player is never more than one tap from the next level.
    /// Portrait: everything stacked under the logo. Landscape: the logo on the left, a column of cards on the right.
    /// </summary>
    public class HarbourScreen : MonoBehaviour
    {
        private KnotStage _stage;
        private Action _onPlay, _onDaily, _onLog, _onSettings, _onShop;
        private RectTransform _logo, _coins, _settings, _shop, _port, _play, _daily, _log;

        public static HarbourScreen Open(Camera cam, Action onPlay, Action onDaily, Action onLog, Action onSettings, Action onShop)
        {
            var stage = KnotStage.Create("Harbour", cam, harbour: true);
            var screen = stage.gameObject.AddComponent<HarbourScreen>();
            screen._stage = stage;
            screen._onPlay = onPlay;
            screen._onDaily = onDaily;
            screen._onLog = onLog;
            screen._onSettings = onSettings;
            screen._onShop = onShop;
            screen.Build();
            return screen;
        }

        /// <summary>The knots the player has learned that have a lesson (the daily knot is one of these).</summary>
        public static System.Collections.Generic.List<KnotDef> LearnedKnots()
        {
            var list = new System.Collections.Generic.List<KnotDef>();
            for (int k = 0; k < Curriculum.Knots; k++)
            {
                var def = KnotLibrary.Get(k);
                if (def != null && SaveData.KnotLearned(k)) list.Add(def);
            }
            return list;
        }

        /// <summary>Today's daily knot: one of the learned knots, the same all day. Null before the first knot is learned.</summary>
        public static KnotDef DailyKnot()
        {
            var learned = LearnedKnots();
            return learned.Count == 0 ? null : learned[SaveData.Today % learned.Count];
        }

        private void Build()
        {
            var safe = _stage.Safe;
            int level = SaveData.Level;
            int chapter = Curriculum.Chapter(level);

            var logo = Ui.Icon("logo_knotloose", safe, Color.white, 100);
            _logo = (RectTransform)logo.transform;

            // Coins
            var coins = Ui.InkPanel("Coins", safe, Art.Panel);
            _coins = Ui.RootOf(coins);
            var ci = Ui.Icon("icon_coin", coins.transform, Art.Gold, 64);
            ((RectTransform)ci.transform).anchorMin = ((RectTransform)ci.transform).anchorMax = new Vector2(0, 0.5f);
            ((RectTransform)ci.transform).anchoredPosition = new Vector2(50, 0);
            var ct = Ui.Text("Count", coins.transform, SaveData.Coins.ToString("N0"), 44, Art.Ink, TextAnchor.MiddleRight);
            ((RectTransform)ct.transform).anchorMin = Vector2.zero; ((RectTransform)ct.transform).anchorMax = Vector2.one;
            ((RectTransform)ct.transform).offsetMin = new Vector2(90, 0); ((RectTransform)ct.transform).offsetMax = new Vector2(-24, 0);

            // Settings
            var set = Ui.InkButton("Settings", safe, Art.Panel, () => _onSettings?.Invoke());
            _settings = (RectTransform)set.transform;
            Ui.Text("Label", _settings.Find("Fill"), "Settings", 34, Art.Ink);

            // Shop
            var shop = Ui.InkButton("Shop", safe, Art.Gold, () => { Close(); _onShop?.Invoke(); });
            _shop = (RectTransform)shop.transform;
            Ui.Text("Label", _shop.Find("Fill"), "Shop", 36, Art.Ink);

            // The current port's card.
            var port = Ui.InkPanel("Port", safe, Art.Panel);
            _port = Ui.RootOf(port);
            int first = chapter * Curriculum.ChapterLength + 1;
            int inPort = Mathf.Clamp(level - first, 0, Curriculum.ChapterLength);
            var title = Ui.Text("Title", port.transform, Curriculum.Ports[chapter].ToUpperInvariant(), 48, Art.Red);
            Stretch(title, new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -84), new Vector2(-28, -14));
            var sub = Ui.Text("Sub", port.transform, $"Port {chapter + 1} of {Curriculum.Ports.Length}   ·   {inPort} of {Curriculum.ChapterLength} levels cleared", 30, Art.SubText);
            Stretch(sub, new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -132), new Vector2(-28, -86));
            var track = Ui.InkPanel("Track", port.transform, Art.Track);
            var tr = Ui.RootOf(track);
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1);
            tr.offsetMin = new Vector2(36, -178); tr.offsetMax = new Vector2(-36, -148);
            var fill = UiFactory.Rect("Fill", track.transform, Vector2.zero, new Vector2(Mathf.Max(0.04f, inPort / (float)Curriculum.ChapterLength), 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            var fi = fill.gameObject.AddComponent<Image>();
            fi.sprite = UiFactory.Rounded; fi.type = Image.Type.Sliced; fi.color = Art.Red; fi.raycastTarget = false;
            // The port's six knots: gold once learned.
            int learnedHere = 0;
            for (int i = 0; i < 6; i++) if (SaveData.KnotLearned(chapter * 6 + i)) learnedHere++;
            var knots = Ui.Text("Knots", port.transform, $"Knots learned here: {learnedHere} of 6", 30, Art.SubText, TextAnchor.MiddleLeft);
            Stretch(knots, new Vector2(0, 0), new Vector2(1, 0), new Vector2(36, 16), new Vector2(-330, 66));
            for (int i = 0; i < 6; i++)
            {
                bool got = SaveData.KnotLearned(chapter * 6 + i);
                var dot = UiFactory.Rect("Knot" + i, port.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-300 + i * 48, 41), new Vector2(40, 40));
                var di = dot.gameObject.AddComponent<Image>();
                di.sprite = UiFactory.Disc; di.color = Art.Ink; di.raycastTarget = false;
                var inner = UiFactory.Rect("Fill", dot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UiFactory.Stretch(inner, 5);
                var ii = inner.gameObject.AddComponent<Image>();
                ii.sprite = UiFactory.Disc; ii.color = got ? Art.Gold : Art.Track; ii.raycastTarget = false;
            }

            // Play
            var play = Ui.InkButton("Play", safe, Art.Red, () => { Close(); _onPlay?.Invoke(); });
            _play = (RectTransform)play.transform;
            var pf = _play.Find("Fill");
            var pi = Ui.Icon("icon_play", pf, Color.white, 76);
            ((RectTransform)pi.transform).anchorMin = ((RectTransform)pi.transform).anchorMax = new Vector2(0, 0.5f);
            ((RectTransform)pi.transform).anchoredPosition = new Vector2(80, 0);
            var pt = Ui.Text("Label", pf, "PLAY", 64, Color.white);
            Stretch(pt, new Vector2(0, 0.42f), new Vector2(1, 1), new Vector2(120, 0), new Vector2(-30, -6));
            var pl = Ui.Text("Level", pf, $"Level {level}", 34, Color.white);
            Stretch(pl, new Vector2(0, 0), new Vector2(1, 0.46f), new Vector2(120, 8), new Vector2(-30, 0));

            // Daily knot
            var daily = DailyKnot();
            bool doneToday = SaveData.DailyDay == SaveData.Today;
            int streak = SaveData.LiveStreak;
            var db = Ui.InkButton("Daily", safe, daily != null && !doneToday ? Art.Blue : Art.Panel, () =>
            {
                if (DailyKnot() == null || SaveData.DailyDay == SaveData.Today) { Sfx.Play("blocked", 0.4f); StartCoroutine(Tween.Shake(_daily, 10f, 0.3f)); return; }
                Close();
                _onDaily?.Invoke();
            });
            _daily = (RectTransform)db.transform;
            bool lit = daily != null && !doneToday;
            var dt = Ui.Text("Label", _daily.Find("Fill"), "Daily knot", 42, lit ? Color.white : Art.Ink);
            Stretch(dt, new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(20, 0), new Vector2(-20, -8));
            string dailyLine = daily == null ? "Learn a knot first" : doneToday ? $"Done today   ·   {streak}-day streak"
                : streak > 0 ? $"+{Monetization.DailyReward(streak + 1)} coins   ·   day {streak + 1}" : $"+{Monetization.DailyReward(1)} coins";
            var ds = Ui.Text("Sub", _daily.Find("Fill"), dailyLine, 28, lit ? Color.white : Art.SubText);
            Stretch(ds, new Vector2(0, 0), new Vector2(1, 0.48f), new Vector2(20, 10), new Vector2(-20, 0));

            // Knot Log
            var lb = Ui.InkButton("KnotLog", safe, Art.Panel, () => { Close(); _onLog?.Invoke(); });
            _log = (RectTransform)lb.transform;
            var lt = Ui.Text("Label", _log.Find("Fill"), "Knot Log", 42, Art.Ink);
            Stretch(lt, new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(20, 0), new Vector2(-20, -8));
            var ls = Ui.Text("Sub", _log.Find("Fill"), $"{SaveData.KnotsLearned()} of {Curriculum.Knots} knots", 28, Art.SubText);
            Stretch(ls, new Vector2(0, 0), new Vector2(1, 0.48f), new Vector2(20, 10), new Vector2(-20, 0));

            _stage.LayoutChanged += Layout;
            Layout();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_play.gameObject);
            StartCoroutine(Ui.PopIn(_play));
            Analytics.Event("home_open", ("level", level), ("knots", SaveData.KnotsLearned()), ("streak", streak));
        }

        private static void Stretch(Component c, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private void Layout()
        {
            Canvas.ForceUpdateCanvases();
            var safe = _stage.Safe.rect;
            float W = safe.width, H = safe.height;
            const float m = 28;
            Ui.Place(_settings, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m), new Vector2(220, 100));
            Ui.Place(_shop, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m + 240, -m), new Vector2(180, 100));
            Ui.Place(_coins, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m, -m), new Vector2(250, 100));
            if (!_stage.Landscape)
            {
                float cw = Mathf.Min(W - 2 * m, 960);
                float bottom = m + 20;
                Ui.Place(_daily, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-(cw * 0.25f + 10), bottom), new Vector2(cw * 0.5f - 20, 150));
                Ui.Place(_log, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(cw * 0.25f + 10, bottom), new Vector2(cw * 0.5f - 20, 150));
                Ui.Place(_play, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + 150 + 40), new Vector2(cw, 190));
                Ui.Place(_port, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + 150 + 40 + 190 + 44), new Vector2(cw, 260));
                float logoTop = m + 120, logoBottom = bottom + 150 + 40 + 190 + 44 + 260 + 30;
                float lh = Mathf.Min(H - logoTop - logoBottom, 560);
                Ui.Place(_logo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -logoTop), new Vector2(lh * 1.21f, lh));
                _stage.FitCover(new Vector2(0f, 0.5f), 22f);
            }
            else
            {
                float colW = Mathf.Clamp(W * 0.42f, 640, 860);
                float x = W - m - colW;
                Ui.Place(_port, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130)), new Vector2(colW, 260));
                Ui.Place(_play, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130 + 260 + 40)), new Vector2(colW, 180));
                Ui.Place(_daily, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130 + 260 + 40 + 180 + 36)), new Vector2(colW * 0.5f - 12, 150));
                Ui.Place(_log, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + colW * 0.5f + 12, -(m + 130 + 260 + 40 + 180 + 36)), new Vector2(colW * 0.5f - 12, 150));
                float lw = Mathf.Min(x - 2 * m, (H - 160) * 1.21f);
                Ui.Place(_logo, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(m + (x - 2 * m - lw) * 0.5f, 20), new Vector2(lw, lw / 1.21f));
                _stage.FitCover(new Vector2(0f, 1.5f), 13f);
            }
        }

        private void Update()
        {
            if (NavInput.Back) _onSettings?.Invoke();
        }

        private bool _closed;

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            Destroy(gameObject);
        }
    }
}
