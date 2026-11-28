using System;
using UnityEngine;
using TMPro;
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
        private int _port = -1;   // the home screen's port, or -1 for a plain deck
        // The home screen's moving parts: the boat (its own mesh, so it can bob) and the sea's wave crests and glints.
        private Mesh _boat, _water;
        private Transform _boatT;
        private readonly MeshBuilder _waterMb = new MeshBuilder();
        private HarbourScene _scene;
        private Art.PortLook _look;
        private Vector2Int _laidOutFor;
        private Rect _laidOutSafe;

        /// <param name="harbour">The harbour view (sky, sea, islands, the pier) instead of a plain deck: the home screen.</param>
        /// <param name="port">Which port's harbour (0..3), for the home screen.</param>
        public static KnotStage Create(string name, Camera cam, bool harbour = false, int port = 0)
        {
            var go = new GameObject(name);
            go.transform.position = Origin;
            var stage = go.AddComponent<KnotStage>();
            stage._cam = cam;
            stage.Build(name, harbour, port);
            return stage;
        }

        private void Build(string name, bool harbour, int port)
        {
            var deck = new GameObject("Deck");
            deck.transform.SetParent(transform, false);
            _deck = new Mesh { name = "Stage deck" };
            var mb = new MeshBuilder();
            if (!harbour) Planks(mb, 60f, 60f);
            mb.ApplyTo(_deck);
            deck.AddComponent<MeshFilter>().sharedMesh = _deck;
            var mr = deck.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Art.Material;
            mr.sortingOrder = 0;
            if (harbour)
            {
                _port = port;
                _water = Layer("Water", 1, out _);
                _boat = Layer("Boat", 2, out _boatT);
                DrawHarbour(HarbourScene.Default);
            }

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
            if (_port >= 0) AnimateHarbour();
        }

        private Mesh Layer(string name, int order, out Transform t)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            t = go.transform;
            var mesh = new Mesh { name = "Stage " + name };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Art.Material;
            r.sortingOrder = order;
            return mesh;
        }

        /// <summary>
        /// The harbour's gentle motion: small wave crests that swell and fade as they drift, glints sliding across the sea,
        /// the boat bobbing and rocking on its waterline, and by day a gull gliding over now and then. With Reduce Motion
        /// it all holds still (the crests drawn once, half faded).
        /// </summary>
        private void AnimateHarbour()
        {
            if (_water == null) return;
            bool still = MotionPrefs.Reduced;
            float t = still ? 0f : Time.time;
            var s = _scene;
            const float horizon = 2f, rail = -2.2f;
            _waterMb.Clear();
            float left = s.View.xMin - 1f, width = s.View.width + 2f;
            var crest = Color.Lerp(_look.SeaLight, Color.white, _look.Night ? 0.25f : 0.65f);
            for (int i = 0; i < 28; i++)
            {
                float depth = (i * 0.618f) % 1f;   // 0 by the horizon .. 1 by the pier
                float y = Mathf.Lerp(horizon - 0.3f, rail + 0.5f, depth);
                float size = Mathf.Lerp(0.16f, 0.4f, depth);
                float speed = Mathf.Lerp(0.04f, 0.12f, depth) * (i % 3 == 0 ? -0.7f : 1f);
                float x = left + Mathf.Repeat(i * 1.37f + t * speed, width);
                if (OnBreakwater(x, y)) continue;
                float life = 0.5f + 0.5f * Mathf.Sin(t * 0.7f + i * 1.9f);   // each crest swells and fades
                float a = still ? 0.4f : life * 0.75f;
                if (a < 0.06f) continue;
                float h = size * (0.22f + 0.16f * life);
                var pts = new Vector2[5];
                for (int k = 0; k < 5; k++)
                {
                    float u = k / 4f;
                    pts[k] = new Vector2(x - size + u * size * 2f, y + h * Mathf.Sin(Mathf.PI * u));
                }
                _waterMb.Strip(pts, Mathf.Lerp(0.04f, 0.07f, depth), Art.WithAlpha(crest, a));
            }
            if (!still)
            {
                for (int i = 0; i < 14; i++)
                {
                    float x = left + Mathf.Repeat(i * 2.3f + t * (0.12f + (i % 4) * 0.04f), width);
                    float y = Mathf.Lerp(horizon - 0.2f, rail + 0.4f, (i * 0.37f) % 1f);
                    if (OnBreakwater(x, y)) continue;
                    float a = 0.25f + 0.3f * Mathf.Sin(t * 1.3f + i);
                    if (a <= 0f) continue;
                    var g = Art.WithAlpha(_look.Streak, a);
                    _waterMb.Rect(new Rect(x, y, 0.25f + (i % 3) * 0.18f, 0.05f), g, g);
                }
                // A gull gliding across the open sky every so often (not at night).
                float cycle = Mathf.Repeat(t + 4f, 18f);
                if (!_look.Night && cycle < 11f)
                {
                    var g = new Vector2(s.View.xMin - 1f + cycle / 11f * (s.View.width + 2f), horizon + 1.3f + Mathf.Sin(t * 0.8f) * 0.25f);
                    float flap = 0.16f * Mathf.Sin(t * 5.5f);
                    var wing = new[] { g + new Vector2(-0.4f, 0.12f + flap), g + new Vector2(-0.14f, 0.12f), g, g + new Vector2(0.14f, 0.12f), g + new Vector2(0.4f, 0.12f + flap) };
                    _waterMb.Strip(wing, 0.07f, Art.WithAlpha(Art.Ink, 0.75f));
                }
            }
            _waterMb.ApplyTo(_water);
            if (_boatT != null)
            {
                _boatT.localPosition = new Vector3(s.Boat.x, s.Boat.y + 0.05f * Mathf.Sin(t * 1.2f), 0f);
                _boatT.localRotation = Quaternion.Euler(0f, 0f, 1.4f * Mathf.Sin(t * 0.9f + 0.6f));
            }
        }

        /// <summary>The breakwater's wall and blocks (no crests across them).</summary>
        private bool OnBreakwater(float x, float y)
        {
            var l = _scene.Light;
            bool along = _scene.LightDir > 0 ? x > l.x - 0.5f : x < l.x + 0.5f;
            return along && y > l.y - 0.75f && y < l.y + 0.2f;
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
        /// Where the home screen's harbour puts its sun (or moon), boat, landmark and harbour light, in stage units (the
        /// horizon is at y = 2). <see cref="HarbourScreen"/> chooses them from the sky and sea its logo and cards leave
        /// open, for the screen's shape, and redraws the harbour with <see cref="DrawHarbour"/>.
        /// </summary>
        public struct HarbourScene
        {
            public DayPhase Phase;
            /// <summary>The part of the stage on screen.</summary>
            public Rect View;
            /// <summary>The sun's (or moon's) centre and radius.</summary>
            public Vector2 Sun;
            public float SunSize;
            /// <summary>The boat's and the landmark's (torii, whale) middles, and the harbour light's foot.</summary>
            public Vector2 Boat, Landmark, Light;
            /// <summary>Which way the breakwater runs from its light: +1 off to the right, -1 to the left.</summary>
            public float LightDir;

            /// <summary>A phone held upright (until the screen lays itself out).</summary>
            public static HarbourScene Default => new HarbourScene
            {
                Phase = DayClock.Current, View = new Rect(-6.2f, -10.5f, 12.4f, 22f), Sun = new Vector2(-4.9f, 8.6f), SunSize = 0.85f,
                Boat = new Vector2(-3.7f, 0.1f), Landmark = new Vector2(1.0f, -0.7f), Light = new Vector2(3.4f, 0.75f), LightDir = 1f,
            };
        }

        /// <summary>Redraws the home screen's harbour (no effect on a plain deck).</summary>
        public void DrawHarbour(HarbourScene scene)
        {
            if (_port < 0) return;
            _scene = scene;
            _look = Art.Look(_port, scene.Phase);
            var mb = new MeshBuilder();
            HarbourBackdrop(mb, _port, scene);
            mb.ApplyTo(_deck);
            // The boat is drawn round its own waterline, so it bobs and rocks in place.
            var boat = new MeshBuilder();
            HarbourArt.Boat(boat, _look, Vector2.zero, 1f);
            boat.ApplyTo(_boat);
            AnimateHarbour();
        }

        /// <summary>
        /// The home screen's view of the player's port (GDD: "Places") at the player's time of day (<see cref="DayClock"/>),
        /// in Direction A: the sky with the sun or the moon, clouds and gulls, the islands in two layers, the sea with its
        /// glints, the port's landmark (Seto's torii, Lantern Bay's paper lanterns, Kujira Point's whale, Hoshi Reef's
        /// shallows), its harbour light on a breakwater, the port's own boat, and the pier in front (planks, rail,
        /// bollards with coiled rope).
        /// </summary>
        private static void HarbourBackdrop(MeshBuilder mb, int port, HarbourScene scene)
        {
            const float far = 60f, horizon = 2f, rail = -2.2f;
            var look = Art.Look(port, scene.Phase);
            look.SunSize = scene.SunSize;
            var view = scene.View;
            HarbourArt.Sky(mb, look, horizon, -far, far, scene.Sun, 5 + port);
            // Clouds (more under an overcast sky), never across the sun's face; gulls by day.
            var clouds = look.Overcast
                ? new[] { (-4.2f, 8.4f, 1.3f), (3.4f, 9.6f, 1.4f), (5.8f, 6.6f, 1.1f), (-1f, 11.8f, 1.2f), (-7.5f, 5.6f, 1f), (0.6f, 6.2f, 0.9f), (-5.6f, 11f, 1.1f), (8.6f, 9.2f, 1.2f) }
                : new[] { (-4.2f, 8.4f, 1f), (5.8f, 6.6f, 0.8f), (-1f, 11.8f, 0.7f), (-7.5f, 5.6f, 0.6f), (8.8f, 8.8f, 0.8f) };
            var cloud = look.Night ? Art.WithAlpha(look.Cloud, 0.5f) : look.Cloud;
            foreach (var (cx, cy, k) in clouds)
            {
                if (Vector2.Distance(new Vector2(cx, cy), scene.Sun) < scene.SunSize + 1.6f * k) continue;
                HarbourArt.Cloud(mb, new Vector2(cx, cy), k, cloud);
            }
            if (!look.Night)
                foreach (var (gx, gy, k) in new[] { (-5.4f, 4.6f, 1f), (-4.5f, 5.1f, 0.8f), (5.6f, 6.1f, 0.7f) })
                    if (Vector2.Distance(new Vector2(gx, gy), scene.Sun) > scene.SunSize + 0.5f) HarbourArt.Gull(mb, new Vector2(gx, gy), k);
            if (look.Lanterns)
            {
                // Strings of paper lanterns across the sky, under the top bar on either side of the logo.
                HarbourArt.Lanterns(mb, new Vector2(view.xMin - 1f, view.yMax - 1.3f), new Vector2(view.xMin + view.width * 0.28f, view.yMax - 1.6f), 4, 0.55f);
                HarbourArt.Lanterns(mb, new Vector2(view.xMax - view.width * 0.26f, view.yMax - 1.8f), new Vector2(view.xMax + 1f, view.yMax - 1.2f), 4, 0.55f);
            }
            HarbourArt.Islands(mb, look, horizon, -14f, 14f, 3 + port);
            HarbourArt.Sea(mb, look, rail, horizon, -14f, 14f, 11, scene.Sun.x);
            mb.Rect(new Rect(-far, rail, far - 14f, horizon - rail), look.SeaDeep, look.SeaLight);
            mb.Rect(new Rect(14f, rail, far - 14f, horizon - rail), look.SeaDeep, look.SeaLight);
            HarbourArt.Shallows(mb, look, horizon);
            // The harbour light on its breakwater (red at Seto and Kujira Point, white at Lantern Bay and Hoshi Reef).
            HarbourArt.Breakwater(mb, look, scene.Light, scene.LightDir, 1f, port % 2 == 0);
            if (look.Torii) HarbourArt.Torii(mb, scene.Landmark);
            if (look.Whale) HarbourArt.WhaleTail(mb, scene.Landmark + new Vector2(0f, 0.3f), 1.1f);
            // (The boat is its own layer: see DrawHarbour.)
            // The pier: planks from the rail down, the rail, and two bollards with coiled rope in the bottom corners
            // (beside the cards in landscape; the cards cover them on a phone).
            Planks(mb, far, rail);
            mb.Rect(new Rect(-far, rail - 0.05f, far * 2, 0.42f), Art.Rail, Art.Rail);
            mb.Rect(new Rect(-far, rail + 0.3f, far * 2, 0.07f), Art.Ink, Art.Ink);
            var coils = new[]
            {
                (new Vector2(view.xMin + 0.9f, Mathf.Min(rail - 1.4f, view.yMin + 1.1f)), 0),
                (new Vector2(view.xMax - 0.9f, Mathf.Min(rail - 1.6f, view.yMin + 0.8f)), 3),
            };
            foreach (var (c, coil) in coils)
            {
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
        public static (RectTransform root, TMP_Text title, TMP_Text body, Image kamo) Banner(Transform parent)
        {
            var fill = Ui.InkPanel("Banner", parent, Art.Panel);
            var root = Ui.RootOf(fill);
            var kamo = Ui.Icon("kamo_happy", fill.transform, Color.white, 150);
            var title = Ui.Text("Title", fill.transform, "", 34, Art.SubText, TextAnchor.MiddleLeft);
            var body = Ui.Text("Body", fill.transform, "", 44, Art.Ink, TextAnchor.UpperLeft);
            body.fontSizeMin = 24;
            // Shrink to fit rather than spill into each other in a narrow column.
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.textWrappingMode = TextWrappingModes.Normal;
            title.fontSizeMin = 18;
            body.overflowMode = TextOverflowModes.Ellipsis;
            return (root, title, body, kamo);
        }

        public static void LayoutBanner(RectTransform root, TMP_Text title, TMP_Text body, Image kamo, float w, float h)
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
            if (_boat) Destroy(_boat);
            if (_water) Destroy(_water);
            if (Canvas) Destroy(Canvas.gameObject);
        }
    }
}
