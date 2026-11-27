using System.Collections;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KnotLoose
{
    /// <summary>
    /// Runs a level: builds the board and HUD, turns taps (or the remote's cursor) into pulls, plays the results back,
    /// and handles hearts, boosters, the hint, and the win, lose and pause cards.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        private const float HintAfter = 12f;

        private Camera _cam;
        private BoardView _board;
        private BoardFx _fx;
        private HudView _hud;
        private RectTransform _pointer;   // level 1: a bouncing pointer over the rope to pull
        private GameSession _session;
        private LevelData _level;
        private int _levelNumber;
        private float _lastMove;
        private int _hinted = -1;
        private int _peeked = -1;
        private bool _snipArmed;
        private int _pulls;            // successful pulls this level (for the rising swish)
        private int _focus = -1;       // rope under the remote / keyboard cursor
        private bool _ending;
        private Vector2 _lastScreen;
        private MonoBehaviour _knotScreen;   // the knot lesson or Tie-it, while one is open
        private readonly Dictionary<int, (RectTransform root, TMPro.TMP_Text text)> _wetBadges = new Dictionary<int, (RectTransform, TMPro.TMP_Text)>();

        public static GameController Instance { get; private set; }
        public GameSession Session => _session;
        public BoardView Board => _board;
        public HudView Hud => _hud;

        public void Init(Camera cam)
        {
            Instance = this;
            _cam = cam;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Art.SkyBottom;
            _board = new GameObject("Board").AddComponent<BoardView>();
            _fx = new GameObject("BoardFx").AddComponent<BoardFx>();
            _hud = new GameObject("HUD").AddComponent<HudView>();
            _hud.Build();
            _hud.Paused += OpenPause;
            _hud.BoosterPressed += OnBooster;
            _hud.LayoutChanged += FitBoard;
            BuildPointer();
            bool returning = SaveData.Level > 1;
            if (returning && !Privacy.NeedsGdprAnswer) ShowHome();
            else StartLevel(SaveData.Level);
            // Players in the EEA, the UK and Switzerland are asked once before any ads load (LevelPlayInitializer waits).
            if (Privacy.NeedsGdprAnswer) AskAdConsent();
            Premium.Init();
            Notifications.Init();
            GameServices.Init();
        }

        /// <summary>Where cards open: the knot screen's canvas while one is up, otherwise the HUD.</summary>
        private Transform CardParent => _knotScreen != null ? _knotScreen.GetComponent<KnotStage>().Safe : _hud.CanvasRoot;

        private void AskAdConsent()
        {
            var card = CardView.Open(CardParent, "YOUR PRIVACY", Art.Blue);
            card.AddText("Ads keep Knot Loose free. Can our ad partners use data from this device to show ads that suit you? " +
                         "You can change this any time in Settings.", 32, Art.Ink, 190);
            void Answer(bool yes)
            {
                Privacy.GdprAnswer = yes ? 1 : 0;
                Analytics.Event("privacy_consent", ("gdpr", yes));
                CardView.Current?.Close();
            }
            card.AddButton("Yes, personalise ads", Art.Blue, () => Answer(true));
            card.AddButton("No, keep ads general", Art.Panel, () => Answer(false));
            card.AddButton("Privacy policy", Art.Panel, () => Application.OpenURL(Privacy.PolicyUrl));
        }

        // =====================================================================
        // Level flow
        // =====================================================================

        public void StartLevel(int number)
        {
            StopAllCoroutines();
            CardView.Current?.Close();
            CloseKnotScreen();
            _levelNumber = number;
            _level = LevelRepository.Get(number);
            _session = new GameSession(_level);
            _board.Build(_session.Board, _cam);
            _board.RefreshKnots(_session);
            _board.RefreshLinks(_session);
            BuildWetBadges();
            _pulls = 0;
            _snipArmed = false;
            _hinted = _peeked = _focus = -1;
            _ending = false;
            _lastMove = Time.time;

            _hud.SetLevel(number, Curriculum.Port(number), _level.hard);
            _hud.SetHearts(_session.Hearts);
            _hud.SetProgress(0, _session.Board.RopeCount);
            IntroduceBoosters(number);
            RefreshBoosters();
            ShowLevelBanner();
            FitBoard();
            Analytics.Event("level_start", ("level", number), ("ropes", _session.Board.RopeCount), ("hard", _level.hard));
        }

        private void ShowLevelBanner()
        {
            if (_levelNumber == 1)
                _hud.ShowBanner("Pull the ropes free!", $"{NavInput.Tap} a rope with nothing lying on top of it. Its arrow shows which way it slides.");
            else if (_levelNumber == 2)
                _hud.ShowBanner("Top rope first!", "Where two ropes cross, only the one on top can move.", "kamo_thinking");
            else if (_level.knot >= 0)
            {
                var knot = KnotCatalog.Get(_level.knot);
                _hud.ShowBanner($"Untie the {knot.Name}", $"{knot.Japanese} · Free the top rope first.");
            }
            else if (_levelNumber == Curriculum.PegsFrom)
                _hud.ShowBanner("Pegs!", "Pegs stay on the deck. A rope can't slide out past one.", "kamo_thinking");
            else if (_levelNumber == Curriculum.TiesFrom)
                _hud.ShowBanner("Tied ropes!", $"Two ropes are knotted together. {NavInput.Tap} one to loosen the knot first: it costs no heart.", "kamo_thinking");
            else if (_levelNumber == Curriculum.HatchesFrom)
                _hud.ShowBanner("Hatches!", "A hatch only lets a rope of its own colour slide through.", "kamo_thinking");
            else if (_levelNumber == Curriculum.LinksFrom)
                _hud.ShowBanner("Linked ropes!", "A cord ties two ropes. Pull one and it drags the other along, maybe into another rope's way. Pick your order.", "kamo_thinking");
            else if (_levelNumber == Curriculum.PulleysFrom)
                _hud.ShowBanner("Pulleys!", "A pulley ahead turns a rope round: it backs out tail first, so check the way behind it.", "kamo_thinking");
            else if (_levelNumber == Curriculum.TarpsFrom)
                _hud.ShowBanner("Tarps!", "A tarp hides the crossings under it. It lifts once a rope that runs under it is gone.", "kamo_thinking");
            else if (_levelNumber == Curriculum.WetFrom)
                _hud.ShowBanner("Wet ropes!", "The number counts your moves. Free a wet rope before it reaches 0, or it swells and costs a heart.", "kamo_thinking");
            else if (_level.hard)
                _hud.ShowBanner("Hard level!", "Take your time: there's no timer, only hearts.", "kamo_thinking");
            else
                _hud.HideBanner();
        }

        private void FitBoard()
        {
            if (_knotScreen != null) return;
            if (_board != null && _hud != null && _session != null) _board.Fit(_hud.BoardRect);
        }

        private void Update()
        {
            if (_knotScreen != null || _session == null) return;
            HandleNav();
            UpdatePointer();
            if (CardView.Current != null || _ending) return;
            HandleHint();
            HandleKeys();
            if (!TryGetTap(out var screen)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            _lastScreen = screen;
            int rope = _board.HitTest(screen, _session.OnDeck);
            if (rope >= 0) OnRopeTapped(rope);
        }

        private static bool TryGetTap(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                pos = pointer.position.ReadValue();
                return true;
            }
#else
            if (Input.GetMouseButtonDown(0)) { pos = Input.mousePosition; return true; }
#endif
            pos = default;
            return false;
        }

        private void OnRopeTapped(int rope)
        {
            if (!_board.Ropes.TryGetValue(rope, out var view) || view == null || view.Busy) return;
            _lastMove = Time.time;
            ClearHint();

            if (_snipArmed)
            {
                _snipArmed = false;
                UseBooster(BoosterType.Snip);
                _session.Snip(rope);
                AfterMove();
                Sfx.Play("snip");
                StartCoroutine(view.Cut(() => AfterRemoval()));
                ShowLevelBanner();
                return;
            }

            var result = _session.Pull(rope);
            HandleSwelled();
            if (result == PullResult.Untied)
            {
                Sfx.PlayPitched("click", 0.9f, 1.3f);
                Haptics.Light();
                var knotCell = RopePath.Centre(_session.Board.Level.crossings[_session.Board.TieOf[rope]].Cell);
                _fx.Sparkle(knotCell, 0.6f, 6, Art.Gold);
                _board.RefreshKnots(_session);
                if (_session.Lost) StartCoroutine(LoseAfterSnap());
                return;
            }
            if (result == PullResult.Pulled)
            {
                if (_peeked == rope) _peeked = -1;
                Sfx.PlayPitched("swish", 0.9f, Sfx.ScaleStep(_pulls));
                _pulls++;
                Haptics.Light();
                var path = view.Path;
                _fx.SpeedLines(path.At(path.Length), path.TipDir);
                var exit = _board.ExitPoint(rope, view);
                bool backwards = _session.Board.Reversed[rope];
                StartCoroutine(view.Pull(_board.ExitDistance(rope), () =>
                {
                    Sfx.Play("pop", 0.6f);
                    _fx.Sparkle(exit, 0.8f, 6, Art.Rope(view.ColorIndex));
                    AfterRemoval();
                }, backwards));
                _hud.SetProgress(_session.Freed, _session.Board.RopeCount);
                AfterMove();
                if (_session.Won) StartCoroutine(WinAfterPull());
                else if (_session.Lost) StartCoroutine(LoseAfterSnap());   // a wet rope swelled on this move
            }
            else if (result == PullResult.Blocked)
            {
                Sfx.Play("blocked");
                Haptics.Heavy();
                StartCoroutine(view.SnapBack());
                foreach (var b in _session.LastBlocks)
                    if (b.Rope >= 0 && _board.Ropes.TryGetValue(b.Rope, out var blocker) && blocker) StartCoroutine(blocker.Flash());
                _hud.SetHearts(_session.Hearts);
                Analytics.Event("rope_blocked", ("level", _levelNumber), ("kind", _session.LastBlocks.Count > 0 ? _session.LastBlocks[0].Kind.ToString() : "none"));
                if (_session.Lost) StartCoroutine(LoseAfterSnap());
            }
        }

        /// <summary>Wet ropes that swelled on the last move: each fattens, flashes and costs a heart.</summary>
        private void HandleSwelled()
        {
            if (_session.LastSwelled.Count == 0) return;
            foreach (int r in _session.LastSwelled)
                if (_board.Ropes.TryGetValue(r, out var v) && v) StartCoroutine(v.Swell());
            Sfx.Play("blocked", 0.8f);
            Haptics.Heavy();
            _hud.SetHearts(_session.Hearts);
            Analytics.Event("wet_swell", ("level", _levelNumber));
        }

        private void BuildWetBadges()
        {
            foreach (var b in _wetBadges.Values) if (b.root) Destroy(b.root.gameObject);
            _wetBadges.Clear();
            for (int r = 0; r < _session.Board.RopeCount; r++)
            {
                if (_session.Board.Level.ropes[r].wet <= 0) continue;
                if (_board.Ropes.TryGetValue(r, out var v) && v) v.Wet = true;
                var root = UiFactory.Rect("Wet" + r, _hud.CanvasRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                var ink = root.gameObject.AddComponent<UnityEngine.UI.Image>();
                ink.sprite = UiFactory.Disc; ink.color = Art.Ink; ink.raycastTarget = false;
                var inner = UiFactory.Rect("Fill", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UiFactory.Stretch(inner, 5);
                var fill = inner.gameObject.AddComponent<UnityEngine.UI.Image>();
                fill.sprite = UiFactory.Disc; fill.color = Art.Hex("3B8FD9"); fill.raycastTarget = false;
                var text = Ui.Text("N", inner, "", 34, Color.white);
                root.SetAsFirstSibling();   // under the HUD's panels and cards
                _wetBadges[r] = (root, text);
            }
            UpdateWetBadges();
        }

        /// <summary>Each wet rope's move counter rides on the rope's middle.</summary>
        private void UpdateWetBadges()
        {
            if (_wetBadges.Count == 0 || _session == null) return;
            var canvas = (RectTransform)_hud.CanvasRoot;
            foreach (var kv in _wetBadges)
            {
                var (root, text) = kv.Value;
                if (!root) continue;
                _board.Ropes.TryGetValue(kv.Key, out var view);
                bool show = _session.OnDeck[kv.Key] && view != null && !view.Busy && _knotScreen == null;
                root.gameObject.SetActive(show);
                if (!show) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, _board.BoardToScreen(view.Middle), null, out var local);
                root.anchoredPosition = local;
                text.text = _session.WetLeft[kv.Key].ToString();
                var fill = root.GetChild(0).GetComponent<UnityEngine.UI.Image>();
                fill.color = _session.WetLeft[kv.Key] <= 2 ? Art.Red : Art.Hex("3B8FD9");
            }
        }

        private void LateUpdate() => UpdateWetBadges();

        /// <summary>After a rope leaves: its follower is dragged along, tarps over it lift, cords and knots update.</summary>
        private void AfterMove()
        {
            int f = _session.LastDragged;
            if (f >= 0 && _board.Ropes.TryGetValue(f, out var fv) && fv)
            {
                var b = _session.Board;
                int s = _session.Shift[f];
                var cell = s < b.Paths[f].Length ? b.Paths[f][s] : b.Lanes[f][s - b.Paths[f].Length];
                StartCoroutine(DragThenRefresh(fv, fv.Path.ArcNear(RopePath.Centre(cell), fv.Offset)));
                Sfx.PlayPitched("swish", 0.5f, 0.7f);
            }
            if (_session.LastLifted.Count > 0)
            {
                StartCoroutine(_board.LiftTarps(new List<int>(_session.LastLifted)));
                _board.RefreshKnots(_session);
                Sfx.Play("peek", 0.6f);
            }
            _board.RefreshLinks(_session);
        }

        private IEnumerator DragThenRefresh(RopeView view, float to)
        {
            yield return view.Drag(to);
            _board.RefreshLinks(_session);
        }

        private void AfterRemoval()
        {
            _board.RefreshKnots(_session);
            _board.RefreshLinks(_session);
            _hud.SetProgress(_session.Freed, _session.Board.RopeCount);
            if (_session.Won && !_ending) StartCoroutine(WinAfterPull());
            else if (!_ending && _session.Jammed) StartCoroutine(JammedAfterDrag());
        }

        /// <summary>
        /// A linked rope was dragged into the way and nothing can move now. Rather than let the player tap away their
        /// hearts, say so: a Snip cuts a way out, or try the level again.
        /// </summary>
        private IEnumerator JammedAfterDrag()
        {
            yield return new WaitForSeconds(0.7f);
            if (_session.Over || _ending || CardView.Current != null || !_session.Jammed) yield break;
            Analytics.Event("level_jammed", ("level", _levelNumber), ("freed", _session.Freed));
            Sfx.Play("blocked");
            Haptics.Heavy();
            var card = CardView.Open(_hud.CanvasRoot, "JAMMED!", Art.Ink);
            card.AddText("A linked rope was dragged into the way. Nothing can move now.", 34, Art.SubText, 110);
            card.AddText("Next time, free the ropes in its way before you pull the rope it's tied to.", 30, Art.SubText, 100);
            int snips = SaveData.Boosters(BoosterType.Snip);
            card.AddButton(snips > 0 ? $"Snip a rope ({snips} left)" : "Snip a rope", Art.Blue, () =>
            {
                CardView.Current?.Close();
                OnBooster(BoosterType.Snip);
            }, "icon_snip");
            card.AddButton("Try again", Art.Panel, () => StartLevel(_levelNumber), "icon_retry");
        }

        private IEnumerator WinAfterPull()
        {
            if (_ending) yield break;
            _ending = true;
            yield return new WaitForSeconds(0.6f);
            var centre = new Vector2(_session.Board.Width * 0.5f, _session.Board.Height * 0.5f);
            _fx.Sparkle(centre, 2.6f, 10);
            _fx.Sparkle(centre, 1.6f, 8, Art.Red);
            yield return new WaitForSeconds(0.45f);
            int stars = _session.Stars;
            int coins = (_level.hard ? Monetization.HardWinCoins : Monetization.WinCoins) + (stars == 3 ? Monetization.ThreeStarBonus : 0);
            SaveData.Coins += coins;
            SaveData.Level = Mathf.Max(SaveData.Level, _levelNumber + 1);
            Analytics.Event("level_complete", ("level", _levelNumber), ("moves", _session.Moves), ("stars", stars), ("hearts_lost", _session.HeartsLost));
            Analytics.Coins(true, coins, "reward", "level_win");
            GameServices.OnLevelWon(_levelNumber, _level.hard, _session.HeartsLost);
            Sfx.Play("win");

            var card = CardView.Open(_hud.CanvasRoot, _level.hard ? "HARD LEVEL CLEARED!" : "LEVEL CLEARED!", Art.Red);
            card.AddStars(stars);
            card.AddReward(coins, $"coins · {SaveData.Coins:N0} in all");
            var knotDef = _level.knot >= 0 ? KnotLibrary.Get(_level.knot) : null;
            if (_level.knot >= 0)
            {
                var knot = KnotCatalog.Get(_level.knot);
                string more = knotDef != null ? "Now learn to tie it!" : "Its lesson arrives in a later build.";
                card.AddText($"You untied the <color=#{ColorUtility.ToHtmlStringRGB(Art.Red)}>{knot.Name}</color> ({knot.Japanese}). {more}", TypeScale.Body, Art.Ink, 100);
            }
            // No interstitial ever follows a knot level's lesson (GDD: ads), so both ways on go straight to the next level.
            if (knotDef != null) card.AddButton("Learn the knot", Art.Red, () => OpenLesson(knotDef), "icon_play");
            bool knotLevel = _level.knot >= 0;
            card.AddButton("Next level", knotDef != null ? Art.Panel : Art.Blue, () => NextAfterWin(knotLevel), knotDef != null ? null : "icon_play");
        }

        // =====================================================================
        // Knot lesson and Tie-it (after a knot level)
        // =====================================================================

        private void OpenLesson(KnotDef def)
        {
            CardView.Current?.Close();
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = KnotLessonScreen.Open(_cam, def, () => OpenTieIt(def), () => StartLevel(_levelNumber + 1));
        }

        private void OpenTieIt(KnotDef def)
        {
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = TieItScreen.Open(_cam, def, TieItScreen.Mode.Guided, _ => StartLevel(_levelNumber + 1));
        }

        /// <summary>The home screen (harbour map): Play, the daily knot, the Knot Log and settings.</summary>
        public void ShowHome()
        {
            StopAllCoroutines();
            CardView.Current?.Close();
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = HarbourScreen.Open(_cam, () => StartLevel(SaveData.Level), OpenDaily,
                () => OpenKnotLog(Curriculum.Chapter(SaveData.Level)), () => OpenSettings(null), OpenShop);
        }

        private void OpenShop()
        {
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = ShopScreen.Open(_cam, ShowHome);
        }

        // =====================================================================
        // Reminders (local notifications): scheduled when the app goes to the background, cleared when it comes back
        // =====================================================================

        /// <summary>Wins after which our reminder card is offered (never at first launch; at most twice).</summary>
        private static bool ReminderOfferLevel(int won) => won == 5 || won == 15;

        private void OnApplicationPause(bool paused)
        {
            if (paused) Notifications.OnAppBackgrounded(SaveData.Level, HarbourScreen.DailyKnot() != null && SaveData.DailyDay != SaveData.Today);
            else Notifications.OnAppResumed();
        }

        /// <summary>Our own opt-in card; "Yes" then asks for the system permission (Android 13+, iOS).</summary>
        private void OfferReminders(System.Action next)
        {
            Notifications.PromptsShown++;
            Analytics.Event("notification_offer", ("prompt", Notifications.PromptsShown));
            var card = CardView.Open(CardParent, "WANT A NUDGE?", Art.Blue);
            card.AddText("Kamo can remind you when the daily knot is waiting. At most once a day, never at night.", 34, Art.Ink, 150);
            card.AddButton("Yes, remind me", Art.Blue, () =>
            {
                CardView.Current?.Close();
                StartCoroutine(Notifications.RequestPermission(ok =>
                {
                    Notifications.Enabled = ok;
                    Analytics.Event("notification_optin", ("granted", ok));
                    next();
                }));
            });
            card.AddButton("Not now", Art.Panel, () => { CardView.Current?.Close(); next(); });
        }

        private void OpenKnotLog(int port)
        {
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = KnotLogScreen.Open(_cam, port, OpenKnotPage, ShowHome);
        }

        /// <summary>A knot's page in the Knot Log: the lesson, its Mastered stamp and best time, and Tie from memory.</summary>
        private void OpenKnotPage(KnotDef def)
        {
            CloseKnotScreen();
            EnterKnotMode();
            if (!SaveData.KnotLearned(def.Knot))
            {
                // Untied on its level but never tied: the lesson, then a guided Tie-it that adds it to the Knot Log.
                _knotScreen = KnotLessonScreen.Open(_cam, def, "Tie it!", () => OpenLogTie(def), "Back", () => OpenKnotLog(def.Knot / 6),
                                                    "Tie it once to add it to your Knot Log");
                return;
            }
            int best = SaveData.KnotBestTime(def.Knot);
            string status = SaveData.KnotMastered(def.Knot) ? $"MASTERED   ·   best time {best} s"
                : best > 0 ? $"Best time {best} s   ·   3 stars from memory earns the Mastered stamp" : "Tie it from memory with 3 stars for the Mastered stamp";
            _knotScreen = KnotLessonScreen.Open(_cam, def, "Tie from memory", () => OpenMemoryTie(def), "Back", () => OpenKnotLog(def.Knot / 6), status);
        }

        /// <summary>A guided Tie-it from the Knot Log (a knot untied but not yet tied).</summary>
        private void OpenLogTie(KnotDef def)
        {
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = TieItScreen.Open(_cam, def, TieItScreen.Mode.Guided, done =>
            {
                if (done) OpenKnotLog(def.Knot / 6);
                else OpenKnotPage(def);
            }, "Back to the Knot Log");
        }

        private void OpenMemoryTie(KnotDef def)
        {
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = TieItScreen.Open(_cam, def, TieItScreen.Mode.Memory, done =>
            {
                if (done) OpenKnotLog(def.Knot / 6);
                else OpenKnotPage(def);
            }, "Back to the Knot Log");
        }

        private void OpenDaily()
        {
            var def = HarbourScreen.DailyKnot();
            if (def == null || SaveData.DailyDay == SaveData.Today) { ShowHome(); return; }
            CloseKnotScreen();
            EnterKnotMode();
            _knotScreen = TieItScreen.Open(_cam, def, TieItScreen.Mode.Daily, _ => ShowHome(), "Back to the harbour");
        }

        /// <summary>Sound, Tie-it's tap mode and the ad privacy choices. <paramref name="back"/> reopens the card underneath (pause).</summary>
        private void OpenSettings(System.Action back)
        {
            var card = CardView.Open(CardParent, "SETTINGS", Art.Blue);
            void Reopen() { CardView.Current?.Close(); OpenSettings(back); }
            card.AddToggle("Sound", Sfx.Enabled, () => { Sfx.Enabled = !Sfx.Enabled; Reopen(); });
            card.AddToggle("Tie-it tap mode", TieItScreen.TapModeSaved, () => { TieItScreen.TapModeSaved = !TieItScreen.TapModeSaved; Reopen(); });
            card.AddToggle("Reminders", Notifications.Active, () =>
            {
                if (Notifications.Active) { Notifications.Enabled = false; Reopen(); return; }
                StartCoroutine(Notifications.RequestPermission(ok =>
                {
                    Notifications.Enabled = ok;
                    if (!ok) Notifications.OpenSettings();
                    Reopen();
                }));
            });
            if (Monetization.AdsAllowed)
            {
                if (Privacy.GdprApplies || Privacy.GdprAnswer >= 0)
                    card.AddToggle("Personalised ads", Privacy.GdprAnswer == 1, () =>
                    {
                        Privacy.GdprAnswer = Privacy.GdprAnswer == 1 ? 0 : 1;
                        if (LevelPlayInitializer.IsInitialized) Privacy.ApplyToLevelPlay();
                        Reopen();
                    });
                card.AddToggle("Don't sell or share my info", Privacy.CcpaOptOut, () =>
                {
                    Privacy.CcpaOptOut = !Privacy.CcpaOptOut;
                    if (LevelPlayInitializer.IsInitialized) Privacy.ApplyToLevelPlay();
                    Reopen();
                });
            }
            if (GameServices.Available)
                card.AddButton("Achievements", Art.Panel, () => GameServices.ShowAchievements(() =>
                {
                    CardView.Current?.Close();
                    var failed = CardView.Open(CardParent, $"COULDN'T SIGN IN TO {GameServices.ServiceName.ToUpperInvariant()}", Art.Blue);
                    failed.AddText(GameServices.SignInHint + ".", 32, Art.Ink, 100);
                    failed.AddButton("OK", Art.Blue, () => { CardView.Current?.Close(); OpenSettings(back); });
                }));
            // A TV may have no browser: there the address is shown instead.
            if (ScreenInfo.IsTv) card.AddText("Privacy policy: " + Privacy.PolicyUrl.Replace("https://", ""), 24, Art.Ink, 60);
            else card.AddButton("Privacy policy", Art.Panel, () => Application.OpenURL(Privacy.PolicyUrl));
            card.AddButton("Close", Art.Blue, () => { CardView.Current?.Close(); back?.Invoke(); });
        }

        /// <summary>The board and HUD step aside while a knot screen is open (it has its own stage and canvas).</summary>
        private void EnterKnotMode()
        {
            _board.gameObject.SetActive(false);
            _hud.Canvas.enabled = false;
            if (_pointer) _pointer.gameObject.SetActive(false);
            SetFocus(-1);
        }

        private void CloseKnotScreen()
        {
            if (_knotScreen != null) Destroy(_knotScreen.gameObject);
            _knotScreen = null;
            _board.gameObject.SetActive(true);
            _hud.Canvas.enabled = true;
        }

        /// <summary>
        /// After a win: now and then a store-rating card (from the 6th cleared level), otherwise a capped interstitial
        /// (GDD: from level 10, at most every 2 levels and 5 minutes; never on TV or with No ads). A knot level, the
        /// reward moment, is never followed by either. The game never waits for an ad.
        /// </summary>
        private void NextAfterWin(bool knotLevel)
        {
            int next = _levelNumber + 1;
            CardView.Current?.Close();
            if (ReminderOfferLevel(_levelNumber) && Notifications.ShouldOffer) { OfferReminders(() => StartLevel(next)); return; }
            if (!knotLevel && ReviewPrompt.Due) { StartCoroutine(ReviewPrompt.Ask("win", () => StartLevel(next))); return; }
            var ads = AdManager.Instance;
            if (knotLevel || !Monetization.Interstitials || ads == null || !ads.TryShowInterstitialAfterLevel(_levelNumber, () => StartLevel(next)))
                StartLevel(next);
        }

        private IEnumerator LoseAfterSnap()
        {
            _ending = true;
            yield return new WaitForSeconds(0.6f);
            Analytics.Event("level_fail", ("level", _levelNumber), ("freed", _session.Freed));
            Sfx.Play("lose");
            var card = CardView.Open(_hud.CanvasRoot, "OUT OF HEARTS", Art.Ink);
            card.AddText($"{_session.Freed} of {_session.Board.RopeCount} ropes freed.", 36, Art.SubText);
            if (!_session.SecondChanceUsed && Monetization.RewardedVideos)
                card.AddButton("+2 hearts · Watch a video", Art.Blue, () =>
                {
                    var ads = AdManager.Instance;
                    if (ads == null || !ads.ShowRewarded("second_chance", GrantSecondChance))
                        Ui.Toast(_hud.CanvasRoot, "No video right now. Try again in a moment.");
                }, "icon_play");
            if (!_session.SecondChanceUsed && SaveData.Coins >= Monetization.SecondChanceCoins)
                card.AddButton($"+2 hearts · {Monetization.SecondChanceCoins} coins", Art.Blue, () =>
                {
                    SaveData.Coins -= Monetization.SecondChanceCoins;
                    Analytics.Coins(false, Monetization.SecondChanceCoins, "second_chance", "hearts");
                    GrantSecondChance();
                }, "icon_mend");
            card.AddButton("Try again", Art.Panel, () => StartLevel(_levelNumber), "icon_retry");
        }

        private void GrantSecondChance()
        {
            _session.SecondChance();
            _hud.SetHearts(_session.Hearts);
            _ending = false;
            CardView.Current?.Close();
            Sfx.Play("mend");
        }

        private void OpenPause()
        {
            if (CardView.Current != null || _ending) return;
            var card = CardView.Open(_hud.CanvasRoot, "PAUSED", Art.Blue);
            card.AddText($"Level {_levelNumber} · {Curriculum.Port(_levelNumber)}", 36, Art.SubText);
            card.AddButton("Resume", Art.Blue, () => CardView.Current?.Close(), "icon_play");
            card.AddButton("Restart level", Art.Panel, () => StartLevel(_levelNumber), "icon_retry");
            card.AddButton("Harbour", Art.Panel, ShowHome);
            card.AddButton("Settings", Art.Panel, () => OpenSettings(OpenPause));
        }

        // =====================================================================
        // Boosters (Snip, Peek, Mend)
        // =====================================================================

        private void IntroduceBoosters(int level)
        {
            foreach (BoosterType t in System.Enum.GetValues(typeof(BoosterType)))
                if (level >= Monetization.IntroLevel(t) && !SaveData.Introduced(t))
                {
                    SaveData.SetBoosters(t, SaveData.Boosters(t) + Monetization.FreeOnIntro);
                    SaveData.MarkIntroduced(t);
                    Analytics.Event("booster_intro", ("booster", t.ToString()), ("level", level));
                }
        }

        private void RefreshBoosters()
        {
            foreach (BoosterType t in System.Enum.GetValues(typeof(BoosterType)))
                _hud.SetBooster(t, SaveData.Boosters(t), SaveData.Introduced(t) || BuildFlags.TestTools && _levelNumber >= Monetization.IntroLevel(t));
        }

        private void OnBooster(BoosterType t)
        {
            if (_session == null || _session.Over || _ending || CardView.Current != null) return;
            if (!HaveOrBuy(t)) return;
            switch (t)
            {
                case BoosterType.Peek:
                    int free = _session.Peek();
                    if (free < 0) return;
                    UseBooster(t);
                    ClearHint();
                    _peeked = free;
                    _board.Ropes[free].Shimmer = true;
                    _board.Ropes[free].Focused = true;
                    Sfx.Play("peek");
                    break;
                case BoosterType.Mend:
                    if (!_session.Mend()) { Sfx.Play("blocked", 0.4f); return; }
                    UseBooster(t);
                    _hud.SetHearts(_session.Hearts);
                    Sfx.Play("mend");
                    break;
                case BoosterType.Snip:
                    _snipArmed = !_snipArmed;
                    if (_snipArmed) _hud.ShowBanner("Snip!", $"{NavInput.Tap} any rope to cut it off the deck.", "kamo_thinking");
                    else ShowLevelBanner();
                    break;
            }
        }

        /// <summary>True if the player holds one. Otherwise offers one for a video or for coins, and returns false.</summary>
        private bool HaveOrBuy(BoosterType t)
        {
            if (SaveData.Boosters(t) > 0) return true;
            int price = Monetization.BoosterPrice(t);
            bool video = Monetization.RewardedVideos;
            if (!video && SaveData.Coins < price)
            {
                Sfx.Play("blocked", 0.4f);
                StartCoroutine(Tween.Shake(_hud.BoosterRect(t), 12f, 0.3f));
                return false;
            }
            var card = CardView.Open(_hud.CanvasRoot, $"OUT OF {t.ToString().ToUpperInvariant()}", Art.Blue);
            card.AddText(video ? "Watch a short video for one more, or buy one with coins." : "Buy one with coins.", 34, Art.SubText, 110);
            void Give()
            {
                SaveData.SetBoosters(t, SaveData.Boosters(t) + 1);
                RefreshBoosters();
                Ui.Toast(_hud.CanvasRoot, $"+1 {t}");
            }
            if (video)
                card.AddButton("Watch a video", Art.Blue, () =>
                {
                    CardView.Current?.Close();
                    var ads = AdManager.Instance;
                    if (ads == null || !ads.ShowRewarded("booster_" + t, Give)) Ui.Toast(_hud.CanvasRoot, "No video right now. Try again in a moment.");
                }, "icon_play");
            if (SaveData.Coins >= price)
                card.AddButton($"Buy · {price} coins", Art.Panel, () =>
                {
                    CardView.Current?.Close();
                    SaveData.Coins -= price;
                    SaveData.SetBoosters(t, SaveData.Boosters(t) + 1);
                    Analytics.Coins(false, price, "booster", t.ToString());
                    RefreshBoosters();
                    OnBooster(t);   // and use it straight away
                }, "icon_coin");
            else card.AddText($"{price} coins · you have {SaveData.Coins}", 30, Art.SubText);
            card.AddButton("Not now", Art.Panel, () => CardView.Current?.Close());
            return false;
        }

        private void UseBooster(BoosterType t)
        {
            SaveData.SetBoosters(t, SaveData.Boosters(t) - 1);
            Analytics.Event("booster_used", ("booster", t.ToString()), ("level", _levelNumber));
            RefreshBoosters();
        }

        // =====================================================================
        // Hint: a free rope shimmers after a while without a move (early levels only)
        // =====================================================================

        private void HandleHint()
        {
            if (_hinted >= 0 || _levelNumber > Curriculum.HintUntil || Time.time - _lastMove < HintAfter) return;
            int free = _session.Peek();
            if (free < 0 || !_board.Ropes.TryGetValue(free, out var view) || !view) return;
            _hinted = free;
            view.Shimmer = true;
        }

        private void ClearHint()
        {
            if (_hinted >= 0 && _board.Ropes.TryGetValue(_hinted, out var v) && v && _hinted != _peeked) v.Shimmer = false;
            _hinted = -1;
        }

        // =====================================================================
        // Level 1: a bouncing pointer over a rope that can be pulled (Kamo's banner says what to do)
        // =====================================================================

        private void BuildPointer()
        {
            _pointer = UiFactory.Rect("Pointer", _hud.Canvas.transform, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(170, 230));
            var ringInk = Ui.Icon("ring", _pointer, Art.Ink, 150, new Vector2(0, -8));
            ringInk.sprite = UiFactory.RingSprite(0.16f);
            ((RectTransform)ringInk.transform).anchorMin = ((RectTransform)ringInk.transform).anchorMax = new Vector2(0.5f, 0f);
            var ring = Ui.Icon("ring", _pointer, Color.white, 138, new Vector2(0, -8));
            ring.sprite = UiFactory.RingSprite(0.1f);
            ring.color = Color.white;
            ((RectTransform)ring.transform).anchorMin = ((RectTransform)ring.transform).anchorMax = new Vector2(0.5f, 0f);
            var shadow = Ui.Icon("icon_play", _pointer, Art.Ink, 140, new Vector2(5, 66));
            shadow.transform.localRotation = Quaternion.Euler(0, 0, -90);
            var arrow = Ui.Icon("icon_play", _pointer, Art.Gold, 116, new Vector2(0, 74));
            arrow.transform.localRotation = Quaternion.Euler(0, 0, -90);
            _pointer.gameObject.SetActive(false);
        }

        private void UpdatePointer()
        {
            if (_pointer == null) return;
            int target = -1;
            if (_levelNumber == 1 && !_ending && CardView.Current == null && !NavInput.NavMode) target = _session.Peek();
            bool show = target >= 0 && _board.Ropes.TryGetValue(target, out var view) && view && !view.Busy;
            _pointer.gameObject.SetActive(show);
            if (!show) return;
            var middle = _board.Ropes[target].Path.At(_board.Ropes[target].Path.Length * 0.5f);
            Vector2 screen = _board.BoardToScreen(middle);
            float bounce = MotionPrefs.Reduced ? 0f : Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 18f * _hud.Canvas.scaleFactor;
            _pointer.position = new Vector3(screen.x, screen.y + bounce, 0);
        }

        // =====================================================================
        // Remote, gamepad and keyboard: arrows move a cursor between ropes, OK pulls, Back pauses
        // =====================================================================

        private void HandleNav()
        {
            if (NavInput.Back)
            {
                if (CardView.Current != null && !_ending) CardView.Current.Close();
                else OpenPause();
                return;
            }
            if (CardView.Current != null || _ending || !NavInput.NavMode) { SetFocus(-1); return; }
            if (_focus < 0 || !_session.OnDeck[_focus]) SetFocus(FirstRope());
            var move = NavInput.Move;
            if (move != Vector2Int.zero) SetFocus(Neighbour(_focus, new Vector2(move.x, move.y)));
            if (NavInput.Submit && _focus >= 0) OnRopeTapped(_focus);
        }

        private int FirstRope()
        {
            for (int r = 0; r < _session.OnDeck.Length; r++) if (_session.OnDeck[r]) return r;
            return -1;
        }

        private Vector2 Middle(int rope) => _board.Ropes[rope].Path.At(_board.Ropes[rope].Path.Length * 0.5f);

        /// <summary>The nearest rope in a direction from the focused one (by the ropes' middles).</summary>
        private int Neighbour(int from, Vector2 dir)
        {
            if (from < 0) return FirstRope();
            var a = Middle(from);
            int best = from;
            float bestScore = float.MaxValue;
            foreach (var kv in _board.Ropes)
            {
                if (kv.Key == from || !_session.OnDeck[kv.Key] || !kv.Value) continue;
                var d = Middle(kv.Key) - a;
                float along = Vector2.Dot(d, dir);
                if (along <= 0.2f) continue;
                float side = Mathf.Abs(Vector2.Dot(d, new Vector2(-dir.y, dir.x)));
                float score = along + side * 2f;
                if (score < bestScore) { bestScore = score; best = kv.Key; }
            }
            return best;
        }

        private void SetFocus(int rope)
        {
            if (rope == _focus) return;
            if (_focus >= 0 && _board.Ropes.TryGetValue(_focus, out var old) && old) old.Focused = _focus == _peeked;
            _focus = rope;
            if (_focus >= 0 && _board.Ropes.TryGetValue(_focus, out var v) && v) v.Focused = true;
        }

        // Keyboard shortcuts: 1-3 boosters; test tools: N / B next and previous level, R restart.
        private void HandleKeys()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) OnBooster(BoosterType.Snip);
            else if (kb.digit2Key.wasPressedThisFrame) OnBooster(BoosterType.Peek);
            else if (kb.digit3Key.wasPressedThisFrame) OnBooster(BoosterType.Mend);
            if (!BuildFlags.TestTools) return;
            if (kb.nKey.wasPressedThisFrame) StartLevel(_levelNumber + 1);
            else if (kb.bKey.wasPressedThisFrame) StartLevel(Mathf.Max(1, _levelNumber - 1));
            else if (kb.rKey.wasPressedThisFrame) StartLevel(_levelNumber);
#endif
        }
    }
}
