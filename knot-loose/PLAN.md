# Knot Loose: build plan

The tasks from an empty folder to soft launch. The design is in [GDD.md](GDD.md). ✅ done · 🔄 in progress · ⬜ to do · 🙋 needs something from the team.

## Folder layout

| Path | What it is |
|---|---|
| `GDD.md` | The game design (version 2) |
| `PLAN.md` | This plan |
| `KnotLoose/` | The Unity project (Unity 6000.3.28f1, the same Editor as Dockside) |
| `art-direction/` | Direction A reference and the art sources (Kamo, icons, logo) |
| `Tools/` | Python scripts: store graphics, screenshots, icons (copied from Dockside's `Tools/` as needed) |
| `store/` | Store listings and graphics (from milestone 4) |

## How Dockside is reused

Dockside's release builds must not be affected while its iOS version is in review. So:
- The shared code is **copied** into `KnotLoose/Assets/_Game/Scripts/`, renamed to the `KnotLoose` namespace.
- Its saved settings use the `kl.` prefix instead of `dd.`.
- Once Dockside's iOS version is live, the shared parts move into one internal Unity package used by both games (milestone 9).

| Copied from Dockside, as is or nearly | Rewritten for Knot Loose |
|---|---|
| Screens: `ScreenInfo` + `OrientationScaler`, `NavInput`, `MotionPrefs`, `IosNative` + `DocksideNative.mm` | `Core`: the rope model, rules, generator and solver |
| UI: `UiFactory` + `FocusRing`, `Tween`, `Sfx` | Board view, rope renderer, HUD, cards, map |
| Services: `Analytics`, `AdManager`, `LevelPlayInitializer`, `Privacy`, `Tracking`, `Premium`, `Notifications`, `ReviewPrompt`, `GameServices` (new achievement IDs) | `SaveData` (new keys), `Monetization` (new prices) |
| Editor: `BuildTools`, `ProjectSetup`, `IosPostProcess` | `GameController` (the game flow) |
| Project: packages, URP settings, Android Gradle templates, ProGuard rules, LevelPlay adapters, Play Games plugin | |

## Milestones

### M0. Project set-up
- ✅ Corrected design doc (GDD v2).
- ✅ This plan.
- ✅ Unity project created from Dockside's project settings and packages:
  - Bundle id `com.eqbbusiness.knotloose`.
  - Version 0.1.0 (1).
  - No keys or IDs carried over from Dockside: ads, analytics and Play Games all stay off until Knot Loose's own keys are added.
- ✅ Shared code copied and renamed.
- ✅ Every screen size set up from the first build:
  - Phones are portrait only.
  - Tablets, iPads, Chromebooks and TV turn freely.
  - iPhone + iPad targets with per-device orientations.
- ✅ First open in the Editor: scripts compile, **KnotLoose > Setup Project** builds the scene; 11 EditMode tests pass.

### M1. Core puzzle (pure C#, no Unity)
- ✅ Rope, crossing and board model; level JSON format.
- ✅ Pull rule: on top at every crossing, and a clear exit lane.
- ✅ Backwards generator: solvable by construction, with readability rules.
- ✅ Solver: a greedy check for the core rules, and the number of free ropes at each step for the difficulty rating.
- ✅ EditMode tests for the rules, the generator and the solver.
- 🔄 Casual-player win-rate rating and difficulty bands: levels 1–40 land near their targets; levels 50+ still swing widely and need tuning.
- ✅ Levels 1–40 baked to JSON (**KnotLoose > Bake Levels**). Every level 1–200 builds and can be cleared.

### M2. Board on screen (Direction A)
- ✅ Board fitting for any screen: portrait phones from 16:9 to 21:9, tablets both ways round, TV overscan, safe areas (checked in the Editor at every size in the matrix below).
- ✅ Rope renderer: a smoothed path, ink outline, colour body, twist pattern per colour, arrowhead tip, bollard tail, crossings drawn in depth order.
- ✅ Deck: planks, seams, rail, sky and sea strip in the Direction A palette.
- ✅ Tap to pull: tap matched to the nearest rope within half a cell; the rope snakes out along its path and exit lane. ⬜ Speed lines and sparkle.
- ✅ Blocked pull: the rope twitches and snaps back, the blocker flashes, a heart is lost.
- ✅ Remote and keyboard: the arrows move a gold highlight between ropes, OK pulls, Back pauses. ⬜ Try on a real Android TV remote.
- ✅ HUD: pause, level pill with port name, hearts, Kamo's banner, "Ropes freed" bar, Snip / Peek / Mend. In landscape, side columns.

### M3. Prototype A (playable, 40 levels)
- ✅ Win, lose and pause cards, stars, coins, second chance (coins for now; the rewarded video comes with ads in M6).
- ✅ Boosters: Snip, Peek, Mend, each introduced with 2 free uses (levels 4, 6 and 9), then bought with coins.
- 🔄 Onboarding: Kamo's banner explains levels 1, 2, knot levels, pegs and Hard levels (placeholder Kamo). ⬜ Kamo's pointing hand on level 1.
- ✅ Sound effects: swish rising up a scale with each rope freed, pop, twang, horn and jingle (synthesised, `Tools/make_sfx.py`).
- ✅ Analytics events: level start, complete and fail, blocked pulls, boosters, coins (console only until 🙋 GameAnalytics keys).
- ✅ Layout check captures at every target size (`captures/`).
- ⬜ Android test build (APK) for the team's phones.

### M4. Prototype A test
- ⬜ 🙋 Play Console app (internal testing) and the store listing draft.
- ⬜ 10+ ad creatives, captured from the build (Dockside's promo-video pipeline).
- ⬜ 🙋 US CPI/CTR campaign (about US$500) and a low-cost-market retention campaign (US$500–1,500).
- ⬜ Go / no-go on the Prototype A pass bar.

### M5. Prototype B: Tie-it and the first chapter
- ⬜ Knot definition format: strands, object, crossings, steps.
- ⬜ Knot-level tool: lay the knot on the grid, cut it into ropes, check with the solver, add decoys.
- ⬜ Chapter 1's 6 knots as both knot levels and Tie-it lessons.
- ⬜ Tie-it: drag with over/under lanes, rings, spring-back, tension meter; "tap the next ring" input for remote and accessibility.
- ⬜ Knot-lesson screen (4-step diagram, Kamo's trick).
- ⬜ 🙋 A sailing instructor checks chapter 1's lessons.
- ⬜ Test against the Prototype B pass bar.

### M6. Meta game and monetisation
- ⬜ Harbour map, chapters, Knot Log, daily knot and streak.
- ⬜ Coins, shop, rope styles, Kamo outfits.
- ⬜ 🙋 LevelPlay apps (Android and iOS) and ad unit IDs; gambling categories blocked in every network.
- ⬜ 🙋 No-ads and starter-bundle products in Play Console and App Store Connect.
- ⬜ Reminders, review prompt, achievements (Play Games and Game Center).

### M7. Content and polish
- ⬜ Elements: pegs, tied ropes, linked ropes (and the full solver), hatches, wet ropes, tarps, pulleys.
- ⬜ 200 levels and 24 knots.
- ⬜ 🙋 Final Kamo art (6 expressions, 3 outfits), app icon, logo.
- ⬜ 🙋 Music: one theme per port and a lesson theme.
- ⬜ Japanese localisation. 🙋 Native-speaker review.
- ⬜ 🙋 A sailing instructor checks all 24 lessons.

### M8. Soft launch
- ⬜ Store listings, screenshots for every device family, privacy and data-safety forms.
- ⬜ Soft launch in the Philippines, Canada and Australia; tune the economy from the data.

### M9. Shared package
- ⬜ After Dockside's iOS release: move the shared code into one internal Unity package used by both games.

## Screen-size test matrix (every build from M3)

| Device class | Example sizes (pixels) | Orientation |
|---|---|---|
| Small phone 16:9 | 750 × 1334 (iPhone SE), 720 × 1280 | Portrait |
| Phone 19.5:9 | 1179 × 2556 (iPhone 16), 1080 × 2400 | Portrait |
| Tall phone 21:9 | 1080 × 2520 | Portrait |
| Large phone | 1320 × 2868 (iPhone 17 Pro Max) | Portrait |
| Foldable, unfolded | 1812 × 2176 | Either |
| iPad mini | 1488 × 2266 | Either |
| iPad 13", tablets 4:3 | 2064 × 2752 | Either |
| Android tablet 16:10 | 1600 × 2560 | Either |
| Chromebook / PC window | 1366 × 768, 1920 × 1080, resizable | Landscape |
| Android TV | 1920 × 1080, 3840 × 2160 | Landscape, with overscan |

## Needed from the team

| When | What | Why |
|---|---|---|
| Now | Approval of the GDD v2 changes, in particular the three replacement knots, the wet-rope rule and holding back the Captain's Pass | They change the design you approved |
| Now | The bundle id: `com.eqbbusiness.knotloose` unless you prefer another | It can't change after the first Play upload |
| Now | Direction A source files (the mock-up images or HTML behind the PDF), if you have them | So the in-game art matches the approved boards exactly |
| M3 | GameAnalytics: a new game, with Android and iOS keys | Prototype A analytics |
| M4 | A Play Console app for Knot Loose (internal testing), and the ad-test budget and channel | The Prototype A test |
| M5 | A sailing instructor to check the lessons | No knot ships unchecked |
| M6 | LevelPlay apps for Android and iOS, and AdMob apps | Ads |
| M7 | Kamo's final art (in-house or commissioned) and music | The placeholder Kamo is fine until then |
| M7 | A native Japanese speaker with knot knowledge | Names and localisation |
