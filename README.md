# EQB Games

Mobile games division of EQB Business Solutions, building hybrid-casual puzzle games for the App Store and Google Play.

This repository holds the market research and the games: **Dockside Dispatch** (live on Google Play) and **Knot Loose** (preparing its 1.0.0 worldwide launch).

<p align="center">
  <img src="branding/dockside-dispatch/DocksideDispatch_Logo.png" width="420" alt="Dockside Dispatch logo">
</p>
<p align="center">
  <img src="dockside-dispatch/Screenshots/v3_l14.png" width="260" alt="Dockside Dispatch, level 14">
  <img src="dockside-dispatch/Screenshots/v3_l14_midgame.png" width="260" alt="Dockside Dispatch, mid-game">
</p>

## Repository layout

| Path | What it is |
|---|---|
| `research/` | Top-charts market research (App Store and Google Play, free and paid), with game concepts and their game loops. Markdown and PDF. |
| `dockside-dispatch/GDD.md`, `PLAN.md` | Dockside's design as built, and its release history and plan. |
| `dockside-dispatch/art-direction/` | Four art directions for Dockside Dispatch. **Option A, Golden Hour Harbour**, was chosen. |
| `dockside-dispatch/DocksideDispatch/` | The Unity project. |
| `dockside-dispatch/Screenshots/` | Screenshots from automated play-tests. |
| `dockside-dispatch/store/` | Google Play and App Store listings (`listing.md`, `play/`, `app-store/`), the privacy policy, `app-ads.txt`, marketing and promo videos. |
| `dockside-dispatch/LevelPlayParked/` | Ad-network adapters taken out until their accounts are approved. |
| `dockside-dispatch/BUILD_IOS.md` | The Mac steps for the App Store build. |
| `knot-loose/` | The second game, **Knot Loose**: design (`GDD.md`), build plan (`PLAN.md`) and the Unity project (`KnotLoose/`). |
| `branding/` | EQB Games logo (original and transparent cut-out). `branding/dockside-dispatch/` has the game logo and app icon, with the HTML sources they were rendered from. |

## Dockside Dispatch

A calm container-sorting puzzle set in a harbour at golden hour. **Live on Google Play** (0.7.7 (17), package
`com.eqbbusiness.docksidedispatch`); iPhone and iPad are prepared for the App Store. The design is in
[`dockside-dispatch/GDD.md`](dockside-dispatch/GDD.md), and the release history and plan are in
[`dockside-dispatch/PLAN.md`](dockside-dispatch/PLAN.md).

### How it plays

1. Tap a container in the yard that has a clear path to the quay. Row 0 sits next to the quay; anything behind it must be cleared first.
2. If a ship at a berth wants that colour and has room, the crane loads it. Otherwise it waits in the **holding bay** (5 slots).
3. A full ship sails away and the next one docks. Containers waiting in the bay load by themselves when a matching ship arrives.
4. **Win:** dispatch every ship. **Lose:** the holding bay fills up, or no container can move.

Two modes share the rules. **Load** fills ships from the yard. **Unload** (once Load level 5 is cleared) lifts a full
ship's containers onto 2-slot trucks. Long containers (from level 4) fill two slots, locked ones (from 8) open when their
key is sent off, and mystery ones (from 12) show their colour once they can be reached. Every colour also has a symbol.
Every 5th level is a Hard level that pays 1.5× coins.

**Boosters:** Extra Berth (one more bay slot), Crane Lift (lift any container out of the stack) and Undo (take back the
last move). Undo replaced Shuffle, which could make a level unwinnable. After a loss there is one second chance per
level: +2 bay slots for a video or 120 coins.

### Levels

200 levels, 100 per mode, baked to `Assets/_Game/Resources/Levels/` (Load) and `Levels/Unload/`. After level 100 each
mode loops levels 81–100.
- Generated deterministically from the level number (`LevelGenerator`).
- Proven solvable by an exhaustive solver (`Solver.Solve`).
- Picked so a simulated casual player's win rate lands in the level's target band, while a player who never plans
  mostly fails the Hard levels.

A new port every 5 levels: Hong Kong, Singapore, Dubai, Mumbai, Amsterdam, Los Angeles, Sydney, Rotterdam, Shanghai, New
York, London, Hamburg, Tokyo, San Francisco, Rio de Janeiro, Cape Town, Istanbul, Venice, Barcelona and Seattle. The sky
follows the player's local time of day.

### Platforms, services and monetisation

- **Screens:** phones in portrait; tablets, Chromebooks and PC (600 dp and up) either way round; Android TV and Google
  TV with the remote. iPhone and iPad builds are prepared ([`BUILD_IOS.md`](dockside-dispatch/BUILD_IOS.md)).
- **Ads:** LevelPlay mediation with Unity Ads, Google AdMob and InMobi.
  - Rewarded videos only when the player chooses one.
  - Interstitials from level 6 of each mode, at most every 2 levels and 5 minutes.
  - No ads on TV.
