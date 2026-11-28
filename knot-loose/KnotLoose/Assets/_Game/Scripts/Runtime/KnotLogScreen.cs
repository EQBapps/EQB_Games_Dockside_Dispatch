using System;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The Knot Log (GDD: "Knot Log"): all 24 knots, one port at a time (a tab per port). Each knot's tile shows its
    /// diagram once learned, its English and Japanese names, and Mastered (the gold stamp) with the best time; knots not
    /// learned yet show where they are met. A learned knot opens its page (the lesson, with Tie from memory).
    /// Portrait: 2 tiles across, 3 down. Landscape: 3 across, 2 down.
    /// </summary>
    public class KnotLogScreen : MonoBehaviour
    {
        private KnotStage _stage;
        private Action<KnotDef> _onKnot;
        private Action _onBack;
        private int _port;
        private RectTransform _header, _back;
        private readonly RectTransform[] _tabs = new RectTransform[4];
        private readonly RectTransform[] _tiles = new RectTransform[6];
        private readonly RectTransform[] _diagramAreas = new RectTransform[6];
        private readonly KnotView[] _views = new KnotView[6];
        private readonly bool[] _learned = new bool[6];
        private Mesh _cards;

        public static KnotLogScreen Open(Camera cam, int port, Action<KnotDef> onKnot, Action onBack)
        {
            var stage = KnotStage.Create("Knot Log", cam);
            var screen = stage.gameObject.AddComponent<KnotLogScreen>();
            screen._stage = stage;
            screen._port = Mathf.Clamp(port, 0, Curriculum.Ports.Length - 1);
            screen._onKnot = onKnot;
            screen._onBack = onBack;
            screen.Build();
            return screen;
        }

        /// <summary>The level where a knot is untied (the inverse of <see cref="Curriculum.KnotIndex"/>).</summary>
        public static int KnotLevel(int knot)
        {
            for (int level = 1; level <= Curriculum.LaunchLevels; level++)
                if (Curriculum.KnotIndex(level) == knot) return level;
            return -1;
        }

        private void Build()
        {
            var safe = _stage.Safe;
            var head = Ui.InkPanel("Header", safe, Art.Panel);
            _header = Ui.RootOf(head);
            var t = Ui.Text("Title", head.transform, "KNOT LOG", 56, Art.Red);
            var tr = (RectTransform)t.transform;
            tr.anchorMin = new Vector2(0, 0.45f); tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(20, 0); tr.offsetMax = new Vector2(-20, -8);
            int mastered = 0;
            for (int k = 0; k < Curriculum.Knots; k++) if (SaveData.KnotMastered(k)) mastered++;
            var s = Ui.Text("Sub", head.transform, $"{SaveData.KnotsLearned()} of {Curriculum.Knots} learned   ·   {mastered} mastered", 32, Art.SubText);
            var sr = (RectTransform)s.transform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = new Vector2(1, 0.48f); sr.offsetMin = new Vector2(20, 12); sr.offsetMax = new Vector2(-20, 0);

            var back = Ui.InkButton("Back", safe, Art.Panel, () => { Close(); _onBack?.Invoke(); });
            _back = (RectTransform)back.transform;
            Ui.Text("Label", _back.Find("Fill"), "Back", 40, Art.Ink);

            for (int p = 0; p < 4; p++)
            {
                int port = p;
                var b = Ui.InkButton("Port" + p, safe, p == _port ? Art.Blue : Art.Panel, () => ShowPort(port));
                _tabs[p] = (RectTransform)b.transform;
                Ui.Text("Label", _tabs[p].Find("Fill"), Curriculum.Ports[p], 30, p == _port ? Color.white : Art.Ink);
            }
            BuildTiles();
            _stage.LayoutChanged += Layout;
            Layout();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_tiles[0].gameObject);
            FocusKeeper.Add(gameObject, _stage.Safe, () => _tiles[0] ? _tiles[0].gameObject : null, () => CardView.Current != null);
            Analytics.Event("knot_log_open", ("port", _port), ("learned", SaveData.KnotsLearned()));
        }

        private void ShowPort(int port)
        {
            if (port == _port) return;
            _port = port;
            for (int p = 0; p < 4; p++)
            {
                var fill = _tabs[p].Find("Fill");
                fill.GetComponent<Image>().color = p == _port ? Art.Blue : Art.Panel;
                fill.Find("Label").GetComponent<TMP_Text>().color = p == _port ? Color.white : Art.Ink;
            }
            for (int i = 0; i < 6; i++)
            {
                if (_tiles[i]) Destroy(_tiles[i].gameObject);
                if (_views[i]) Destroy(_views[i].gameObject);
                _views[i] = null;
            }
            BuildTiles();
            Layout();
        }

        private void BuildTiles()
        {
            for (int t = 0; t < 6; t++)
            {
                int i = t;
                int knot = _port * 6 + i;
                var info = KnotCatalog.Get(knot);
                var def = KnotLibrary.Get(knot);
                bool learned = def != null && SaveData.KnotLearned(knot);
                // Untied on its level but not tied yet: shown with its diagram, a tap away from its lesson.
                bool untied = def != null && SaveData.KnotUntied(knot);
                bool mastered = learned && SaveData.KnotMastered(knot);
                var b = Ui.InkButton("Knot" + knot, _stage.Safe, untied ? Art.Panel : Art.Track, () =>
                {
                    if (!untied) { Sfx.Play("blocked", 0.4f); StartCoroutine(Tween.Shake(_tiles[i], 10f, 0.3f)); return; }
                    Close();
                    _onKnot?.Invoke(def);
                });
                var tile = _tiles[i] = (RectTransform)b.transform;
                var fill = tile.Find("Fill");
                // The card itself is drawn on the stage (under the knot diagram); the UI keeps the text and the tap.
                _learned[i] = untied;
                foreach (var part in new[] { "Shadow", "Border", "Fill" })
                    tile.Find(part).GetComponent<Image>().color = Color.clear;
                var name = Ui.Text("Name", fill, info.Name, TypeScale.Body, untied ? Art.Ink : Art.SubText);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.fontSizeMin = TypeScale.Overline;
                Place(name, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 58), new Vector2(-14, 104));
                int level = KnotLevel(knot);
                string line = learned ? (mastered ? $"{info.Japanese}  ·  best {SaveData.KnotBestTime(knot)} s" : info.Japanese)
                    : untied ? "Tie it to learn it"
                    : def == null ? "In a later update" : level > 0 ? $"Untie it on level {level}" : info.Japanese;
                var sub = Ui.Text("Sub", fill, line, TypeScale.Overline, untied && !learned ? Art.Blue : Art.SubText, TextAnchor.MiddleCenter, false);
                Place(sub, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 14), new Vector2(-14, 58));
                var area = UiFactory.Rect("Diagram", fill, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                area.offsetMin = new Vector2(14, 108); area.offsetMax = new Vector2(-14, -14);
                _diagramAreas[i] = area;
                if (mastered)
                {
                    // The gold Mastered stamp, tilted like a hanko.
                    var stamp = Ui.InkPanel("Mastered", fill, Art.Gold);
                    var sroot = Ui.RootOf(stamp);
                    Ui.Place(sroot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(190, 64));
                    sroot.localRotation = Quaternion.Euler(0, 0, 8);
                    Ui.Text("Label", stamp.transform, "MASTERED", 28, Art.Ink);
                }
                if (untied)
                {
                    var go = new GameObject("Knot " + knot);
                    go.transform.SetParent(transform, false);
                    var view = go.AddComponent<KnotView>();
                    view.Init(new KnotGeometry(def), 10);
                    _views[i] = view;
                }
                else
                {
                    // A quiet "not yet": a ringed disc with a question mark, the name and how to unlock it below.
                    var ring = UiFactory.Rect("Locked", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(116, 116));
                    var ri = ring.gameObject.AddComponent<Image>();
                    ri.sprite = UiFactory.Disc; ri.color = Art.WithAlpha(Art.SubText, 0.35f); ri.raycastTarget = false;
                    var inner = UiFactory.Rect("Fill", ring, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    UiFactory.Stretch(inner, 7);
                    var ii = inner.gameObject.AddComponent<Image>();
                    ii.sprite = UiFactory.Disc; ii.color = Art.WithAlpha(Color.white, 0.55f); ii.raycastTarget = false;
                    var q = Ui.Text("Mark", inner, def == null ? "…" : "?", TypeScale.Title, Art.WithAlpha(Art.SubText, 0.8f));
                    UiFactory.Stretch((RectTransform)q.transform);
                }
            }
        }

        private static void Place(Component c, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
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
            bool land = _stage.Landscape;
            float cw = land ? W - 2 * m : Mathf.Min(W - 2 * m, 1000);
            float backW = 190;
            Ui.Place(_back, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-cw * 0.5f + backW * 0.5f, -m), new Vector2(backW, 150));
            Ui.Place(_header, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(backW * 0.5f + 12, -m), new Vector2(cw - backW - 24, 150));
            float tabsY = m + 150 + 28, tabH = 90, gap = 14;
            float tabW = (cw - gap * 3) / 4;
            for (int p = 0; p < 4; p++)
                Ui.Place(_tabs[p], new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(-cw * 0.5f + p * (tabW + gap), -tabsY), new Vector2(tabW, tabH));
            int cols = land ? 3 : 2, rows = 6 / cols;
            float top = tabsY + tabH + 30, avail = H - top - m;
            float tileW = (cw - gap * 2 * (cols - 1)) / cols, tileH = (avail - gap * 2 * (rows - 1)) / rows;
            for (int i = 0; i < 6; i++)
            {
                int c = i % cols, r = i / cols;
                Ui.Place(_tiles[i], new Vector2(0.5f, 1), new Vector2(0, 1),
                    new Vector2(-cw * 0.5f + c * (tileW + gap * 2), -(top + r * (tileH + gap * 2))), new Vector2(tileW, tileH));
            }
            Canvas.ForceUpdateCanvases();
            // The stage is 1 unit per 100 pixels, so each diagram can be sized to its tile.
            _stage.Fit(new Rect(0, 0, Screen.width / 100f, Screen.height / 100f), new Rect(0, 0, Screen.width, Screen.height));
            var mb = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                var r = KnotStage.ScreenRect(_tiles[i]);
                var card = new Rect(r.x / 100f, r.y / 100f, r.width / 100f, r.height / 100f);
                float b7 = Ui.Border * _stage.Canvas.scaleFactor / 100f, drop = Ui.ShadowDrop * _stage.Canvas.scaleFactor / 100f;
                mb.Rect(new Rect(card.x, card.y - drop, card.width, card.height), Art.Ink, Art.Ink);
                mb.Rect(card, Art.Ink, Art.Ink);
                var face = new Rect(card.x + b7, card.y + b7, card.width - 2 * b7, card.height - 2 * b7);
                mb.Rect(face, _learned[i] ? Art.Hex("FFF8EC") : Art.Track, _learned[i] ? Color.white : Art.Track);
            }
            if (_cards == null)
            {
                _cards = new Mesh { name = "Knot Log cards" };
                var go = new GameObject("Cards");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _cards;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Art.Material;
                mr.sortingOrder = 5;
            }
            mb.ApplyTo(_cards);
            for (int i = 0; i < 6; i++)
            {
                var view = _views[i];
                if (view == null) continue;
                var rect = KnotStage.ScreenRect(_diagramAreas[i]);
                var b = view.G.Bounds;
                float k = Mathf.Min(rect.width / 100f / (b.width + 1.2f), rect.height / 100f / (b.height + 1.2f));
                var centre = new Vector2(rect.center.x / 100f, rect.center.y / 100f);
                view.Tight = k;
                view.Place(centre - b.center);
                view.Rebuild();
            }
        }

        private void Update()
        {
            if (NavInput.Back) { Close(); _onBack?.Invoke(); }
        }

        private bool _closed;

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_cards) Destroy(_cards);
            Destroy(gameObject);
        }
    }
}
