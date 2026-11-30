# Dockside Dispatch: Game Design Document

The game as built, version 0.7.7 (17), live on Google Play, plus 0.8.0, which is being built now (marked **0.8.0**). The
first design was the concept note in [`research/01-top-charts-market-research.md`](../research/01-top-charts-market-research.md)
§8.1; what changed since is at the end. The build plan and release history are in [PLAN.md](PLAN.md).

## Overview

| | |
|---|---|
| **Genre** | Casual sort puzzle (container sorting, with a traffic-escape read) |
| **Pitch** | Run a little harbour: send every container to the ship of its colour, use the holding bay wisely, keep the harbour moving. |
| **Audience** | Broad casual adults and families (parent-facing marketing; not in the Play Families programme) |
| **Session** | 3–8 minutes; a level takes 30–90 seconds |
| **Platforms** | Android phones (portrait), tablets, Chromebooks and Android TV (landscape); iPhone and iPad prepared |
| **Business model** | Free with optional ads; one optional purchase, Dockside Premium |
| **Package** | `com.eqbbusiness.docksidedispatch`, Unity 6000.3.28f1 |

## Design pillars

1. **Think one move ahead.** No timers. Every level is solvable, and a Hard level is won by planning, not by tapping matches.
2. **Calm and cosy.** A harbour at golden hour that follows the player's clock; soft sounds; ships sail off to a horn.
3. **Fair to the player.** No sign-up, no ads in the first levels of each mode, videos only when the player asks for one,
   no ads on TV, and Premium never locks phone, tablet or PC play.
4. **Readable by everyone.** Every colour has a symbol, the UI fits every screen from a small phone to a TV, and the
   tutorials follow the system's motion setting.

## Core rules

- **The yard:** a grid of stacked containers above the quay. Row 0 sits next to the quay; a container can only move when
  it has a clear path to the quay.
- **The berths:** 2–3 ships wait at the quay. Each wants one colour and has 3–4 slots.
- **A tap:** the crane loads the container onto a waiting ship of its colour with room. With no such ship, it goes to
  the **holding bay** (5 slots).
- **A full ship** sails away (horn) and the next one docks. Containers waiting in the bay load by themselves when a
  matching ship arrives.
- **Win:** every ship dispatched. **Lose:** the holding bay is full, or no container can move.

## Two modes

| Mode | What you do | Vehicles |
|---|---|---|
| **Load** | Fill the waiting ships from the container yard | Ships, 3–4 slots |
| **Unload** | A ship has come in full: lift each container out of the hold onto the truck of its colour; full trucks drive off down the dock road | Trucks, 2 slots (two short containers or one long one) |

- Unload unlocks once Load level 5 is cleared, with a "New mode unlocked" card (Try Unload / Keep loading; players who
  keep loading are reminded two levels later).
- Each mode has its own campaign and level counter; coins and boosters are shared.
- The mode menu shows both modes (side by side in landscape), each with its next level and a HARD tag where it applies.
- Unload uses Load's difficulty curve with one extra colour from level 5 (small trucks turn over quickly, which would
  otherwise make the middle levels too easy).

## Elements and when they arrive

| From level | Element | Rule |
|---|---|---|
| 1 | Colours and symbols | 2 colours on level 1, 3–4 from level 2 |
| 2 | Fewer berths than colours | The holding bay starts to matter |
| 4 | **Long containers** | Fill 2 cells in the yard and 2 slots on a ship, truck or the bay |
| 8 | **Locked containers** | Open when the container carrying their key has been sent off |
| 12 | **Mystery containers** | Show their colour only once they have a clear path out |
| 15 | Five colours | |

From level 31 the late game rises gently in blocks of ten. Inside each block some levels lean one way (more locks,
more mystery containers, more long containers), so neighbouring levels feel different.

**Hard levels:** every 5th level. A fuller yard and, up to level 20, one berth fewer, so a Hard level can't be won by
tapping matches. A HARD tag on the level pill, a "Hard level" banner, "Hard level cleared!" and 1.5× coins. The level
after a Hard level is a breather.

