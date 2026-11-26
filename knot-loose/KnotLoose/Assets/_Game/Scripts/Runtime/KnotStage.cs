using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The space the knot lesson and Tie-it use instead of the board: a stretch of deck well away from the board, its own
    /// canvas above the HUD (inside the safe area), and the camera pointed at a part of it. Destroying the stage removes
    /// all of it; the caller then points the camera back at the board.
    /// </summary>
    public class KnotStage : MonoBehaviour
    {
        /// <summary>Where the stage sits in the world: far enough from the board that the two never share the screen.</summary>
        public static readonly Vector3 Origin = new Vector3(1000f, 0f, 0f);

        public Canvas Canvas { get; private set; }
        public RectTransform Safe { get; private set; }
        public BoardFx Fx { get; private set; }
        public event Action LayoutChanged;

        private Camera _cam;
        private Mesh _deck;
        private Vector2Int _laidOutFor;
        private Rect _laidOutSafe;

        /// <param name="harbour">The harbour view (sky, sea, islands, the pier) instead of a plain deck: the home screen.</param>
        public static KnotStage Create(string name, Camera cam, bool harbour = false)
        {
            var go = new GameObject(name);
            go.transform.position = Origin;
            var stage = go.AddComponent<KnotStage>();
            stage._cam = cam;
            stage.Build(name, harbour);
            return stage;
        }

        private void Build(string name, bool harbour)
        {
            var deck = new GameObject("Deck");
            deck.transform.SetParent(transform, false);
            _deck = new Mesh { name = "Stage deck" };
            var mb = new MeshBuilder();
            if (harbour) HarbourBackdrop(mb);
            else Planks(mb, 60f, 60f);
            mb.ApplyTo(_deck);
            deck.AddComponent<MeshFilter>().sharedMesh = _deck;
            var mr = deck.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Material;
            mr.sortingOrder = 0;

            var fx = new GameObject("Fx");
            fx.transform.SetParent(transform, false);
            Fx = fx.AddComponent<BoardFx>();

            Canvas = UiFactory.CreateCanvas(name + " UI");
            Canvas.sortingOrder = 20;
            Safe = UiFactory.Rect("Safe", Canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // The dim behind the stage's own cards spreads past the safe area; the stage itself takes no taps.
            UpdateSafe();
        }

        private void Update()
        {
            if (_laidOutFor.x != Screen.width || _laidOutFor.y != Screen.height || _laidOutSafe != ScreenInfo.SafeArea)
            {
                UpdateSafe();
                LayoutChanged?.Invoke();
            }
        }

        private void UpdateSafe()
        {
            _laidOutFor = new Vector2Int(Screen.width, Screen.height);
            var safe = _laidOutSafe = ScreenInfo.SafeArea;
            Canvas.GetComponent<OrientationScaler>().Apply();
            Safe.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            Safe.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            Safe.offsetMin = Safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
        }

        public bool Landscape => ScreenInfo.Landscape;

        private static void Planks(MeshBuilder mb, float far, float top)
        {
            const float plank = 1.5f, seam = 0.05f;
            var rng = new System.Random(7);
            for (float x = -far; x < far; x += plank)
            {
                var c = rng.Next(3) == 0 ? Art.PlankAlt : Art.Plank;
                mb.Rect(new Rect(x, -far, plank, top + far), c, c);
                mb.Rect(new Rect(x - seam * 0.5f, -far, seam, top + far), Art.Seam, Art.Seam);
                for (float y = top - 1f - (float)rng.NextDouble() * 6f; y > -far; y -= 5f + (float)rng.NextDouble() * 6f)
                    mb.Rect(new Rect(x, y, plank, seam), Art.Seam, Art.Seam);
            }
        }

        /// <summary>
        /// The home screen's view, in Direction A: sky with the sun and clouds, the Seto inland sea with its islands and a
        /// little sailing boat, and the pier in front (planks, rail, bollards with coiled rope). The horizon is at y = 2;
        /// <see cref="FitCover"/> frames it.
        /// </summary>
        private static void HarbourBackdrop(MeshBuilder mb)
        {
            const float far = 60f, horizon = 2f, rail = -2.2f;
            mb.Rect(new Rect(-far, horizon, far * 2, 16f), Art.SkyBottom, Art.SkyTop);
            mb.Rect(new Rect(-far, horizon + 16f, far * 2, far), Art.SkyTop, Art.SkyTop);
            // Sun with soft rings.
            var sun = new Vector2(3.6f, 9.5f);
            mb.Disc(sun, 2.4f, Art.WithAlpha(Color.white, 0.18f), 48);
            mb.Disc(sun, 1.7f, Art.WithAlpha(Color.white, 0.28f), 48);
            mb.Disc(sun, 1.1f, Art.Hex("FFF4C8"), 48);
            // Clouds: overlapping discs on a flat base.
            var white = Art.WithAlpha(Color.white, 0.95f);
            foreach (var (cx, cy, k) in new[] { (-4.2f, 8.4f, 1f), (5.8f, 6.6f, 0.8f), (-1f, 11.8f, 0.7f), (-7.5f, 5.6f, 0.6f) })
            {
                mb.Disc(new Vector2(cx - 0.9f * k, cy), 0.7f * k, white);
                mb.Disc(new Vector2(cx, cy + 0.35f * k), 0.95f * k, white);
                mb.Disc(new Vector2(cx + 0.95f * k, cy + 0.05f * k), 0.75f * k, white);
                mb.Strip(new[] { new Vector2(cx - 1.3f * k, cy - 0.3f * k), new Vector2(cx + 1.4f * k, cy - 0.3f * k) }, 0.8f * k, white);
            }
            // Islands on the horizon.
            foreach (var (cx, r, col) in new[] { (-6.5f, 2.6f, "9CCBC4"), (-2.2f, 1.6f, "9CCBC4"), (6.8f, 3.0f, "8DBFB5"), (2.4f, 1.2f, "8DBFB5") })
                mb.Disc(new Vector2(cx, horizon - r * 0.55f), r, Art.Hex(col), 48);
            // The sea, with light streaks.
            mb.Rect(new Rect(-far, rail, far * 2, horizon - rail), Art.Hex("2378C9"), Art.Hex("5FB3EA"));
            var rng = new System.Random(11);
            var streak = Art.WithAlpha(Color.white, 0.55f);
            for (int i = 0; i < 40; i++)
            {
                float x = (float)rng.NextDouble() * 24f - 12f, y = rail + 0.4f + (float)rng.NextDouble() * (horizon - rail - 0.6f);
                float w = 0.3f + (float)rng.NextDouble() * 0.9f;
                mb.Rect(new Rect(x, y, w, 0.06f), streak, streak);
            }
            // A little sailing boat.
            var boat = new Vector2(-3.6f, 0.2f);
            mb.Polygon(new[] { boat + new Vector2(-1.25f, 0.45f), boat + new Vector2(1.35f, 0.45f), boat + new Vector2(0.95f, -0.2f), boat + new Vector2(-0.95f, -0.2f) }, Art.Ink);
            mb.Polygon(new[] { boat + new Vector2(-1.1f, 0.38f), boat + new Vector2(1.2f, 0.38f), boat + new Vector2(0.88f, -0.12f), boat + new Vector2(-0.88f, -0.12f) }, Art.Red);
            mb.Rect(new Rect(boat.x - 0.05f, boat.y + 0.4f, 0.1f, 2.0f), Art.Ink, Art.Ink);
            mb.Polygon(new[] { boat + new Vector2(0.1f, 2.35f), boat + new Vector2(0.1f, 0.6f), boat + new Vector2(1.25f, 0.6f) }, Color.white);
            mb.Polygon(new[] { boat + new Vector2(-0.1f, 2.0f), boat + new Vector2(-0.1f, 0.65f), boat + new Vector2(-0.95f, 0.65f) }, Art.Hex("FFF3D6"));
            // The pier: planks from the rail down, the rail, and two bollards with coiled rope.
            Planks(mb, far, rail);
            mb.Rect(new Rect(-far, rail - 0.05f, far * 2, 0.42f), Art.Rail, Art.Rail);
            mb.Rect(new Rect(-far, rail + 0.3f, far * 2, 0.07f), Art.Ink, Art.Ink);
            foreach (var (x, y, coil) in new[] { (-4.6f, -5.2f, 0), (4.9f, -7.4f, 3) })
            {
                var c = new Vector2(x, y);
                mb.Disc(c + new Vector2(0.08f, -0.1f), 1.05f, Art.WithAlpha(Art.Ink, 0.22f));
                for (int k = 0; k < 3; k++)
                {
                    float r = 0.95f - k * 0.17f;
                    mb.Ring(c, r - 0.12f, r + 0.06f, Art.Ink);
                    mb.Ring(c, r - 0.08f, r + 0.02f, Art.Rope(coil));
                }
                mb.Disc(c, 0.5f, Art.Ink);
                mb.Disc(c, 0.43f, Art.Bollard);
                mb.Disc(c + new Vector2(-0.1f, 0.12f), 0.22f, Art.BollardTop);
            }
        }

        /// <summary>Fills the whole screen with the stage around <paramref name="centre"/>, <paramref name="height"/> units tall.</summary>
        public void FitCover(Vector2 centre, float height)
        {
            float ppu = Screen.height / height;
            float w = Screen.width / ppu;
            Fit(new Rect(centre.x - w * 0.5f, centre.y - height * 0.5f, w, height), new Rect(0, 0, Screen.width, Screen.height));
        }


        /// <summary>A rect in stage coordinates fills <paramref name="screenRect"/> (pixels) as large as it fits, centred.</summary>
        public void Fit(Rect stageRect, Rect screenRect)
        {
            float ppu = Mathf.Max(1f, Mathf.Min(screenRect.width / stageRect.width, screenRect.height / stageRect.height));
            _cam.orthographic = true;
            _cam.orthographicSize = Screen.height / ppu * 0.5f;
            var centre = (Vector2)Origin + stageRect.center;
            var offsetPx = screenRect.center - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var camPos = centre - offsetPx / ppu;
            _cam.transform.position = new Vector3(camPos.x, camPos.y, -10f);
        }

        /// <summary>A RectTransform's rect in screen pixels.</summary>
        public static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        public Vector2 StageToScreen(Vector2 p) => _cam.WorldToScreenPoint((Vector3)p + Origin);

        public Vector2 ScreenToStage(Vector2 screen)
        {
            var w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            return new Vector2(w.x, w.y) - (Vector2)Origin;
        }

        /// <summary>Pixels per stage unit at the current fit.</summary>
        public float PixelsPerUnit => Screen.height / (_cam.orthographicSize * 2f);

        /// <summary>Moves a UI element (anchored at the bottom-left of the safe area) over a point on the stage.</summary>
        public void PinTo(RectTransform rt, Vector2 stagePoint, Vector2 pixelOffset = default)
        {
            var screen = StageToScreen(stagePoint) + pixelOffset;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Safe, screen, null, out var local);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
        }

        /// <summary>The pointer this frame (mouse or touch): pressed now, held, released now, and where.</summary>
        public static (bool down, bool held, bool up, Vector2 pos) Pointer()
        {
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p == null) return (false, false, false, default);
            return (p.press.wasPressedThisFrame, p.press.isPressed, p.press.wasReleasedThisFrame, p.position.ReadValue());
#else
            return (Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0), Input.mousePosition);
