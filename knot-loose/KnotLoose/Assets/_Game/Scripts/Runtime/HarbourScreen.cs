using System;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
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
        private RectTransform _logo, _coins, _settings, _shop, _port, _play, _daily, _log, _keys;

        public static HarbourScreen Open(Camera cam, Action onPlay, Action onDaily, Action onLog, Action onSettings, Action onShop)
        {
            Music.Port(Curriculum.Chapter(SaveData.Level));
            var stage = KnotStage.Create("Harbour", cam, harbour: true, port: Curriculum.Chapter(SaveData.Level));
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

            // Top bar: settings (an icon), the shop (icon and word), coins.
            var set = Ui.InkButton("Settings", safe, Art.Panel, () => _onSettings?.Invoke());
            _settings = (RectTransform)set.transform;
            Ui.Icon("icon_gear", _settings.Find("Fill"), Art.Ink, 60);

            var shop = Ui.InkButton("Shop", safe, Art.Gold, () => { Close(); _onShop?.Invoke(); });
            _shop = (RectTransform)shop.transform;
            var sf = _shop.Find("Fill");
            var si = Ui.Icon("icon_shop", sf, Art.Ink, 52);
            Pin(si, new Vector2(0, 0.5f), new Vector2(48, 2));
            var st = Ui.Text("Label", sf, "Shop", TypeScale.Body, Art.Ink, TextAnchor.MiddleLeft);
            Stretch(st, Vector2.zero, Vector2.one, new Vector2(86, 0), new Vector2(-16, 0));

            var coins = Ui.InkPanel("Coins", safe, Art.Panel);
            _coins = Ui.RootOf(coins);
            var ci = Ui.Icon("icon_coin", coins.transform, Art.Gold, 58);
            Pin(ci, new Vector2(0, 0.5f), new Vector2(48, 0));
            var ct = Ui.Text("Count", coins.transform, SaveData.Coins.ToString("N0"), TypeScale.Heading, Art.Ink, TextAnchor.MiddleRight);
            Stretch(ct, Vector2.zero, Vector2.one, new Vector2(88, 0), new Vector2(-28, 0));

            // The current port's card: a tag, the port's name and how far along it the player is, then the knots learned.
            var port = Ui.InkPanel("Port", safe, Art.Panel);
            _port = Ui.RootOf(port);
            int first = chapter * Curriculum.ChapterLength + 1;
            int inPort = Mathf.Clamp(level - first, 0, Curriculum.ChapterLength);
            const float pad = 32;
            string sub = ColorUtility.ToHtmlStringRGB(Art.SubText), ink = ColorUtility.ToHtmlStringRGB(Art.Ink);
            var tag = Ui.Text("Tag", port.transform, $"PORT {chapter + 1} OF {Curriculum.Ports.Length}", TypeScale.Overline, Art.SubText, TextAnchor.MiddleLeft);
            Stretch(tag, new Vector2(0, 1), new Vector2(1, 1), new Vector2(pad, -60), new Vector2(-pad, -24));
            var title = Ui.Text("Title", port.transform, Curriculum.Ports[chapter].ToUpperInvariant(), TypeScale.Title, Art.Red, TextAnchor.MiddleLeft);
            Stretch(title, new Vector2(0, 1), new Vector2(1, 1), new Vector2(pad, -126), new Vector2(-200, -56));
            var count = Ui.Text("Levels", port.transform, $"{inPort}<size=70%><color=#{sub}> / {Curriculum.ChapterLength}</color></size>",
                                TypeScale.Heading, Art.Ink, TextAnchor.LowerRight);
            Stretch(count, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-200, -104), new Vector2(-pad, -40));
            var lv = Ui.Text("LevelsLabel", port.transform, "LEVELS", TypeScale.Overline, Art.SubText, TextAnchor.UpperRight);
            Stretch(lv, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-200, -134), new Vector2(-pad, -104));
            var track = Ui.InkPanel("Track", port.transform, Art.Track);
            var tr = Ui.RootOf(track);
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1);
            tr.offsetMin = new Vector2(pad, -180); tr.offsetMax = new Vector2(-pad, -152);
            var fill = UiFactory.Rect("Fill", track.transform, Vector2.zero, new Vector2(Mathf.Max(0.04f, inPort / (float)Curriculum.ChapterLength), 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            var fi = fill.gameObject.AddComponent<Image>();
            fi.sprite = UiFactory.Rounded; fi.type = Image.Type.Sliced; fi.color = Art.Red; fi.raycastTarget = false;
            // The port's six knots: gold once learned.
            int learnedHere = 0;
            for (int i = 0; i < 6; i++) if (SaveData.KnotLearned(chapter * 6 + i)) learnedHere++;
            var knots = Ui.Text("Knots", port.transform, $"KNOTS LEARNED  <color=#{ink}>{learnedHere} / 6</color>", TypeScale.Overline, Art.SubText, TextAnchor.MiddleLeft);
            Stretch(knots, new Vector2(0, 0), new Vector2(1, 0), new Vector2(pad, 18), new Vector2(-330, 62));
            for (int i = 0; i < 6; i++)
            {
                bool got = SaveData.KnotLearned(chapter * 6 + i);
                var dot = UiFactory.Rect("Knot" + i, port.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-pad - 18 - (5 - i) * 46, 40), new Vector2(36, 36));
                var di = dot.gameObject.AddComponent<Image>();
                di.sprite = UiFactory.Disc; di.color = Art.Ink; di.raycastTarget = false;
                var inner = UiFactory.Rect("Fill", dot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UiFactory.Stretch(inner, 5);
                var ii = inner.gameObject.AddComponent<Image>();
                ii.sprite = UiFactory.Disc; ii.color = got ? Art.Gold : Art.Track; ii.raycastTarget = false;
            }

            // Play: the one big thing on the screen.
            var play = Ui.InkButton("Play", safe, Art.Red, () => { Close(); _onPlay?.Invoke(); });
            _play = (RectTransform)play.transform;
            var pf = _play.Find("Fill");
            var disc = UiFactory.Rect("IconDisc", pf, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100, 0), new Vector2(120, 120));
            var dimg = disc.gameObject.AddComponent<Image>();
            dimg.sprite = UiFactory.Disc; dimg.color = Color.white; dimg.raycastTarget = false;
            var pi = Ui.Icon("icon_play", disc, Art.Red, 64);
            ((RectTransform)pi.transform).anchoredPosition = new Vector2(5, 0);
            var pt = Ui.Text("Label", pf, "PLAY", TypeScale.Display, Color.white);
            Stretch(pt, new Vector2(0, 0.34f), new Vector2(1, 1), new Vector2(170, 0), new Vector2(-50, -2));
            var pl = Ui.Text("Level", pf, $"LEVEL {level}", TypeScale.Overline, Color.white);
            Stretch(pl, new Vector2(0, 0), new Vector2(1, 0.38f), new Vector2(170, 18), new Vector2(-50, 0));

            // The daily knot and the Knot Log: icon tiles.
            var daily = DailyKnot();
            bool doneToday = SaveData.DailyDay == SaveData.Today;
            int streak = SaveData.LiveStreak;
            bool lit = daily != null && !doneToday;
            var db = Ui.InkButton("Daily", safe, lit ? Art.Blue : Art.Panel, () =>
            {
                if (DailyKnot() == null || SaveData.DailyDay == SaveData.Today) { Sfx.Play("blocked", 0.4f); StartCoroutine(Tween.Shake(_daily, 10f, 0.3f)); return; }
                Close();
                _onDaily?.Invoke();
            });
            _daily = (RectTransform)db.transform;
            string dailyLine = daily == null ? "Learn a knot first" : doneToday ? $"Done · {streak}-day streak"
                : streak > 0 ? $"+{Monetization.DailyReward(streak + 1)} coins · day {streak + 1}" : $"+{Monetization.DailyReward(1)} coins";
            Tile(_daily.Find("Fill"), "icon_daily", "Daily knot", dailyLine, lit);

            var lb = Ui.InkButton("KnotLog", safe, Art.Panel, () => { Close(); _onLog?.Invoke(); });
            _log = (RectTransform)lb.transform;
            Tile(_log.Find("Fill"), "icon_book", "Knot Log", $"{SaveData.KnotsLearned()} of {Curriculum.Knots} knots", false);

            // On a TV: what the remote's keys do here, in a small strip at the bottom left.
            if (ScreenInfo.IsTv)
            {
                var keys = Ui.InkPanel("Keys", safe, Art.Panel);
                _keys = Ui.RootOf(keys);
                var kt = Ui.Text("Label", keys.transform, "Arrows: move   ·   OK: choose   ·   Back: settings", TypeScale.Caption, Art.Ink);
                Stretch(kt, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
            }

            _stage.LayoutChanged += Layout;
            Layout();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_play.gameObject);
            // The remote's focus never gets lost here: back on the last button it was on, or on Play.
            FocusKeeper.Add(gameObject, safe, () => _play ? _play.gameObject : null, () => CardView.Current != null);
            StartCoroutine(Ui.PopIn(_play));
            Analytics.Event("home_open", ("level", level), ("knots", SaveData.KnotsLearned()), ("streak", streak));
        }

        /// <summary>An icon tile: the icon in a tinted disc on the left, a heading and a caption beside it, left-aligned.</summary>
        private static void Tile(Transform fill, string icon, string heading, string caption, bool lit)
        {
            var disc = UiFactory.Rect("IconDisc", fill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(66, 0), new Vector2(88, 88));
            var di = disc.gameObject.AddComponent<Image>();
            di.sprite = UiFactory.Disc; di.color = lit ? Color.white : Art.Track; di.raycastTarget = false;
            Ui.Icon(icon, disc, lit ? Art.Blue : Art.Ink, 50);
            var h = Ui.Text("Label", fill, heading, TypeScale.Heading, lit ? Color.white : Art.Ink, TextAnchor.LowerLeft);
            h.textWrappingMode = TextWrappingModes.NoWrap;
            h.fontSizeMin = TypeScale.Body - 3;
            Stretch(h, new Vector2(0, 0.46f), new Vector2(1, 1), new Vector2(126, 0), new Vector2(-16, -12));
            var c = Ui.Text("Sub", fill, caption, TypeScale.Caption, lit ? Color.white : Art.SubText, TextAnchor.UpperLeft, false);
            c.textWrappingMode = TextWrappingModes.NoWrap;
            c.fontSizeMin = TypeScale.Overline - 4;
            c.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(c, new Vector2(0, 0), new Vector2(1, 0.46f), new Vector2(126, 12), new Vector2(-16, -4));
        }

        /// <summary>Anchors an element at a point of its parent (e.g. the left middle) with an offset.</summary>
        private static void Pin(Component c, Vector2 anchor, Vector2 offset)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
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
            const float m = 32;
            Ui.Place(_settings, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m), new Vector2(104, 104));
            Ui.Place(_shop, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m + 104 + 24, -m), new Vector2(208, 104));
            Ui.Place(_coins, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m, -m), new Vector2(260, 104));
            if (_keys) Ui.Place(_keys, new Vector2(0, 0), new Vector2(0, 0), new Vector2(m, m), new Vector2(760, 76));
            if (!_stage.Landscape)
            {
                float cw = Mathf.Min(W - 2 * m, 960);
                float bottom = m + 20;
                Ui.Place(_daily, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-(cw * 0.25f + 12), bottom), new Vector2(cw * 0.5f - 24, 160));
                Ui.Place(_log, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(cw * 0.25f + 12, bottom), new Vector2(cw * 0.5f - 24, 160));
                Ui.Place(_play, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + 160 + 32), new Vector2(cw, 200));
                Ui.Place(_port, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + 160 + 32 + 200 + 40), new Vector2(cw, 260));
                float logoTop = m + 130, logoBottom = bottom + 160 + 32 + 200 + 40 + 260 + 40;
                float lh = Mathf.Min(H - logoTop - logoBottom, 560);
                Ui.Place(_logo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -logoTop), new Vector2(lh * 1.21f, lh));
                _stage.FitCover(new Vector2(0f, 0.5f), 22f);
            }
            else
            {
                float colW = Mathf.Clamp(W * 0.44f, 720, 880);   // wide enough for the tiles on 4:3 tablets
                float x = W - m - colW;
                Ui.Place(_port, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130)), new Vector2(colW, 260));
                Ui.Place(_play, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130 + 260 + 40)), new Vector2(colW, 180));
                Ui.Place(_daily, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(m + 130 + 260 + 40 + 180 + 36)), new Vector2(colW * 0.5f - 12, 160));
                Ui.Place(_log, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + colW * 0.5f + 12, -(m + 130 + 260 + 40 + 180 + 36)), new Vector2(colW * 0.5f - 12, 160));
                // The logo at the top left, down to just under the horizon: the harbour shows beneath it, the sun
                // beside it, between the logo and the cards.
                _stage.FitCover(new Vector2(0f, 3f), 13f);
                var safePx = KnotStage.ScreenRect(_stage.Safe);
                float unitsPerPx = H / Mathf.Max(1f, safePx.height);
                float horizonFromTop = (safePx.yMax - _stage.StageToScreen(new Vector2(0f, Horizon)).y) * unitsPerPx;
                float logoTop = m + 130;
                float lh = Mathf.Clamp(horizonFromTop + 50 - logoTop, 300, 660);
                float lw = Mathf.Min(lh * 1.21f, (x - 2 * m) * 0.78f);
                Ui.Place(_logo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -logoTop), new Vector2(lw, lw / 1.21f));
            }
            Canvas.ForceUpdateCanvases();
            DrawScene();
        }

        private const float Horizon = 2f;

        /// <summary>
        /// Places the harbour's sun (or moon), boat, landmark and harbour light in what the logo and cards leave open, for
        /// the time of day, and redraws it. Phone: the sun beside the logo (morning low on the left, midday high on the
        /// left, afternoon on the right, the moon high on the right), the setting sun low on the horizon under the logo;
        /// the boat left, the landmark in the middle, the harbour light on its breakwater at the right. Landscape: the
        /// sun in the sky between the logo and the cards; the boat, landmark and light along the sea under the logo.
        /// </summary>
        private void DrawScene()
        {
            var view = StageRect(new Rect(0, 0, Screen.width, Screen.height));
            var logo = StageRect(KnotStage.ScreenRect(_logo));
            float top = StageRect(KnotStage.ScreenRect(_coins)).yMin - 0.3f;   // under the top bar
            var phase = DayClock.Current;
            var s = new KnotStage.HarbourScene { Phase = phase, View = view };
            Vector2 sun;
            float r;
            if (!_stage.Landscape)
            {
                float gapL = Mathf.Max(0.8f, logo.xMin - view.xMin), gapR = Mathf.Max(0.8f, view.xMax - logo.xMax);
                r = Mathf.Clamp(Mathf.Min(gapL, gapR) * 0.36f, 0.55f, 1.1f);
                float leftX = view.xMin + gapL * 0.5f, rightX = view.xMax - gapR * 0.5f, high = top - r - 0.5f;
                if (Curriculum.Chapter(SaveData.Level) % 4 == 1) high -= 1.3f;   // under Lantern Bay's strings of lanterns
                switch (phase)
                {
                    case DayPhase.Morning: sun = new Vector2(leftX, Horizon + 1.5f + r); break;
                    case DayPhase.Midday: sun = new Vector2(leftX, high); break;
                    case DayPhase.Afternoon: sun = new Vector2(rightX, Mathf.Lerp(Horizon + 2.5f, high, 0.6f)); break;
                    case DayPhase.Sunset: sun = new Vector2(logo.center.x + logo.width * 0.12f, Horizon + 0.35f); r = Mathf.Min(r * 1.7f, 1.6f); break;
                    default: sun = new Vector2(rightX, high); break;
                }
                float w = view.width;
                s.Boat = new Vector2(view.xMin + w * 0.27f, 0.1f);
                s.Landmark = new Vector2(view.xMin + w * 0.62f, -0.7f);
                s.Light = new Vector2(view.xMax - w * 0.2f, 0.75f);
                s.LightDir = 1f;
            }
            else
            {
                float colLeft = StageRect(KnotStage.ScreenRect(_port)).xMin;
                float gapX = (logo.xMax + colLeft) * 0.5f, gapW = Mathf.Max(1f, colLeft - logo.xMax);
                r = Mathf.Clamp(gapW * 0.3f, 0.6f, 1.1f);
                float high = top - r - 0.5f;
                switch (phase)
                {
                    case DayPhase.Morning: sun = new Vector2(gapX, Horizon + 1.2f + r); break;
                    case DayPhase.Midday: sun = new Vector2(gapX, high); break;
                    case DayPhase.Afternoon: sun = new Vector2(gapX, Mathf.Lerp(Horizon + 2f, high, 0.55f)); break;
                    case DayPhase.Sunset: sun = new Vector2(gapX, Horizon + 0.3f); r = Mathf.Min(r * 1.5f, 1.6f); break;
                    default: sun = new Vector2(gapX, high); break;
                }
                float sea = colLeft - view.xMin;
                s.Light = new Vector2(view.xMin + sea * 0.15f, -0.2f);
                s.LightDir = -1f;
                s.Boat = new Vector2(view.xMin + sea * 0.45f, -0.85f);
                s.Landmark = new Vector2(view.xMin + sea * 0.74f, -1.0f);
            }
            s.Sun = sun;
            s.SunSize = r;
            _stage.DrawHarbour(s);
        }

        /// <summary>A rect in screen pixels as a rect on the stage.</summary>
        private Rect StageRect(Rect px)
        {
            Vector2 a = _stage.ScreenToStage(px.min), b = _stage.ScreenToStage(px.max);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private void Update()
        {
            // Back: closes a card that is open (Settings), otherwise opens Settings.
            if (NavInput.Back)
            {
                if (CardView.Current != null) CardView.Current.Close();
                else _onSettings?.Invoke();
            }
#if ENABLE_INPUT_SYSTEM
            // Test tools: T steps the sky through the times of day (then back to the clock).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (BuildFlags.TestTools && kb != null && kb.tKey.wasPressedThisFrame)
            {
                DayClock.Override = DayClock.Override >= 4 ? -1 : DayClock.Override + 1;
                DrawScene();
            }
#endif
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