## Boosters

| Booster | What it does | Coins when you run out |
|---|---|---|
| **Extra Berth** | One more holding-bay slot (up to 7) | 60 |
| **Crane Lift** | Lifts any one container straight out of the stack, even a boxed-in one (not a locked one) | 90 |
| **Undo** | Takes back the last move, even the one that filled the bay; revealed colours stay revealed. Also offered on the lose card. | 40 |

- New players start with 1 of each (players from before 0.7.6 kept their 3). Each booster's first tap shows a card with
  a 3D demo of what it does.
- Out of a booster: one more for a rewarded video, or buy it with coins.
- **Second chance** (once per level): +2 bay slots for a rewarded video or 120 coins. On TV, coins only.
- **Shuffle** was removed in 0.7.3 (20 Nov 2026): reshuffling colours could turn a solvable level into an unsolvable one.
  Undo replaced it: one move per use, 3 to start at the time, 40 coins.

## Levels

- **200 levels:** 100 per mode, baked to JSON (`Resources/Levels`). Past level 100 a mode loops levels 81–100.
- **Generation:** deterministic from the level number (`LevelGenerator`), with the knobs above (yard size, colours,
  berths, fill, long chance, locks, mystery share).
- **Solvable:** the exhaustive solver (`Solver.Solve`) proves every level can be won.
- **Rated by simulated players:**
  - a casual player (`Solver.CasualWinRate`) must land in the level's target band: a gentle first level, a rising curve,
    a dip on every Hard level, a breather after it;
  - a player who never plans (`Solver.GreedyWinRate`) must mostly fail a Hard level (at most 0.45 up to level 30), so a
    Hard win is earned.
- **20 ports,** a new one every 5 levels, so levels 1–100 never repeat a port: Hong Kong, Singapore, Dubai, Mumbai,
  Amsterdam, Los Angeles, Sydney, Rotterdam, Shanghai, New York, London, Hamburg, Tokyo, San Francisco, Rio de Janeiro,
  Cape Town, Istanbul, Venice, Barcelona, Seattle. Each has its own skyline and landmark lights (`PortSkylines`).
- **The sky follows the player's clock** (`SkyTheme`): sunrise, day, golden hour, dusk and night with stars and lit
  windows. Birds fly by now and then.

## Screens and onboarding

