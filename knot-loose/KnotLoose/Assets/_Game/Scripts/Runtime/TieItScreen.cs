using System;
using System.Collections;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// Tie-it (GDD: "Tie-it mini-game"): the player ties the knot just untied by moving the rope's working end through it,
    /// step by step, then pulls it tight.
    /// <list type="bullet">
    /// <item><b>Drag:</b> the glowing end follows the finger along the dotted guide. Each step ends at a gold ring.</item>
    /// <item><b>Crossings:</b> before each one the path splits into an over lane (solid, drawn on top) and an under lane
    /// (dashed, beneath the rope). Drag into the right one. The wrong lane, or straying off the path, springs the end back
    /// to the last ring with a boing; no hearts are lost. After 2 misses at a crossing Kamo points at the right lane.</item>
    /// <item><b>Tap mode</b> (remotes, gamepads, keyboards, and the accessibility switch): each tap or OK moves the end on
    /// to the next ring or crossing; at a crossing, up / the OVER chip or down / the UNDER chip picks the lane.</item>
    /// <item><b>Pull tight:</b> hold and let go in the green zone of the tension meter (in tap mode the needle swings and
    /// OK stops it). Too early stays loose, too late slips; either way, try again.</item>
    /// </list>
    /// </summary>
    public class TieItScreen : MonoBehaviour
    {
        /// <summary>
        /// Guided: after the knot level, with the dotted guide. Memory: from the Knot Log, rings only (the guide can be
        /// switched on, but then there's no Mastered stamp). Daily: the daily knot, rings only, coins and the streak.
        /// </summary>
        public enum Mode { Guided, Memory, Daily }
        private enum Phase { Tie, Pull, Done }

        private const float LaneStop = 0.55f;    // the end waits this far before a crossing until a lane is picked
        private const float LanePick = 0.45f;    // how far to one side the finger must go to pick a lane (cells)
        private bool _offPathTold;
        private const float GreenFrom = 0.62f, GreenTo = 0.86f;

        private KnotStage _stage;
        private KnotGeometry _g;
        private KnotView _view;
        private Mode _mode;
        private Action<bool> _onDone;
        private string _doneLabel;
        private Phase _phase = Phase.Tie;
        private bool _guideUsed;          // Memory: the player switched the guide on
        private int _pullFails;

        private float _s;                 // how far the working end has got (arc length)
        private int _step;
        private bool _dragging, _busy;
        private bool _tapMode;
        private float _quietUntil;           // OK presses before this are ignored (the press that opened Tie-it)
        private Vector2Int _overDir = Vector2Int.up;   // the D-pad direction that picks OVER (towards its chip); UNDER is the opposite
        private readonly List<(KnotCrossing x, float arc, int overSide)> _crossings = new List<(KnotCrossing, float, int)>();
        private int _next;                // the next crossing to pass
        private bool _laneOk;             // the right lane has been picked for it
        private readonly Dictionary<int, int> _misses = new Dictionary<int, int>();
        private int _wrong;
        private float _started;

        private float _tension;
        private bool _holding;
        private float _rubAt;             // where the last rope-rub sound played (arc length)
        private float _creakAt;           // when the last creak played while pulling tight

        // UI
        private RectTransform _banner, _skip, _tapToggle, _meter, _overChip, _underChip, _hintRoot, _pathButton;
        private TMP_Text _bannerTitle, _bannerBody, _hint, _tapLabel;
        private Image _kamo;
        private RectTransform _meterFill, _meterNeedle;
        private Rect _knotArea;

        /// <summary>Opens Tie-it. <paramref name="onDone"/> gets true when the knot was tied, false when the player left.</summary>
        public static TieItScreen Open(Camera cam, KnotDef def, Mode mode, Action<bool> onDone, string doneLabel = "Next level")
        {
            Music.Lesson();
            var stage = KnotStage.Create("Tie-it", cam);
            var screen = stage.gameObject.AddComponent<TieItScreen>();
            screen._stage = stage;
            screen._mode = mode;
            screen._onDone = onDone;
            screen._doneLabel = doneLabel;
            screen.Build(def);
            return screen;
        }

        public static bool TapModeSaved
        {
            get => PlayerPrefs.GetInt("kl.tieit.tap", 0) == 1;
            set { PlayerPrefs.SetInt("kl.tieit.tap", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private bool TapMode => _tapMode || NavInput.NavMode;

        private void Build(KnotDef def)
        {
            _g = new KnotGeometry(def);
            var go = new GameObject("Knot");
            go.transform.SetParent(transform, false);
            _view = go.AddComponent<KnotView>();
            _view.Init(_g, 10);
            _s = _g.TieStart;
            _view.Laid = _s;
            _view.ShowGuide = _mode == Mode.Guided;
            _view.ShowRings = true;
            _view.ShowEnd = true;
            _view.NextStep = 0;
            _tapMode = TapModeSaved;
            _quietUntil = Time.unscaledTime + 0.35f;

            int i = 0;
            foreach (var (x, arc) in _g.TieCrossings())
                _crossings.Add((x, arc, (i++ % 2 == 0) ? 1 : -1));

            BuildUi();
            _stage.LayoutChanged += Layout;
            Layout();
            ShowStep();
            _started = Time.time;
            Analytics.Event("tieit_start", ("knot", def.Info.Name), ("mode", _mode.ToString()));
        }

        // =====================================================================
        // UI
        // =====================================================================

        private void BuildUi()
        {
            var safe = _stage.Safe;
            (_banner, _bannerTitle, _bannerBody, _kamo) = KnotStage.Banner(safe);

            var skip = Ui.InkButton("Skip", safe, Art.Panel, Skip);
            _skip = (RectTransform)skip.transform;
            Ui.Text("Label", _skip.Find("Fill"), _mode == Mode.Guided ? "Skip" : "Back", 40, Art.Ink);

            // From memory: the guide can be shown, at the cost of the Mastered stamp.
            var path = Ui.InkButton("ShowPath", safe, Art.Panel, () =>
            {
                _guideUsed = true;
                _view.ShowGuide = true;
                _pathButton.gameObject.SetActive(false);
                Analytics.Event("tieit_show_path", ("knot", _g.Def.Info.Name));
            });
            _pathButton = (RectTransform)path.transform;
            Ui.Text("Label", _pathButton.Find("Fill"), "Show path", 32, Art.Ink);
            _pathButton.gameObject.SetActive(_mode == Mode.Memory);

            var toggle = Ui.InkButton("TapMode", safe, Art.Panel, () =>
            {
                _tapMode = !_tapMode;
                TapModeSaved = _tapMode;
                _dragging = false;
                ShowStep();
            });
            _tapToggle = (RectTransform)toggle.transform;
            _tapLabel = Ui.Text("Label", _tapToggle.Find("Fill"), "", 32, Art.Ink);

            _hintRoot = UiFactory.Rect("Hint", safe, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _hint = Ui.Text("Text", _hintRoot, "", 34, Art.Ink);
            UiFactory.Stretch((RectTransform)_hint.transform);

            _overChip = Chip("OVER", Art.Blue, () => PickLane(true));
            _underChip = Chip("UNDER", Art.Ink, () => PickLane(false));

            // Tension meter: a tall track, the green zone, the fill and a needle.
            var meter = Ui.InkPanel("Meter", safe, Art.Track);
            _meter = Ui.RootOf(meter);
            var green = UiFactory.Rect("Green", meter.transform, new Vector2(0, GreenFrom), new Vector2(1, GreenTo), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var gi = green.gameObject.AddComponent<Image>();
            gi.color = Art.Hex("2DB37A");
            gi.raycastTarget = false;
            _meterFill = UiFactory.Rect("Fill", meter.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            var fi = _meterFill.gameObject.AddComponent<Image>();
            fi.color = Art.WithAlpha(Art.Red, 0.55f);
            fi.raycastTarget = false;
            _meterNeedle = UiFactory.Rect("Needle", meter.transform, new Vector2(-0.25f, 0), new Vector2(1.25f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 14));
            var ni = _meterNeedle.gameObject.AddComponent<Image>();
            ni.color = Art.Ink;
            ni.raycastTarget = false;
            var pull = Ui.Text("Pull", _meter, "PULL", 30, Art.Ink);
            Ui.Place((RectTransform)pull.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(160, 40));
            _meter.gameObject.SetActive(false);
        }

        private RectTransform Chip(string label, Color color, Action onClick)
        {
            var b = Ui.InkButton("Chip_" + label, _stage.Safe, color, onClick);
            var rt = (RectTransform)b.transform;
            rt.sizeDelta = new Vector2(NavInput.NavMode ? 270 : 220, 100);   // big enough to tap: the lanes can be picked with the chips too
            // With a remote: a pulsing gold outline (both chips are the choice) and an arrow for the D-pad direction.
            var halo = UiFactory.Rect("Halo", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            halo.offsetMin = new Vector2(-12, -12); halo.offsetMax = new Vector2(12, 12);
            halo.SetAsFirstSibling();
            var hi = halo.gameObject.AddComponent<Image>();
            hi.sprite = UiFactory.Rounded; hi.type = Image.Type.Sliced; hi.color = UiFactory.FocusColor; hi.raycastTarget = false;
            halo.gameObject.SetActive(NavInput.NavMode);
            var fill = rt.Find("Fill");
            var text = Ui.Text("Label", fill, label, TypeScale.Body, Color.white);
            var arrow = Ui.Icon("icon_play", fill, Color.white, 40);
            arrow.name = "Arrow";
            var art = (RectTransform)arrow.transform;
            art.anchorMin = art.anchorMax = new Vector2(0f, 0.5f);
            art.anchoredPosition = new Vector2(44, 0);
            arrow.gameObject.SetActive(NavInput.NavMode);
            if (NavInput.NavMode)
            {
                var trt = (RectTransform)text.transform;
                trt.offsetMin = new Vector2(trt.offsetMin.x + 56, trt.offsetMin.y);
            }
            rt.gameObject.SetActive(false);
            return rt;
        }

        private void Layout()
        {
            Canvas.ForceUpdateCanvases();
            var safe = _stage.Safe.rect;
            float W = safe.width, H = safe.height;
            const float m = 28;
            float bottomH = 110;
            if (!_stage.Landscape)
            {
                float cw = Mathf.Min(W - 2 * m, 1000);
                float skipW = 170;
                Ui.Place(_banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-(skipW + 16) * 0.5f, -m), new Vector2(cw - skipW - 16, 240));
                KnotStage.LayoutBanner(_banner, _bannerTitle, _bannerBody, _kamo, cw - skipW - 16, 240);
                Ui.Place(_skip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(cw * 0.5f - skipW * 0.5f, -m), new Vector2(skipW, 110));
                Ui.Place(_tapToggle, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-cw * 0.5f + 160, m), new Vector2(320, bottomH - 10));
                Ui.Place(_hintRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(160 + 20, m), new Vector2(cw - 360, bottomH));
                if (_mode == Mode.Memory)
                {
                    Ui.Place(_pathButton, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(cw * 0.5f - 140, m), new Vector2(280, bottomH - 10));
                    Ui.Place(_hintRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, m), new Vector2(cw - 680, bottomH));
                }
                Ui.Place(_meter, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-(W - cw) * 0.5f - 10, -40), new Vector2(84, Mathf.Min(620, H * 0.4f)));
                float top = m + 240 + 30, bottom = m + bottomH + 30;
                _knotArea = Area(new Rect((W - cw) * 0.5f, bottom, cw - 110, H - top - bottom));
            }
            else
            {
                float colW = Mathf.Clamp(W * 0.32f, 500, 700);
                Ui.Place(_banner, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -m), new Vector2(colW, 300));
                KnotStage.LayoutBanner(_banner, _bannerTitle, _bannerBody, _kamo, colW, 300);
                Ui.Place(_skip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m, -(m + 300 + 30)), new Vector2(200, 110));
                Ui.Place(_pathButton, new Vector2(0, 1), new Vector2(0, 1), new Vector2(m + 230, -(m + 300 + 30)), new Vector2(260, 110));
                Ui.Place(_tapToggle, new Vector2(0, 0), new Vector2(0, 0), new Vector2(m, m), new Vector2(colW, bottomH - 10));
                Ui.Place(_hintRoot, new Vector2(0, 0), new Vector2(0, 0), new Vector2(m, m + bottomH + 10), new Vector2(colW, 200));
                Ui.Place(_meter, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-m - 20, -20), new Vector2(84, H * 0.55f));
                _knotArea = Area(new Rect(m + colW + 40, m, W - colW - 2 * m - 40 - 140, H - 2 * m));
            }
            var b = _g.Bounds;
            const float margin = 1.1f;
            _stage.Fit(new Rect(b.xMin - margin, b.yMin - margin, b.width + margin * 2, b.height + margin * 2), _knotArea);
        }

        /// <summary>A rect in the safe area's units (from its bottom-left) to screen pixels.</summary>
        private Rect Area(Rect local)
        {
            var safe = ScreenInfo.SafeArea;
            float k = _stage.Canvas.scaleFactor;
            return new Rect(safe.xMin + local.x * k, safe.yMin + local.y * k, local.width * k, local.height * k);
        }

        private void ShowStep()
        {
            var def = _g.Def;
            if (_phase == Phase.Tie)
            {
                string where = _mode == Mode.Daily ? "DAILY KNOT" : _mode == Mode.Memory ? "FROM MEMORY" : def.Info.Name.ToUpperInvariant();
                _bannerTitle.text = $"STEP {_step + 1} OF {def.Steps.Count}  ·  {where}";
                _bannerBody.text = _mode == Mode.Guided ? def.Steps[_step].Text : $"{def.Info.Name}: {def.Steps[_step].Text}";
                KnotStage.SetKamo(_kamo, "kamo_happy");
                _hint.text = TapMode ? $"{NavInput.Tap} to move the end on."
                    : _view.ShowGuide ? "Drag the end along the dots. At a crossing, tap OVER or UNDER." : "Drag the end on to the next ring.";
            }
            _tapLabel.text = TapMode && NavInput.NavMode ? "Remote: tap mode" : _tapMode ? "Tap mode: on" : "Tap mode: off";
        }

        // =====================================================================
        // Tying
        // =====================================================================

        private void Update()
        {
            if (_phase == Phase.Done) return;
            if (NavInput.Back) { Skip(); return; }
            if (_phase == Phase.Pull) { UpdatePull(); return; }
            UpdateLanes();
            if (_busy) return;

            var (down, held, up, pos) = KnotStage.Pointer();
            if (down && !KnotStage.OverUi())
            {
                var p = _stage.ScreenToStage(pos);
                float grab = Mathf.Max(1.1f, 40f * (Screen.dpi > 0 ? Screen.dpi / 160f : 1f) / _stage.PixelsPerUnit);
                if (!TapMode && Vector2.Distance(p, _g.WorkingPath.At(_s)) <= grab) _dragging = true;
                else if (TapMode) Advance();
                else _hint.text = "Drag the glowing end, the one with the ring.";
            }
            if (held && _dragging) DragTo(_stage.ScreenToStage(pos));
            if (up) _dragging = false;

            if (TapMode && AtLaneStop())
            {
                // The D-pad direction towards a chip picks it (the chips sit beside the lanes, so that can be any way round).
                var move = NavInput.Move;
                if (move != Vector2Int.zero)
                {
                    if (move == _overDir) { StartCoroutine(Ui.PopIn(_overChip, 0.18f)); PickLane(true); }
                    else if (move == -_overDir) { StartCoroutine(Ui.PopIn(_underChip, 0.18f)); PickLane(false); }
                    else ShowTip($"At a crossing, press {DirName(_overDir)} for OVER or {DirName(-_overDir)} for UNDER: the arrows on the buttons show which.");
                }
            }
            if (TapMode && SubmitPressed) Advance();
        }

        /// <summary>OK on the remote (not the press that opened this screen, and not one meant for a focused button).</summary>
        private bool SubmitPressed => NavInput.Submit && Time.unscaledTime >= _quietUntil && EventSystem.current?.currentSelectedGameObject == null;

        private static Vector2Int Quantize(Vector2 v) =>
            Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2Int(v.x >= 0 ? 1 : -1, 0) : new Vector2Int(0, v.y >= 0 ? 1 : -1);

        private static string DirName(Vector2Int d) => d.y > 0 ? "up" : d.y < 0 ? "down" : d.x > 0 ? "right" : "left";

        private static void PointArrow(RectTransform chip, Vector2Int d)
        {
            var arrow = chip.Find("Fill/Arrow");
            if (arrow == null) return;
            float angle = d.x > 0 ? 0f : d.x < 0 ? 180f : d.y > 0 ? 90f : -90f;
            arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private bool Pending => _next < _crossings.Count && !_laneOk;
        private bool AtLaneStop() => Pending && _s >= _crossings[_next].arc - LaneStop - 0.02f;

        private void UpdateLanes()
        {
            bool show = _next < _crossings.Count && !_laneOk && _s >= _crossings[_next].arc - 1.8f;
            _view.LanesActive = show;
            _overChip.gameObject.SetActive(show);
            _underChip.gameObject.SetActive(show);
            if (!show) return;
            var (x, arc, side) = _crossings[_next];
            _view.LaneArc = arc;
            _view.OverSide = side;
            _view.HintLane = _misses.TryGetValue(_next, out int m) && m >= 2 ? (x.LaterOver ? 1 : -1) : 0;
            // The chips sit beside the lanes, short of the crossing, so they never cover the rope being crossed.
            float before = Mathf.Max(_g.TieStart, arc - 1.05f);
            var p = _g.WorkingPath.At(before);
            var t = _g.Tangent(_g.Working, before);
            var n = new Vector2(-t.y, t.x);
            _stage.PinTo(_overChip, p + n * side * 1.45f);
            _stage.PinTo(_underChip, p - n * side * 1.45f);
            if (!NavInput.NavMode) return;
            // With a remote: each chip's arrow points the D-pad way that picks it, and the outlines pulse.
            _overDir = Quantize(n * side);
            PointArrow(_overChip, _overDir);
            PointArrow(_underChip, -_overDir);
            float pulse = MotionPrefs.Reduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var chip in new[] { _overChip, _underChip })
            {
                var halo = chip.Find("Halo");
                if (halo == null) continue;
                halo.gameObject.SetActive(true);
                var img = halo.GetComponent<Image>();
                img.color = Art.WithAlpha(UiFactory.FocusColor, pulse);
            }
            if (AtLaneStop())
                _hint.text = $"Over or under? Press {DirName(_overDir)} for OVER, {DirName(-_overDir)} for UNDER.";
            else if (TapMode)
                _hint.text = $"{NavInput.Tap} to move the end on.";
        }

        /// <summary>The end follows the finger along the path, forward only, stopping at a crossing until a lane is picked.</summary>
        private void DragTo(Vector2 finger)
        {
            var path = _g.WorkingPath;
            float best = _s, bestD = float.MaxValue;
            // A window ahead of the end wide enough that a quick swipe is caught up with, not lost.
            for (float t = Mathf.Max(_g.TieStart, _s - 0.2f); t <= Mathf.Min(path.Length, _s + 2.5f); t += 0.04f)
            {
                float d = Vector2.Distance(path.At(t), finger);
                if (d < bestD) { bestD = d; best = t; }
            }
            // Off the dots: the end just waits where it is until the finger comes back (no going back a step).
            if (bestD > 1.3f) { if (!_offPathTold) { _offPathTold = true; ShowTip("Keep your finger on the dots."); } return; }
            _offPathTold = false;

            if (Pending && best > _crossings[_next].arc - LaneStop)
            {
                var (x, arc, side) = _crossings[_next];
                var tan = _g.Tangent(_g.Working, best);
                float offset = Vector2.Dot(finger - path.At(best), new Vector2(-tan.y, tan.x));
                if (Mathf.Abs(offset) < LanePick || best < arc - LaneStop - 0.1f) best = Mathf.Min(best, arc - LaneStop);
                else
                {
                    bool over = Mathf.Sign(offset) == side;
                    if (!PickLane(over)) return;
                }
            }
            MoveTo(Mathf.Max(_s, best));
        }

        /// <summary>The player picked a lane at the next crossing. False if it was the wrong one.</summary>
        private bool PickLane(bool over)
        {
            if (!Pending || _busy) return false;
            var (x, _, _) = _crossings[_next];
            if (over == x.LaterOver)
            {
                _laneOk = true;
                Sfx.Play("pop", 0.5f);
                Haptics.Light();
                if (TapMode) Advance();
                return true;
            }
            _wrong++;
            _misses[_next] = (_misses.TryGetValue(_next, out int m) ? m : 0) + 1;
            Sfx.Play("blocked", 0.5f);
            Haptics.Heavy();
            string right = x.LaterOver ? "over" : "under";
            string what = x.WithObject ? (_g.Def.Object == KnotObject.Rail ? "the rail" : "the cleat") : "the rope";
            string tip = _misses[_next] >= 2 ? $"This one goes {right.ToUpperInvariant()} {what}: follow the gold lane." : "Not that way! Read the step again.";
            // The end waits at the crossing for another try (it used to go back to the step's start, which on a phone
            // meant redoing every crossing of the step after one slip). The finger lifts before the next try.
            ShowTip(tip);
            _dragging = false;
            if (_s > _crossings[_next].arc - LaneStop) MoveTo(_crossings[_next].arc - LaneStop);
            return false;
        }

        private void ShowTip(string tip)
        {
            _bannerBody.text = tip;
            KnotStage.SetKamo(_kamo, "kamo_thinking");
        }

        private void MoveTo(float s)
        {
            _s = Mathf.Min(s, _g.WorkingLength);
            // GDD "Audio": a rope rub as the end slides along.
            if (Mathf.Abs(_s - _rubAt) > 1.1f) { _rubAt = _s; Sfx.Play("rub", 0.4f, 0.12f); }
            _view.Laid = _s;
            if (_next < _crossings.Count && _laneOk && _s > _crossings[_next].arc + 0.15f)
            {
                _next++;
                _laneOk = false;
            }
            while (_step < _g.Def.Steps.Count && _s >= _g.StepEnd(_step) - 0.03f)
            {
                var ring = _g.WorkingPath.At(_g.StepEnd(_step));
                _stage.Fx.Sparkle(ring, 0.6f, 6);
                if (_step == _g.Def.Steps.Count - 1) { BeginPull(); return; }
                _step++;
                _view.NextStep = _step;
                Sfx.PlayPitched("click", 0.8f, Sfx.ScaleStep(_step * 2));
                Haptics.Light();
                ShowStep();
            }
        }

        /// <summary>Tap mode: the end runs on to the next ring, or to the next crossing's lane split.</summary>
        private void Advance()
        {
            if (_busy || _phase != Phase.Tie || AtLaneStop()) return;
            float target = _g.StepEnd(_step);
            if (_next < _crossings.Count && !_laneOk) target = Mathf.Min(target, _crossings[_next].arc - LaneStop);
            if (_next < _crossings.Count && _laneOk) target = Mathf.Min(target, NextStop(_crossings[_next].arc + 0.2f));
            StartCoroutine(RunTo(target));
        }

        private float NextStop(float from)
        {
            float target = _g.StepEnd(_step);
            if (_next + 1 < _crossings.Count) target = Mathf.Min(target, Mathf.Max(from, _crossings[_next + 1].arc - LaneStop));
            return target;
        }

        private IEnumerator RunTo(float target)
        {
            _busy = true;
            float from = _s, dist = Mathf.Abs(target - from);
            yield return Tween.Run(Mathf.Clamp(dist / 7f, 0.12f, 0.6f), e => MoveTo(Mathf.Lerp(from, target, e)), Tween.EaseInOutSine);
            _busy = false;
        }

        // =====================================================================
        // Pull tight
        // =====================================================================

        private void BeginPull()
        {
            _phase = Phase.Pull;
            _view.ShowGuide = false;
            _view.ShowRings = false;
            _view.LanesActive = false;
            _view.Rebuild();
            _overChip.gameObject.SetActive(false);
            _underChip.gameObject.SetActive(false);
            _meter.gameObject.SetActive(true);
            _tension = 0;
            _bannerTitle.text = "PULL IT TIGHT!";
            _bannerBody.text = TapMode ? $"{NavInput.Tap} when the needle is in the green." : "Hold anywhere, and let go when the needle is in the green.";
            KnotStage.SetKamo(_kamo, "kamo_happy");
            _hint.text = "";
            Sfx.Play("swish", 0.6f);
        }

        private void UpdatePull()
        {
            if (_busy) return;
            var (down, held, up, _) = KnotStage.Pointer();
            if (TapMode)
            {
                _tension = Mathf.PingPong(Time.time * 0.9f, 1f);
                Creak();
                bool stop = (down && !KnotStage.OverUi()) || SubmitPressed;
                SetMeter();
                if (stop) Release();
                return;
            }
            if (down && !KnotStage.OverUi()) _holding = true;
            if (_holding && held)
            {
                Creak();
                _tension += Time.deltaTime * (0.45f + _tension * 0.9f);
                if (_tension >= 1f) { _tension = 1f; Release(); return; }
            }
            if (_holding && up) Release();
            SetMeter();
        }

        /// <summary>GDD "Audio": a creak building as the rope tightens, higher and louder with the tension.</summary>
        private void Creak()
        {
            if (Time.time - _creakAt < 0.24f - 0.08f * _tension) return;
            _creakAt = Time.time;
            Sfx.PlayPitched("creak", 0.3f + 0.4f * _tension, 0.8f + 0.6f * _tension + UnityEngine.Random.Range(-0.03f, 0.03f));
        }

        private void SetMeter()
        {
            _meterFill.anchorMax = new Vector2(1, _tension);
            _meterFill.offsetMin = _meterFill.offsetMax = Vector2.zero;
            _meterNeedle.anchorMin = new Vector2(-0.25f, _tension);
            _meterNeedle.anchorMax = new Vector2(1.25f, _tension);
            _meterNeedle.anchoredPosition = Vector2.zero;
            _view.Tight = 1f - 0.08f * _tension;
        }

        private void Release()
        {
            _holding = false;
            if (_tension >= GreenFrom && _tension <= GreenTo) { StartCoroutine(Cinch()); return; }
            bool loose = _tension < GreenFrom;
            _pullFails++;
            Sfx.Play("blocked", 0.5f);
            Haptics.Heavy();
            _bannerBody.text = loose ? "Too loose! Pull a little longer." : "It slipped! Let go a little sooner.";
            KnotStage.SetKamo(_kamo, "kamo_thinking");
            StartCoroutine(Relax());
        }

        private IEnumerator Relax()
        {
            _busy = true;
            float from = _tension;
            yield return Tween.Run(0.3f, e => { _tension = Mathf.Lerp(from, 0, e); SetMeter(); }, Tween.EaseOutCubic);
            _busy = false;
        }

        private IEnumerator Cinch()
        {
            _phase = Phase.Done;
            _busy = true;
            // GDD "Audio": the cinch, then a horn toot.
            Sfx.Play("cinch");
            StartCoroutine(Later(0.22f, () => Sfx.Play("toot", 0.8f, 0f)));
            Haptics.Heavy();
            _bannerTitle.text = "KNOT TIED!";
            _bannerBody.text = "Snug and neat. Well done!";
            var c = _g.Bounds.center;
            _stage.Fx.Sparkle(c, 2.4f, 10);
            _stage.Fx.Sparkle(c, 1.5f, 8, Art.Red);
            float from = _view.Tight;
            yield return Tween.Run(0.45f, e => _view.Tight = Mathf.LerpUnclamped(from, 0.82f, e), Tween.EaseOutBack);
            _meter.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.5f);
            Complete();
        }

        private static IEnumerator Later(float seconds, System.Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        private void Complete()
        {
            var def = _g.Def;
            var info = def.Info;
            int seconds = Mathf.Max(1, Mathf.RoundToInt(Time.time - _started));
            // From memory and daily: 3 stars = no wrong lanes and pulled tight first time; 2 = up to 2 wrong lanes; 1 = tied.
            // With the guide switched on, at most 2.
            int stars = _wrong == 0 && _pullFails == 0 ? 3 : _wrong <= 2 ? 2 : 1;
            if (_guideUsed) stars = Mathf.Min(stars, 2);
            Analytics.Event("tieit_complete", ("knot", info.Name), ("mode", _mode.ToString()), ("wrong_lanes", _wrong), ("seconds", seconds), ("stars", stars));

            var card = CardView.Open(_stage.Safe, _mode == Mode.Daily ? "DAILY KNOT TIED!" : "KNOT TIED!", Art.Red);
            if (_mode != Mode.Guided) card.AddStars(stars);
            card.AddText($"You tied the {info.Name}.", 38, Art.Ink, 110);
            switch (_mode)
            {
                case Mode.Guided:
                    if (!SaveData.KnotLearned(def.Knot))
                    {
                        SaveData.SetKnotLearned(def.Knot);
                        var booster = SaveData.FewestBooster();
                        SaveData.Coins += Monetization.TieItCoins;
                        SaveData.SetBoosters(booster, SaveData.Boosters(booster) + 1);
                        Analytics.Coins(true, Monetization.TieItCoins, "reward", "tieit");
                        card.AddText($"+{Monetization.TieItCoins} coins   ·   +1 {booster}   ·   added to your Knot Log", 32, Art.Blue, 90);
                        // The port's sixth knot: its rope style and Kamo's outfit.
                        var given = Cosmetics.GrantPortRewards(def.Knot / 6);
                        if (given.Count > 0)
                            card.AddText($"{Curriculum.Ports[def.Knot / 6]} complete! New: {string.Join(" and ", given.ConvertAll(g => g.Name))}. Try them in the shop.", 32, Art.Red, 110);
                    }
                    card.AddText("Try it for real with a shoelace or a charging cable.", 30, Art.SubText, 90);
                    break;
                case Mode.Memory:
                {
                    SaveData.SetKnotLearned(def.Knot);
                    int best = SaveData.KnotBestTime(def.Knot);
                    if (!_guideUsed && (best == 0 || seconds < best))
                    {
                        SaveData.SetKnotBestTime(def.Knot, seconds);
                        card.AddText(best == 0 ? $"Time: {seconds} s" : $"New best time: {seconds} s (was {best} s)", 32, Art.SubText);
                    }
                    else card.AddText($"Time: {seconds} s" + (best > 0 ? $"   ·   best {best} s" : ""), 32, Art.SubText);
                    if (stars == 3 && !SaveData.KnotMastered(def.Knot))
                    {
                        SaveData.SetKnotMastered(def.Knot);
                        SaveData.Coins += Monetization.MasteredCoins;
                        Analytics.Coins(true, Monetization.MasteredCoins, "reward", "mastered");
                        Analytics.Event("knot_mastered", ("knot", info.Name), ("seconds", seconds));
                        card.AddText($"MASTERED!   +{Monetization.MasteredCoins} coins", 40, Art.Red);
                    }
                    else if (stars < 3 && !SaveData.KnotMastered(def.Knot))
                        card.AddText(_guideUsed ? "Tie it without the path for the Mastered stamp." : "3 stars earns the Mastered stamp.", 28, Art.SubText, 80);
                    break;
                }
                case Mode.Daily:
                {
                    int streak = SaveData.DailyDay == SaveData.Yesterday ? SaveData.DailyStreak + 1 : SaveData.DailyDay == SaveData.Today ? SaveData.DailyStreak : 1;
                    bool fresh = SaveData.DailyDay != SaveData.Today;
                    SaveData.DailyStreak = streak;
                    SaveData.DailyDay = SaveData.Today;
                    if (fresh)
                    {
                        int coins = Monetization.DailyReward(streak);
                        SaveData.Coins += coins;
                        Analytics.Coins(true, coins, "reward", "daily_knot");
                        Analytics.Event("daily_knot_complete", ("knot", info.Name), ("streak", streak), ("stars", stars));
                        card.AddText($"+{coins} coins   ·   {streak}-day streak", 38, Art.Blue);
                    }
                    card.AddText("A new daily knot is waiting tomorrow.", 30, Art.SubText);
                    break;
                }
            }
            GameServices.OnKnotTied(_mode == Mode.Daily);
            card.AddText("For learning only: not for climbing, rescue or anything safety-critical.", 24, Art.SubText, 70);
            card.AddButton(_doneLabel, Art.Blue, () => Finish(true), "icon_play");
        }

        private void Skip()
        {
            if (_phase == Phase.Done) return;
            Analytics.Event("tieit_skip", ("knot", _g.Def.Info.Name), ("mode", _mode.ToString()), ("step", _step + 1));
            Finish(false);
        }

        private void Finish(bool completed)
        {
            _phase = Phase.Done;
            CardView.Current?.Close();
            Destroy(gameObject);
            _onDone?.Invoke(completed);
        }
    }
}