#endif
        }

        public static bool OverUi() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>A Kamo banner like the HUD's: Kamo on the left, a title and a line of text.</summary>
        public static (RectTransform root, Text title, Text body, Image kamo) Banner(Transform parent)
        {
            var fill = Ui.InkPanel("Banner", parent, Art.Panel);
            var root = Ui.RootOf(fill);
            var kamo = Ui.Icon("kamo_happy", fill.transform, Color.white, 150);
            var title = Ui.Text("Title", fill.transform, "", 34, Art.SubText, TextAnchor.MiddleLeft);
            var body = Ui.Text("Body", fill.transform, "", 44, Art.Ink, TextAnchor.UpperLeft);
            body.resizeTextMinSize = 24;
            // Shrink to fit rather than spill into each other in a narrow column.
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.resizeTextMinSize = 18;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            return (root, title, body, kamo);
        }

        public static void LayoutBanner(RectTransform root, Text title, Text body, Image kamo, float w, float h)
        {
            Ui.Place((RectTransform)kamo.transform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Min(100, h * 0.42f), 0), Vector2.one * Mathf.Min(150, h * 0.8f));
            float left = Mathf.Min(w < 700 ? 170 : 200, h * 0.85f);
            Ui.Place((RectTransform)title.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -14), new Vector2(w - left - 30, 46));
            Ui.Place((RectTransform)body.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -62), new Vector2(w - left - 30, h - 80));
        }

        public static void SetKamo(Image kamo, string name)
        {
            var tex = Resources.Load<Texture2D>("UI/" + Cosmetics.Resolve(name));
            if (tex) kamo.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void OnDestroy()
        {
            if (_deck) Destroy(_deck);
            if (Canvas) Destroy(Canvas.gameObject);
        }
    }
}