| Screen | What it holds |
|---|---|
| Mode menu | Load and Unload cards with their next level, HARD tag and NEW badge |
| Level | Yard, quay and berths (or the ship's hold and the dock road), the holding bay, level pill, ships/trucks count, coins, pause, the three boosters |
| Win / lose cards | Win: coins (and, from **0.8.0**, double coins and the Hard-level booster). Lose: Undo, +2 bay slots (video or coins), Retry. |
| Pause | Resume, then icon tiles: Modes, Awards, Privacy, Sound, Reminders, Restart; Remove ads / Unlock the full game (gold); test tools in test builds. **0.8.0** adds Music and Vibration tiles, and the gold button becomes Shop (Premium is inside it). |
| Premium card | What it gives on this device, the store price, Restore (App Store only) |
| Privacy | Personalised ads and "don't sell or share"; the privacy policy (its address as text on TV) |

**Tutorial cards** (`TutorialView`, `DemoStage`): each new idea arrives on a card that plays a looping mini 3D demo,
rendered on its own layer into a texture: how to play, the holding bay, long, locked and mystery containers, each
booster on its first tap, and the Unload unlock. Cards measure their own text and scale to the safe area. Android's
"Remove animations" (iOS Reduce Motion) makes the demos play once and hold.

## Platforms

- **Phones:** portrait only, from 16:9 to tall 20:9+, safe areas kept clear.
- **Large screens** (smallest width 600 dp or more: tablets, Chromebooks, unfolded foldables, PC): either way round. In
  landscape the HUD and boosters move to side columns.
- **Android TV / Google TV:** landscape with overscan margins. The remote moves a focus ring over containers and
  buttons; OK taps, Back cancels. No ads on TV. The first 15 levels of each mode are free; Premium unlocks the rest. TV
  wins pay 30 coins instead of 20, to make up for the missing videos. ARMv7 and ARM64, OpenGL ES 3 first, then Vulkan
  (older GLES2-only TVs can't run Unity 6).
- **iOS (prepared, not released):** iPhone portrait and iPad in either orientation with resizable windows; Apple's
  tracking prompt, Game Center, iOS reminders. The Mac steps are in [BUILD_IOS.md](BUILD_IOS.md).

## Economy and monetisation

| Earn | Coins |
|---|---|
| Level won | 20 (30 on TV) |
| Hard level won | 1.5× |
| **0.8.0:** double coins | a rewarded video on the win card doubles that win's coins (not on TV) |

| Spend | Coins |
|---|---|
| Extra Berth / Crane Lift / Undo | 60 / 90 / 40 |
| Second chance (+2 bay slots) | 120 |

**Ads** (LevelPlay; phones, tablets and PC only):
- Rewarded videos are always the player's choice: +1 booster, the second chance (and, from 0.8.0, double coins).
- Interstitials only after a won level, from level 6 of the mode being played, at most every 2 levels and every 5
  minutes; a rewarded video restarts the 5-minute timer. Never on TV, never with Premium, and a win that brings the
  rating card, the reminder question or the Unload unlock card has no ad.

**Purchases** (Unity IAP 5.4.3):
- **Dockside Premium** (`premium_unlock`, non-consumable, INR 250 on Play): removes interstitials on every device with
  the account; on TV it unlocks every level. Checked against the store at each launch, so it carries over and a refund
  takes it back.
- **0.8.0 Shop** (the gold Shop button in the pause menu, and "Get coins" on the out-of-booster card):
  - **Starter bundle** (`starter_bundle`, US$1.99, once per account): 500 coins and 3 of each booster.
  - **Coin packs** (consumable): `coins_small` 500, `coins_medium` 3,000, `coins_large` 7,000 coins, at US$0.99 / 4.99 /
    9.99. Each order is paid out once, by its transaction ID.
  - Remove ads (Premium), or Unlock the full game on TV; Restore purchases on iOS.
- **0.8.0 Hard-level booster award:** every Hard level cleared gives 1 free booster, taking turns Extra Berth, then Crane
  Lift, then Undo, shown on the win card.

## Services

| Service | What it does |
|---|---|
| GameAnalytics | Level start / complete / fail, boosters, coins, ads (shown, clicked, failed with a reason), Premium business events with the receipt, errors; custom dimensions for device (phone / tablet / TV), free / premium, start boosters |
| LevelPlay mediation | Unity Ads, Google AdMob and InMobi on Android. Mintegral, Liftoff (Vungle) and Meta are parked until their accounts are approved ([LevelPlayParked/README.md](LevelPlayParked/README.md)). iOS app key and ad units set; iOS AdMob waits for an iOS app ID. `app-ads.txt` at eqbsolutions.com. |
| Google Play Games | Silent sign-in, 17 achievements (First Dispatch, Harbour Hand, Dock Master, Harbour Legend, Change of Shift, Yard Boss, Unload Legend, Around the World, Clean Sheet, Comeback Captain, Night Shift, Crane Operator, Key Holder, Mystery Solved, Long Haul, Fleet Commander, Convoy Leader) |
| Game Center (iOS) | The same 17, IDs `dockside.<name>` |
| Reminders | Opt-in from our own card after an early win; three local reminders at 1, 3 and 7 days, moved into 11:00–20:00; cancelled when the app opens; switch under Pause. Nothing leaves the device. |
| Review prompt | The store's own rating card straight after a win: first after 6 cleared levels, then only after 7 days and 10 more levels, at most 4 times, never on TV. It takes that win's ad slot. |
| Privacy | A consent card for the EU, UK and Switzerland before any ad loads; "don't sell or share" (US states); Apple's tracking prompt on iOS (skipped if the player declined consent); the privacy policy at https://eqbsolutions.com/game/privacy-policy, linked from Pause > Privacy and the consent card |

## Audio

**As built (0.7.7):** 13 synthesised sound effects: tap, crane, land, bay, berth, lift, reveal, unlock, blocked, the
ship's horn, win, lose and click. One Sound switch. No music.

**0.8.0, background ambience instead of music** (synthesised in-house, so no licence; streamed; its own Music tile):
- **Load:** a mellow, distant sea of slow swells, a faint breeze, now and then a soft bird call, and a far-off
  ship's horn every few minutes.
- **Unload:** the same distant sea and the low murmur of the town, with a far-off horn now and then.
- **Level:** a background bed, not music: well under the sound effects, only heard when the player listens for it
  (after the team's test on 30 Nov found the first version too loud and intrusive).

**0.8.0, vibration:** short vibrations on taps, a ship's departure, the win and a blocked move, with the VIBRATE
permission and a Vibration tile (Android phones and tablets, never TV).

## Accessibility

- Every colour has its own symbol (circle, triangle, square, diamond, plus), so the game can be played by shape alone.
- No timers anywhere.
- Text never below 36 px at the design size; titles fit one line, then wrap and grow the card.
- The system's motion setting (Android "Remove animations", iOS Reduce Motion) holds the tutorial demos still.
- Every button and container can be reached with a remote, gamepad or keyboard.

## Tech

| Area | How |
|---|---|
| Engine | Unity 6000.3.28f1, URP, Input System, IL2CPP; Android ARMv7 + ARM64, target API 36, min 26 |
| Rules | Pure C# `Core` assembly (`LevelData`, `GameSession`, `Solver`, `LevelGenerator`) with no UnityEngine; it emits events that `GameController` plays back as animations |
| Art | Built in code: generated meshes, the `Dockside/Flat` palette shader, the `Dockside/Water` shader, port skylines as flat meshes; Fredoka font |
| UI | uGUI built at runtime (`HudView`, `UiFactory`, `ModeMenuView`), `ScreenInfo` + `OrientationScaler` for every screen, `NavInput` for remotes |
| Data | PlayerPrefs (`SaveData`, keys `dd.*`) |
| Build | `BuildTools`: test-tools APK, signed AAB (upload key kept outside the repo), iOS Xcode project and Simulator; R8 with `proguard-user.txt`; from 0.7.8, resource shrinking and edge to edge |
| Tests | EditMode tests for the rules, generator, solver and levels (60) |

## Changes from the concept note

| Concept (§8.1) | As built | Why |
|---|---|---|
| Boosters Extra Berth, Crane Lift, **Shuffle** | **Undo** instead of Shuffle (0.7.3) | Shuffle could make a solvable level unsolvable |
| Interstitials from about level 15 | From level 6 of each mode, every 2 levels and 5 minutes | Ad revenue starts earlier; the first levels of each mode stay ad-free |
| No-ads pack US$4.99 | Dockside Premium, INR 250 on Play: no interstitials, and the TV unlock | One purchase that also serves the TV |
| Portrait phones only | Tablets, Chromebooks and **Android TV** with the remote, no ads on TV | A living-room, family angle (0.7.6) |
| One mode | **Unload** mode added (0.6.0) | A second way to play the same rules |
| Rewarded double coins | Not built; coming in 0.8.0 | |
| Starter bundle US$1.99 | Not built; coming in 0.8.0, with coin packs | |

**Not built (yet):**
- the meta loop: port stars, restoring harbour landmarks, new districts, daily shipping contracts;
- the long-term loop: seasonal trade routes, weekly leagues, co-op crew events, the Harbour Pass (US$4.99 a month);
- refrigerated containers on a timer, and stacked cranes;
- Play Games cloud save (the post-launch roadmap's next item); leaderboards were dropped.
