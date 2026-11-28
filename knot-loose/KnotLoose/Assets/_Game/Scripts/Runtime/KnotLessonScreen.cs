using System;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The knot lesson (GDD: "Screens"), opened from the win card of a knot level: the knot's name in English and
    /// Japanese and what it's used for aboard, a 4-step diagram (each step's new stretch of rope bright, the rest faded,
    /// an arrowhead showing which way the end goes), the steps written out, Kamo's memory trick, and Tie it! / Next level.
    /// Portrait: header, diagrams, notes and buttons stacked. Landscape: diagrams on the left, the rest in a column.
    /// </summary>
    public class KnotLessonScreen : MonoBehaviour
    {
        private const float FramePad = 0.9f, FrameGap = 0.7f;

        private KnotStage _stage;
        private KnotGeometry _g;
        private readonly KnotView[] _frames = new KnotView[4];
        private Mesh _panels;
        private readonly RectTransform[] _badges = new RectTransform[4];
        private RectTransform _header, _diagrams, _notes, _tie, _next;
        private Action _onTie, _onNext;
        private string _tieLabel = "Tie it!", _nextLabel = "Next level", _status;

        /// <summary>The header's height: taller when it carries the Knot Log's status line.</summary>
        private float HeaderH => string.IsNullOrEmpty(_status) ? 190 : 230;
        private Vector2[] _frameOffsets = new Vector2[4];
        private Vector2 _frameSize;

        public static KnotLessonScreen Open(Camera cam, KnotDef def, Action onTie, Action onNext) =>
            Open(cam, def, "Tie it!", onTie, "Next level", onNext, null);

        /// <summary>
        /// The same page in the Knot Log: other button labels (e.g. "Tie from memory" / "Back") and a status line
        /// (Mastered, best time) under the knot's name.
        /// </summary>
        public static KnotLessonScreen Open(Camera cam, KnotDef def, string tieLabel, Action onTie, string nextLabel, Action onNext, string status)
        {
            var stage = KnotStage.Create("Knot lesson", cam);
            var screen = stage.gameObject.AddComponent<KnotLessonScreen>();
            screen._stage = stage;
            screen._onTie = onTie;
            screen._onNext = onNext;
            screen._tieLabel = tieLabel;
            screen._nextLabel = nextLabel;
            screen._status = status;
            screen.Build(def);
            return screen;
        }

        private void Build(KnotDef def)
        {
            _g = new KnotGeometry(def);
            var info = def.Info;
            var safe = _stage.Safe;

            // Header: the knot's name, its Japanese name and its use aboard.
            var head = Ui.InkPanel("Header", safe, Art.Panel);
            _header = Ui.RootOf(head);
            var name = Ui.Text("Name", head.transform, info.Name.ToUpperInvariant(), 60, Art.Red);
            // One line always: long names ("Round turn and two half hitches") get a smaller size rather than wrapping.
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMax = TypeScale.Hero;
            name.fontSizeMin = TypeScale.Body;
            Ui.Place((RectTransform)name.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(900, 74));
            string subLine = $"{info.Japanese}  ·  {info.Use}";
            var sub = Ui.Text("Sub", head.transform, subLine, 32, Art.SubText);
            // One line too, sized to whatever width the header has (portrait, landscape, TV).
            sub.enableAutoSizing = true;
            sub.fontSizeMax = TypeScale.Caption + 4;
            sub.fontSizeMin = 20;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Place((RectTransform)sub.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(900, 80));
            ((RectTransform)name.transform).anchorMin = new Vector2(0, 1);
            ((RectTransform)name.transform).anchorMax = new Vector2(1, 1);
            ((RectTransform)name.transform).sizeDelta = new Vector2(-40, 74);
            ((RectTransform)sub.transform).anchorMin = new Vector2(0, 1);
            ((RectTransform)sub.transform).anchorMax = new Vector2(1, 1);
            ((RectTransform)sub.transform).sizeDelta = new Vector2(-40, 80);
            // The Knot Log's status ("Tie it from memory...", "Mastered") on a line of its own, in blue.
            if (!string.IsNullOrEmpty(_status))
            {
                var status = Ui.Text("Status", head.transform, _status, TypeScale.Caption, Art.Blue);
                status.textWrappingMode = TextWrappingModes.NoWrap;
                status.fontSizeMin = TypeScale.Overline;
                Ui.Place((RectTransform)status.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(900, 44));
                ((RectTransform)status.transform).anchorMin = new Vector2(0, 1);
                ((RectTransform)status.transform).anchorMax = new Vector2(1, 1);
                ((RectTransform)status.transform).sizeDelta = new Vector2(-40, 44);
            }

            _diagrams = UiFactory.Rect("Diagrams", safe, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);

            // Notes: the four steps, then Kamo's trick.
            var notes = Ui.InkPanel("Notes", safe, Art.Panel);
            _notes = Ui.RootOf(notes);
            var steps = new System.Text.StringBuilder();
            for (int i = 0; i < def.Steps.Count; i++)
                steps.Append(i + 1).Append(".  ").Append(def.Steps[i].Text).Append(i < def.Steps.Count - 1 ? "\n" : "");
            var stepText = Ui.Text("Steps", notes.transform, steps.ToString(), 32, Art.Ink, TextAnchor.UpperLeft);
            stepText.fontSizeMin = 20;
            var st = (RectTransform)stepText.transform;
            st.anchorMin = new Vector2(0, 0.42f); st.anchorMax = new Vector2(1, 1);
            st.offsetMin = new Vector2(28, 0); st.offsetMax = new Vector2(-24, -18);
            var kamo = Ui.Icon("kamo_happy", notes.transform, Color.white, 120);
            var kr = (RectTransform)kamo.transform;
            kr.anchorMin = kr.anchorMax = new Vector2(0, 0.21f);
            kr.anchoredPosition = new Vector2(80, 0);
            var trick = Ui.Text("Trick", notes.transform, $"Kamo's trick: “{def.Trick}”", 32, Art.Blue, TextAnchor.MiddleLeft);
            trick.fontSizeMin = 20;
            var tr = (RectTransform)trick.transform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(1, 0.42f);
            tr.offsetMin = new Vector2(150, 14); tr.offsetMax = new Vector2(-24, -6);

            _tie = Button(_tieLabel, Art.Red, () => { Close(); _onTie?.Invoke(); }, "icon_play");
            _next = Button(_nextLabel, Art.Panel, () => { Close(); _onNext?.Invoke(); }, null);

            // The four diagrams, each on a paper card.
            var b = _g.Bounds;
            _frameSize = new Vector2(b.width + FramePad * 2, b.height + FramePad * 2);
            for (int k = 0; k < 4; k++)
            {
                var go = new GameObject($"Step {k + 1}");
                go.transform.SetParent(transform, false);
                var view = go.AddComponent<KnotView>();
                view.Init(_g, 10);
                view.Laid = _g.StepEnd(k);
                view.FocusFrom = _g.StepStart(k);
                view.ShowArrow = k < 3;
                view.ShowEnd = false;
                view.Rebuild();
                _frames[k] = view;

                var badge = UiFactory.Rect($"Badge {k + 1}", safe, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66, 66));
                var disc = badge.gameObject.AddComponent<Image>();
                disc.sprite = UiFactory.Disc;
                disc.color = Art.Ink;
                disc.raycastTarget = false;
                var inner = UiFactory.Rect("Fill", badge, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UiFactory.Stretch(inner, 5);
                var fill = inner.gameObject.AddComponent<Image>();
                fill.sprite = UiFactory.Disc;
                fill.color = Art.Blue;
                fill.raycastTarget = false;
                Ui.Text("N", inner, (k + 1).ToString(), 38, Color.white);
                _badges[k] = badge;
            }
            var panels = new GameObject("Cards");
            panels.transform.SetParent(transform, false);
            _panels = new Mesh { name = "Lesson cards" };
            panels.AddComponent<MeshFilter>().sharedMesh = _panels;
            var mr = panels.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Material;
            mr.sortingOrder = 5;

            _stage.LayoutChanged += Layout;
            Layout();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_tie.gameObject);
            FocusKeeper.Add(gameObject, _stage.Safe, () => _tie ? _tie.gameObject : null, () => CardView.Current != null);
            Analytics.Event("knot_lesson_open", ("knot", def.Info.Name), ("index", def.Knot));
        }

        private RectTransform Button(string label, Color color, Action onClick, string icon)
        {
            var b = Ui.InkButton("Button_" + label, _stage.Safe, color, onClick);
            var rt = (RectTransform)b.transform;
            bool light = color == Art.Panel;
            var fill = rt.Find("Fill");
            var text = Ui.Text("Label", fill, label, 44, light ? Art.Ink : Color.white);
            if (icon != null)
            {
                var ic = Ui.Icon(icon, fill, Color.white, 52);
                var ir = (RectTransform)ic.transform;
                ir.anchorMin = ir.anchorMax = new Vector2(0, 0.5f);
                ir.anchoredPosition = new Vector2(56, 0);
                ((RectTransform)text.transform).offsetMin = new Vector2(70, 0);
            }
            return rt;
        }

        private void Layout()
        {
            Canvas.ForceUpdateCanvases();
            var safe = _stage.Safe.rect;
            float W = safe.width, H = safe.height;
            const float m = 28;
            if (!_stage.Landscape)
            {
                float cw = Mathf.Min(W - 2 * m, 1000);
                Ui.Place(_header, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -m), new Vector2(cw, HeaderH));
                float buttonsH = 120, notesH = Mathf.Clamp(H * 0.26f, 330, 440);
                Ui.Place(_tie, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-(cw * 0.25f + 8), m + 10), new Vector2(cw * 0.5f - 16, buttonsH));
                Ui.Place(_next, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(cw * 0.25f + 8, m + 10), new Vector2(cw * 0.5f - 16, buttonsH));
                Ui.Place(_notes, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, m + 10 + buttonsH + 36), new Vector2(cw, notesH));
                float top = m + HeaderH + 24, bottom = m + 10 + buttonsH + 36 + notesH + 24;
                Ui.Place(_diagrams, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(cw, H - top - bottom));
            }
            else
            {
                float colW = Mathf.Clamp(W * 0.38f, 560, 800);
                float x = W - m - colW;
                Ui.Place(_header, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -m), new Vector2(colW, HeaderH));
                float buttonsH = 116;
                Ui.Place(_tie, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, m + 10), new Vector2(colW * 0.5f - 10, buttonsH));
                Ui.Place(_next, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x + colW * 0.5f + 10, m + 10), new Vector2(colW * 0.5f - 10, buttonsH));
                float notesTop = m + HeaderH + 26, notesBottom = m + 10 + buttonsH + 30;
                Ui.Place(_notes, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -notesTop), new Vector2(colW, H - notesTop - notesBottom));
                Ui.Place(_diagrams, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(m, 0), new Vector2(x - 2 * m, H - 2 * m));
            }
            Canvas.ForceUpdateCanvases();
            PlaceFrames(KnotStage.ScreenRect(_diagrams));
        }

        /// <summary>Lays the four diagrams out in whichever grid (2 x 2, 4 across or 4 down) shows them largest.</summary>
        private void PlaceFrames(Rect screen)
        {
            int bestCols = 2;
            float bestPpu = 0;
            foreach (int cols in new[] { 1, 2, 4 })
            {
                int rows = 4 / cols;
                float w = cols * _frameSize.x + (cols - 1) * FrameGap, h = rows * _frameSize.y + (rows - 1) * FrameGap;
                float ppu = Mathf.Min(screen.width / w, screen.height / h);
                if (ppu > bestPpu) { bestPpu = ppu; bestCols = cols; }
            }
            int nRows = 4 / bestCols;
            var b = _g.Bounds;
            var mb = new MeshBuilder();
            for (int k = 0; k < 4; k++)
            {
                int col = k % bestCols, row = k / bestCols;
                var frameMin = new Vector2(col * (_frameSize.x + FrameGap), -(row + 1) * _frameSize.y - row * FrameGap);
                _frameOffsets[k] = frameMin + new Vector2(FramePad, FramePad) - b.min;
                _frames[k].Place(_frameOffsets[k]);
                var r = new Rect(frameMin, _frameSize);
                mb.Rect(new Rect(r.x + 0.1f, r.y - 0.12f, r.width, r.height), Art.WithAlpha(Art.Ink, 0.9f), Art.WithAlpha(Art.Ink, 0.9f));
                mb.Rect(new Rect(r.x - 0.06f, r.y - 0.06f, r.width + 0.12f, r.height + 0.12f), Art.Ink, Art.Ink);
                mb.Rect(r, Art.Plank, Art.Hex("F3CF9C"));
            }
            mb.ApplyTo(_panels);
            float totalW = bestCols * _frameSize.x + (bestCols - 1) * FrameGap;
            float totalH = nRows * _frameSize.y + (nRows - 1) * FrameGap;
            _stage.Fit(new Rect(0, -totalH, totalW, totalH), screen);
            for (int k = 0; k < 4; k++)
            {
                int col = k % bestCols, row = k / bestCols;
                var corner = new Vector2(col * (_frameSize.x + FrameGap), -row * (_frameSize.y + FrameGap));
                _stage.PinTo(_badges[k], corner, new Vector2(18, -18) * ScreenInfo.CanvasScale);
            }
        }

        private void Update()
        {
            if (NavInput.Back) { Close(); _onNext?.Invoke(); }
        }

        private bool _closed;

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_panels) Destroy(_panels);
            Destroy(gameObject);
        }
    }
}