- **Purchase:** Dockside Premium (`premium_unlock`) removes the interstitials. On TV it unlocks every level after the
  first 15 of each mode.
- **Services:**
  - GameAnalytics;
  - Google Play Games with 17 achievements (Game Center on iOS);
  - opt-in local reminders;
  - the store's in-app review card;
  - consent for GDPR and US state privacy laws, and Apple's tracking prompt on iOS.
- **Coming in 0.8.0** ([PLAN.md](dockside-dispatch/PLAN.md)):
  - a shop with a starter bundle and coin packs;
  - synthesised harbour ambience;
  - vibration;
  - double coins for a video;
  - a free booster for each Hard level.

### Tech

- **Engine:** Unity **6000.3.28f1** with URP and the Input System. Android uses IL2CPP, ARMv7 and ARM64, and R8.
- **Art:** built in code from generated meshes. Most objects use the `Dockside/Flat` palette shader and the water uses
  `Dockside/Water`; port skylines are flat generated meshes. There are no imported 3D models.
- **Font:** [Fredoka](https://fonts.google.com/specimen/Fredoka), under the SIL Open Font License. UI icons are in `Resources/UI`.
- **UI:** uGUI built at runtime (`HudView`, `UiFactory`, `ModeMenuView`), with `ScreenInfo` for every screen size and
  `NavInput` for remotes and gamepads. Tutorial cards play 3D demos (`TutorialView`, `DemoStage`).
- **Audio:** 13 synthesised sound effects (`Resources/Audio`).
- **Data:** progress, coins and boosters are stored in PlayerPrefs (`SaveData`).

```
Assets/_Game/
  Scripts/Core/      Pure C# game rules, no UnityEngine: LevelData, GameSession, Solver, LevelGenerator
  Scripts/Runtime/   Presentation and services: GameController, views, HUD, ads, Premium, GameServices, reminders
  Scripts/Editor/    ProjectSetup, BuildTools (APK, signed AAB, iOS), level baking
  Shaders/           Flat.shader (flat palette shading), Water.shader
  Branding/          Splash logos, the app icon and the TV banner
  Tests/EditMode/    Rules, generator, solver and level tests
  Resources/Levels/  Baked level JSON (Load; Unload in Levels/Unload)
```

The game logic in `Core` emits events (`ContainerToShip`, `ShipDeparted`, and others). `GameController` plays those
events back as animations, so the rules stay testable without Unity.

### Getting started

**Requirements:**

- Unity Hub, with Unity 6000.3.28f1 and **Android Build Support** (OpenJDK, Android SDK and NDK). Add **iOS Build
  Support** for the Xcode project.
- Git LFS. Images, audio, fonts and PDFs are stored with LFS, so run this once:

```
git lfs install
git clone <this repo>
```

**Open and play:**

1. Open `dockside-dispatch/DocksideDispatch` in Unity Hub.
2. Open `Assets/_Game/Scenes/Main.unity`.
3. Set the Game view to a portrait phone resolution, such as 1080×2340.
4. Press **Play**. In the Editor, the pause menu has the test tools (Go to level, Skip level, sky preview, Premium and TV toggles).

The **Dockside** menu in the editor has these commands:

| Menu item | Purpose |
|---|---|
| Setup Project | Recreates the materials, palette and Main scene, and sets player settings, splash, icons and rendering |
| Bake Levels / Bake Unload Levels | Regenerates each mode's level JSON |
| Report Levels | Logs size and solver statistics for every level |
| Build Android APK (test tools) | A debug-signed APK with the test tools, for test phones and TVs |
| Build Android APK (ad test suite) | A debug-signed APK that opens LevelPlay's test suite |
| Build Play Store AAB | The signed bundle for Google Play (needs the upload key, kept outside the repo) |
| Build iOS / Build iOS Simulator (Xcode project) | The Xcode projects (see `BUILD_IOS.md`) |
| Apply Ad Keys, Configure GameAnalytics | Put the ad and analytics keys from `ProjectSetup.cs` into the scene and settings |

**Run the tests:** in the editor, use Window → General → Test Runner → EditMode. From the command line, use Unity's
`-runTests -testPlatform EditMode`.

**Build for Android from the command line**, with the editor closed:

```
Unity -batchmode -quit -projectPath dockside-dispatch/DocksideDispatch ^
      -executeMethod Dockside.EditorTools.BuildTools.BuildPlayStoreAab -logFile build.log
```

`BuildAndroidApkTestTools` builds the test APK the same way.

## Conventions

- **Build output:** `Library/`, `Temp/`, `Logs/` and `Builds/` are ignored, along with APK and AAB files.
- **Binary assets** (png, jpg, psd, fbx, audio, fonts, pdf) go through Git LFS.
- **Unity scene and asset files** are stored as text YAML, merged with Unity's `UnityYAMLMerge` tool.
