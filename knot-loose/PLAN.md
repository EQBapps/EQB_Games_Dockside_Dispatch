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
- ✅ Casual-player win-rate rating and difficulty bands. Levels 26–200 tuned on 27 Nov. On 28 Nov the Hard levels were aimed tighter (within 0.05 of their target from link levels on; at 0.10 six of them, 65/110/125/145/155/175, landed 0.08–0.12 too hard). Hard levels 30–200 were re-baked; over 3,000 plays they are now 0.027 off on average, none more than 0.07 (before: 0.044, worst 0.12).
- ✅ Levels 1–40 baked to JSON (**KnotLoose > Bake Levels**). Every level 1–200 builds and can be cleared.

### M2. Board on screen (Direction A)
- ✅ Board fitting for any screen: portrait phones from 16:9 to 21:9, tablets both ways round, TV overscan, safe areas (checked in the Editor at every size in the matrix below).
- ✅ Rope renderer: a smoothed path, ink outline, colour body, twist pattern per colour, arrowhead tip, bollard tail, crossings drawn in depth order.
- ✅ Deck: planks, seams, rail, sky and sea strip in the Direction A palette.
- ✅ Tap to pull: tap matched to the nearest rope within half a cell; the rope snakes out along its path and exit lane, with speed lines and a sparkle where it leaves; a burst when the deck is clear.
- ✅ Blocked pull: the rope twitches and snaps back, the blocker flashes, a heart is lost.
- ✅ Remote and keyboard: the arrows move a gold highlight between ropes, OK pulls, Back pauses. ⬜ Try on a real Android TV remote.
- ✅ HUD: pause, level pill with port name, hearts, Kamo's banner, "Ropes freed" bar, Snip / Peek / Mend. In landscape, side columns.

### M3. Prototype A (playable, 40 levels)
- ✅ Win, lose and pause cards, stars, coins, second chance (coins for now; the rewarded video comes with ads in M6).
- ✅ Boosters: Snip, Peek, Mend, each introduced with 2 free uses (levels 4, 6 and 9), then bought with coins.
- ✅ Onboarding: Kamo's banner explains levels 1, 2, knot levels, pegs and Hard levels (placeholder Kamo); on level 1 a bouncing pointer marks the next rope to pull.
- ✅ Kamo explains (28 Nov, after a tutorial review): Kamo's bubble (Kamo pops in and bobs beside a speech bubble, with a sticker, his "emoji", on its corner) and a spotlight on the board (the board dims round the rope, element or button, a gold ring and a bouncing arrow) until the player has done the thing (`Tutorials.cs`, `KamoSpot.cs`). New poses (point, cheer, oops, in every outfit) and 15 cel stickers drawn by `Tools/make_branding.py kamo`. Tutorials that were missing: the "clear the way" rule (a rope with nothing on top that something lies across), hearts, stars (first win card), Peek / Snip / Mend on their first levels, the TV remote. Every element's first level spotlights one of it. One-time reactions: the first wrong pull of each kind (pinned, in the way, wrong-colour hatch, peg), the last heart, the first wet rope swelling. Checked in the Editor on phones (16:9 and tall), a 16:10 tablet and a TV. ✅ Step 3 (28 Nov, 462456b): reactions during play (streaks, wins), just-in-time hints, "Kamo's tips" in Settings.
- ✅ Sound effects: swish rising up a scale with each rope freed, pop, twang, horn and jingle (synthesised, `Tools/make_sfx.py`).
- ✅ Analytics events: level start, complete and fail, blocked pulls, boosters, coins. GameAnalytics keys for Android are in; ⬜ 🙋 iOS keys.
- ✅ Layout check captures at every target size (`captures/`).
- ✅ Android test build (APK) for the team's phones (`Builds/Android/KnotLoose-0.1.0-1-testtools.apk`): tested on a phone by the team (26 Nov), looks good. ⬜ Try it on a TV.

### M4. Prototype A test
- ✅ Play Console app: 0.3.0 (3) uploaded to testing (28 Nov; 0.2.0 (2) before it). ⬜ 🙋 Open testing, so it has an early-access store page. ✅ Store listing draft (`store/`): title, short and full descriptions (launch and early access), feature graphic, 6 captioned phone screenshots.
- ✅ 11 ad creatives from the build (`store/ads/`, `Tools/promo/rec.py` + `make_ads.py`, adapted from Dockside): 6 hooks (top rope, fail, bowline, learn, hard, satisfying) in 9:16 and 1:1, plus a 16:9 listing video. The test plan is in `store/README.md`.
- ✅ Playable ad (28 Nov): level 15 (Seto Harbour's Hard level) as one HTML file (`store/ads/playable/`, ~100 KB): the real level and rules (each rope's blockers come from the game's own `Board.CanPull`, checked on 20,000 random decks), hint, hearts, the out-of-hearts and deck-clear cards. One MRAID build (ironSource, Unity Ads and the other LevelPlay networks) and one Google Ads zip. Built by `Tools/promo/make_playable.py` from `Tools/levels` (adexport); `Tools/promo/test_playable.py` plays it in headless Edge on a phone, in landscape and on a tablet. ⬜ Test in each network's preview tool before the campaign.
- ⬜ 🙋 US CPI/CTR campaign (about US$500) and a low-cost-market retention campaign (US$500–1,500).
- ⬜ Go / no-go on the Prototype A pass bar.

### M5. Prototype B: Tie-it and the first chapter
- ✅ Knot definition format (`Core/KnotDef.cs`): strands written as moves on the grid, the object (rail, cleat), over / under at every crossing in laying order, where Tie-it picks the rope up, and 4 steps. Checked by `Validate()` and the EditMode tests.
- ✅ Knot-level tool (`Core/KnotLevelBuilder.cs`): the knot is laid on the grid and cut into pieces. Cuts are chosen to break every place a piece would cross itself and every circle of pieces lying on each other; the solver then rejects cuts whose exit lanes deadlock, and the generator adds decoys round the knot (they come off first). One more piece at a time if a knot needs it.
- ✅ Chapter 1's 6 knots (`Core/KnotLibrary.cs`) as knot levels 3, 7, 12, 18, 23 and 28 (re-baked) and as lessons: overhand, figure-eight, clove hitch (on a rail), bowline, reef knot (two ropes), cleat hitch (on a cleat). The bowline was redrawn with room along its working end: the first drawing deadlocked on every cut.
- ✅ Tie-it (`Runtime/TieItScreen.cs`, `KnotView.cs`): drag the glowing end along the dots; gold rings end each step; over (solid, on top) and under (dashed, beneath) lanes with OVER / UNDER chips before every crossing; a wrong lane makes the end wait at the crossing (27 Nov; it used to spring back to the last ring, which on a phone meant redoing a whole step after one slip), off the dots it just waits; a lane is picked by a clear move to one side or by tapping the OVER / UNDER chip; Kamo shows the right lane after 2 misses; hold-and-release tension meter with a green zone; cinch with sparkles and the horn. Tap mode (switch on screen, always on with a remote) moves the end ring to ring and picks lanes with up / down. First guided tie: +30 coins and 1 booster; the "try it with a shoelace" card and the safety note. Checked in the Editor in portrait and landscape.
- ✅ Knot-lesson screen (`Runtime/KnotLessonScreen.cs`): name, Japanese name and use, 4-step diagram (each step's new rope bright, the rest faded, an arrow for the way the end goes), the steps written out, Kamo's trick, Tie it! / Next level. Opened from the knot level's win card (Learn the knot).
- ✅ Knot Log, From memory and Daily knot modes (built in M6).
- ⬜ 🙋 A sailing instructor checks chapter 1's lessons.
- ⬜ Test against the Prototype B pass bar.

### M6. Meta game and monetisation
- ✅ Harbour home screen (`HarbourScreen.cs`): the harbour view (sky, islands, sea, a sailing boat, the pier), logo, coins, the current port's card (levels cleared, knots learned), Play with the level number, the daily knot and the Knot Log. Returning players start here; new players go straight to level 1. Pause has Harbour and Settings.
- ✅ Knot Log (`KnotLogScreen.cs`): a tab per port, 6 knot cards each with the diagram once learned, names, the Mastered stamp and best time; "Untie it on level N" for the rest. A knot's page is its lesson with Tie from memory.
- ✅ From memory Tie-it: rings only, Show path (then no Mastered stamp), stars (3 = no wrong lanes and tight first time), best time, Mastered stamp +25 coins.
- ✅ Daily knot: once a day, one of the learned knots, rings only; +20 coins plus 5 a day of streak (up to day 7).
- ✅ Chapter rewards (rope styles, Kamo outfits). ✅ The four ports drawn (27 Nov, `Runtime/HarbourArt.cs`, `Art.Look`): Seto Harbour in the morning with its torii in the sea, Lantern Bay at sunset under strings of paper lanterns, Kujira Point overcast with a whale's tail by the boat, Hoshi Reef at night with stars, a crescent moon and the lighthouse lit; the home screen shows the player's current port and each level the sky of its own. ⬜ Weekly league (below).
- ✅ Harbour home, second pass (28 Nov, the team's request): the sky follows the player's clock as in Dockside (`DayClock.cs`: morning, midday, afternoon, sunset, night; T steps through them in test builds), with each port's character on top (Kujira Point greyer, Lantern Bay's lanterns, lamps and windows lit from sunset). The sun sits in the open sky the logo and cards leave (sunset low on the horizon, bars of cloud across it; a crescent moon and stars at night). Each port has a real boat of its kind: a Seto Inland Sea fishing boat, a yakatabune hung with lanterns, a whale-watching boat, an Okinawan sabani. The lighthouse became a harbour light on a breakwater (red at Seto and Kujira Point, white at the others), placed for the layout so it is always on solid ground. Islands in two layers, each port's way (pines, houses, headlands, sandy islets with turquoise shallows). Gentle motion: wave crests swelling and fading, glints drifting, the boat bobbing, a gull now and then (still with Reduce Motion). Landscape: the logo moved top left so the harbour shows beneath it. ⬜ Redo the store screenshots' harbour shots (and the foldable set) once approved.
- ✅ Shop (`ShopScreen.cs`): Deals (No ads, starter bundle, Restore), Boosters for coins, Ropes, Kamo.
- ✅ Rope styles (7 palettes, each colour keeping its twist pattern) and Kamo outfits (raincoat, festival yukata, captain's coat; `Tools/make_branding.py outfits`): each port's 6 knots unlock its rope style and outfit, or buy them with coins; Captain's Brass only in the starter bundle (`Cosmetics.cs`).
- ⬜ Weekly league: needs a small server for the leaderboard; after soft launch.
- ✅ Ads in play (Android keys in): rewarded video for the second chance and for an empty booster (or coins); interstitials after a won level from level 10, at most every 2 levels and 5 minutes, never after a knot level, lesson or Tie-it, never on TV or with No ads. EU/UK consent card before any ads load; Settings has personalised ads and "don't sell or share". ⬜ 🙋 iOS LevelPlay app; gambling categories blocked in every network.
- ✅ Review prompt (fixed: it pointed at Dockside's Java class), after the 6th cleared level.
- ✅ Purchases in the game (Unity IAP): `premium_unlock` (No ads; on TV it unlocks the game) and `starter_bundle` (500 coins, 3 of each booster, Captain's Brass). ✅ Both active in Play Console (26 Nov; icons `branding/knot-loose/product_*_1024.png`). ⬜ Test purchases with license testers on the internal track. ⬜ 🙋 App Store Connect.
- ✅ Reminders (`Notifications.cs`): our own opt-in card after the 5th and 15th wins, then the system permission; three nudges at 1, 3 and 7 days, 11:00–20:00 only; Settings switch; Knot Loose's own notification icons (`Tools/make_notification_icons.py`; the copied settings pointed at Dockside's icons).
- Achievements (Play Games and Game Center):
  - ✅ Play Games Services project created (27 Nov; app ID 956216582888). Credentials for three signing keys (Play App Signing, upload, the debug key used by test APKs).
  - ✅ `GameServices.cs`: silent sign-in at start (not on TV), Settings > Achievements. Earned achievements are kept on the device and sent again at every sign-in, so players from before get credit for their levels and knots.
  - The 11 achievements: First Pull (level 1), Seto Harbour / Lantern Bay / Kujira Point / Hoshi Reef (levels 30/60/90/120), Long Haul (level 200), First Knot, Knot Keeper (10 knots), Master Rigger (20 knots), Clean Sweep (a Hard level without losing a heart), Daily Tie.
  - ✅ Created in Play Console from an import zip (27 Nov): `Tools/make_achievements.py` draws the 11 icons (512 × 512, no text, art inside the circle Play crops to) and writes the CSVs and zip in `branding/knot-loose/achievements/`. The plugin is set up with Play Console's resources XML (app ID in the Android manifest; IDs generated into `Runtime/Generated/KnotLoose/GPGSIds.cs`).
  - ✅ Achievements and Play Games Services published and active (28 Nov). ⬜ Check sign-in and unlocks on a phone with 0.3.0.
  - ⬜ 🙋 Game Center achievements in App Store Connect (IDs `knotloose.first_pull`, ...).

### M7. Content and polish
- ✅ Elements, part 1 (`Core/LevelElements.cs`): pegs (8), tied ropes (16: a gold knot over the crossing; the first tap loosens it, no heart), hatches (36: colour gates in exit lanes, only where every lane through them is their colour), wet ropes (46: a move counter on the rope; at 0 it swells, costs a heart and starts again; long enough for a player who frees it early). Each arrives with Kamo's banner on an easier level; levels 1–40 re-baked; 4 new tests.
- ✅ Elements, part 2: linked ropes (26: a short cord from a leader's bollard to a follower's tail; pulling the leader drags the follower up to 2 cells along its lane, stopping at anything in the way, so it can free or block others; the solver now searches every order when links are on the board) and tarps (61: a canvas cover hiding the crossings under it, and the knots on them, until a rope running under it has gone). Levels 1–40 re-baked; 4 new tests (21 pass).
- ✅ Linked ropes that make real order puzzles (27 Nov): every link level is built round a set piece (`Core/LinkPuzzle.cs`): a follower lying under a rope C whose exit lane crosses the follower's, another rope holding C down, and a leader free early. Pull the leader before C is gone and the follower is dragged into C's way: neither can ever move. Turned any of 8 ways and placed anywhere it fits, then the generator fills the board round it; level 26 has no rope holding C down (gentler). Careless but legal play now jams 3–48% of the time depending on the level (before, almost never). Levels 26–200 re-baked.
- ✅ Jammed boards: when nothing can move, a JAMMED! card explains it and offers a Snip or Try again, instead of letting the player tap away their hearts. Level 26's banner now says to pick the order.
- ✅ Pulleys (76; rule chosen by the team on 26 Nov: "backs out"): a rope whose exit lane meets a pulley leaves tail first, out past its bollard, so the lane behind its tail must be clear; a small arrow behind its bollard shows the way out. 2 new tests (23 pass).
- ✅ 200 levels baked (levels 41–200 with the .NET harness running the game's own Core code; all solvable; average 0.09 off their target win rate). ✅ Tuned (27 Nov): from level 26 the three closest boards are measured again over 1,500 plays before one is chosen (300 plays were too few once a wrong order can jam), every third candidate uses the gentler link puzzle, and the search keeps easing a level until it is within 0.10. Levels 26–200 re-baked: measured over 3,000 plays they are 0.048 off their target on average, none more than 0.12 (before: 0.072, and 14 levels past 0.15).
- ✅ Lesson drawings as smooth curves (team decision, 26 Nov: "smooth lesson curves"): `Core/KnotCurves.cs` holds a hand-shaped curve per knot for the lesson and Tie-it, checked against the grid version crossing for crossing (same strands, same order along every strand); the knot level keeps the grid. Every drawn knot has one (the figure-eight, clove, reef and cleat got theirs on 27 Nov). The test suite checks each crossing falls in the same Tie-it step on both versions.
- ✅ Port 2 knots (Lantern Bay): sheet bend (33), double sheet bend (38), round turn and two half hitches (43), rolling hitch (48), figure-eight loop, tied by following through (53), slipped reef knot (58). All fit the 9 × 11 deck; their levels re-baked, all solvable and within 0.15 of target. The double sheet bend and the figure-eight loop have crossings cell to cell, so no ordinary cut can take them apart: for such knots only, the level builder runs a second search that may leave a run of crossings out (a gap in one rope where the other runs through). Port 1 levels bake exactly as before.
- ✅ Ports 3–4, 9 of the 12 knots (27 Nov), each researched (Animated Knots, Wikipedia, NetKnots), with its grid version and lesson curve; their levels re-baked, all knot levels within 0.15 of target:
  - Kujira Point: trucker's hitch (63: a twisted loop, round the rail, back through the loop, two half hitches round both legs), halyard hitch (68), constrictor (73), timber hitch (83, three twists).
  - Hoshi Reef: anchor bend (93), buntline hitch (98), Carrick bend (103, alternating, ends on opposite corners), sheepshank (108), Ashley stopper (113).
  - Level builder: the big knots (the trucker's hitch needs 7 cuts just to break its circles) may go to 10 pieces, short knots down to 4, and from port 3 the search goes on while the best board is more than 0.15 off target. Searched after the old rules, so levels 3–58 bake exactly as before.
- ✅ The last three knots (30 Nov), so all 24 are in: alpine butterfly (78: two twists the same way, the bight through the gap between them; 8 crossings), bowline on a bight (88: the bowline in doubled rope with the bight as a collar round the doubled standing part; 16 crossings, drawn 8 x 10 so a cut can be cleared), agemaki (118: the sauvastika family, two interlocking overhands, from chineseknotting.org's method text and photos, drawn loose rather than dressed; 17 crossings). Levels re-baked: 0.56 / 0.57 / 0.51 against targets 0.58 / 0.57 / 0.56. `Tools/levels` gained `knot <index>` (validate, Tie-it step check, one-candidate build) and `cutstats`. ⬜ 🙋 The agemaki's over/under is a reconstruction: the instructor should look at it first.
- ⬜ 🙋 Instructor check of the new lessons, especially the rolling hitch (drawn as two turns across the standing part, then tucked like a clove hitch) and the figure-eight loop.
- ✅ Logo with Kamo, app icon and TV banner; a vector Kamo for the in-game banner (`Tools/make_branding.py`, sources in `branding/knot-loose/`).
- ✅ Game scene polish, first pass: plank grain, light edges and nail heads; the play area framed by a rope border with brass corner rings and the deck around it shaded; islands, clouds and a boat above the rail; glints drifting on the sea and a gull now and then (off with Reduce Motion); a sheen along every rope. ⬜ More to come with final art.
- ✅ UI pass (27 Nov, after a game-ui-design review): TextMeshPro instead of legacy text, with M PLUS Rounded 1c as SDF font assets (`KnotLoose > Build Text Fonts`) and one type scale for the whole game (`Runtime/TypeScale.cs`: Display 84, Hero 64, Title 54, Heading 40, Body 33, Caption 28, Overline 24; letter spacing on capitals, a soft shadow under light text; no more per-box best fit). Harbour home rebuilt: icon top bar, a left-aligned port card (tag, name, levels, knots), a bigger PLAY, icon tiles; the scene gains a torii in the sea, a lighthouse and gulls, and the coils behind the cards moved to the pier ends. Settings use switches; shop cards left-aligned. Fixes: the harbour logo was squeezed (UI art was rounded to power-of-two sizes; `UiTextureImport` now keeps its shape) and the boot splash cut off Kamo's head (2:1 splash logos, `Tools/make_branding.py splash`). Second pass (27 Nov): the win card's reward line (coin and gold +amount), card buttons kept to one line, the Knot Log's locked tiles and its status line on the knot page, and lesson headers and harbour tiles sized to their real width; checked in the Editor at phone portrait, 4:3 tablet landscape and 1080p TV. ⬜ Check on real devices.
- ⬜ 🙋 Final Kamo art (6 expressions, 3 outfits).
- ✅ Music (30 Nov): four licensed tracks from the team, trimmed to loop, loudness-matched and streamed (`Runtime/Music.cs`, `Resources/Music/`, about 4.4 MB in the build): Seto Harbour, Lantern Bay and Kujira Point each have a theme; Hoshi Reef shares the calm theme that plays in the lessons, Tie-it and the Knot Log. Crossfades between screens; its own Music switch in Settings, apart from Sound effects. Track list and the Content ID note for videos: `store/README.md`. Then (30 Nov, the team: "a bit loud at times") capped at -32 dB as a phone hears it, as in Dockside, and Seto Harbour's swells held to 6 dB over its usual level (`Tools/level_music.py`).
- ✅ Sounds the GDD asked for (30 Nov, `Tools/make_sfx.py`): Kamo chirps, cheers and squawks as he pops in; Tie-it's rope rub as the end slides, a creak building with the tension, then the cinch and a horn toot.
- ✅ Haptics fixed and switchable (30 Nov): the VIBRATE permission was missing from the manifest, so no phone ever vibrated; it is in `ScreenFeatures.androidlib` now, with a Vibration switch in Settings (Android phones and tablets). Then (30 Nov, after Dockside's device test found the single short pulse too weak to feel) the same fix as Dockside: `Plugins/Android/HapticsBridge.java` plays Android's tuned tick and click, a firm double buzz for a blocked pull, a wet rope swelling or a wrong Tie-it lane, a longer one when the deck jams or the hearts run out (new), and a heavy click for a cleared deck (new) or a knot pulled tight.
- Not needed (team decision, 27 Nov): no Japanese localisation of the game. And no Japanese script in the game at all (team decision, 30 Nov): the knots' Japanese names are gone from the lessons, Knot Log and cards; Japan stays in the look (ports, boats, the hanko stamp in the logo). So no native-speaker check is needed. With English only, the font atlases are static and Latin-only (plus accented letters and currency signs for local prices, with Liberation Sans as the fallback), and the font files left the build: about 3 MB less in the download, which covers most of the music (1.0.0 test APK: 91.0 MB against 89.4 MB for 0.3.4, +1.5 MB net).
- ⬜ 🙋 After launch (team decision, 30 Nov): a sailing instructor checks all 24 lessons. Look hardest at: the rolling hitch, figure-eight loop, halyard hitch (the last tuck: sources differ), buntline hitch, timber hitch (three twists drawn as three crossings), and whether the round turn and two half hitches (43) shows the hitches running the right way along the rope.

### M8. Launch (worldwide)
- Store listings, screenshots, privacy and data safety (27 Nov):
  - ✅ Screenshots for every device family after the UI pass: 8 each for phone (1080 x 1920), tablets (1920 x 1200), Chromebook (1920 x 1080, captioned) and Android TV (1920 x 1080, plain), plus the TV banner at 1280 x 720. `Tools/promo/store_shots.py` captures them in the Editor and adds the captions; rerun it after UI changes.
  - ✅ Listing text: 24 knots (30 Nov, all drawn); achievements added.
  - ✅ Knot Loose's own privacy policy (`store/privacy-policy.html`; Dockside's names Dockside throughout), live at https://games.eqbsolutions.com/knot-loose/privacy-policy/ (28 Nov), and linked in the game: Settings and the privacy consent card (on TV the address is shown as text). ⬜ 🙋 Enter the address in Play Console (App content > Privacy policy).
  - ✅ Data safety answers in `store/README.md`. ⬜ 🙋 Enter them in Play Console with the listing, screenshots and the App content forms.
- ✅ Economy check before soft launch (28 Nov): 3,000 simulated players of each kind through the 200 levels, using the game's casual-player model, which is weaker than a real player:
  - A player who never spends holds about 1,900 coins by level 50 and 6,800 by level 200. That is enough to buy every rope style and outfit for coins (about 4,800 in all), so the shop is the coin sink for savers.
  - A player who buys the 120-coin second chance after each loss stays at about 100–350 coins all game. They are short of 120 on about 40 Hard-level losses, which is where a rewarded video or a purchase comes in.
  - A player who takes the video second chance watches about one rewarded video every 1.5 levels.
  - Hard levels now pay 30 coins instead of 20, as in Dockside: the GDD's values mirror Dockside, but the bonus had been left out.
  - The prices (Peek 40, Mend 60, Snip 90, second chance 120) stay until real data comes in.
- ✅ Coin packs (30 Nov): `coins_small` 500, `coins_medium` 3,000, `coins_large` 7,000 (US$0.99 / 4.99 / 9.99), consumables in the shop's Deals; each order pays out once (its transaction ID is remembered). ⬜ 🙋 Create them in Play Console.
- Left-handed layout: dropped for launch (team decision, 30 Nov).
- 🔄 Worldwide launch (team decision, 30 Nov; no soft launch): version 1.0.0 (8) to production in every country, then tune the economy from the data.
  - ✅ 30 Nov: store screenshots re-taken for every device family (no Japanese text; the TV banner had lost its logo, fixed); phone, 7- and 10-inch tablet and TV shots, the TV banner, the description (24 knots, coin packs) and launch release notes uploaded with fastlane; 1.0.0 (8) uploaded to production as a draft (Play only takes drafts from the API until an app's first release).
  - ⬜ 🙋 In Play Console: Production > Countries/regions, add every country (none selected yet); start the 1.0.0 (8) rollout; upload the Chromebook and foldable screenshots (`store/play/screenshots/chromebook_*.png`, `store/play/foldable/`; the API has no slot for them); send for review.

### M8.1. AdMob policy fixes (1 Dec, for the first update after 1.0.0)
An audit against AdMob's program policies (support.google.com/admob/answer/6128543) found three things to fix, done in the code:
- ✅ **Certified consent in the EEA, the UK and Switzerland.** AdMob only allows personalised ads there with consent from a Google-certified, IAB TCF consent tool. Our own yes/no card wasn't one, and it was shown only when the phone's region setting was European, so players in Europe with another region format were never asked. Android now uses Google's User Messaging Platform (`Plugins/Android/ConsentBridge.java`, `Runtime/Ads/Consent.cs`, `com.google.android.ump:user-messaging-platform:3.1.0`): it decides from the player's location, and LevelPlay reads its answer itself. Ads start only once UMP allows ad requests. Settings shows "Ad privacy choices" (Google's form again) where the player had to answer. "Don't sell or share" stays. iOS and the Editor keep our own card, now also shown for a European time zone. Test-tools builds act as if in the EEA, and Settings has "Test: reset ad consent".
- ✅ **The ad break comes before the win card.** It used to show after the player tapped Next level, which AdMob's guidance says can catch a tap meant for the game. It now comes at the end of the level, after the celebration and a short pause, and only when one is due (from level 10, at most every 2 levels and 5 minutes; never after a knot level, nor when the rating card or the reminder question takes the turn). Next level then goes straight on.
- ✅ Rewarded video buttons already say what they cost and give ("+2 hearts · Watch a video", "Watch a video" for a booster), so no change.
- ⬜ 🙋 AdMob > Privacy & messaging: create and publish the European regulations (GDPR) message for Knot Loose (Android), with the privacy policy link. Publish it before this update ships: without a message, UMP can't collect consent in Europe and the game keeps ads off there.
- ⬜ 🙋 Block gambling and casino ad categories in AdMob, Unity Ads and InMobi (and in LevelPlay where offered).
- ⬜ Device test with the test-tools APK (consent form, Ad privacy choices, ad break before the win card), then a store bundle.

### M8.2. 1.0.1 (9) (3 Dec)
- ✅ Version 1.0.1 (9). It carries M8.1, GameAnalytics coin item types (purchase, rope_style, outfit; events were being dropped) and R8 rules for Play's 1.0.0 warnings (EdgeToEdge keeps its real names so the edge-to-edge check can see it; Billing and Play Games internals renamed).
- ✅ Release notes: `store/play/listings/release_notes_1.0.1.txt`.
- ✅ New test build: KnotLoose › Build Android APK (test tools, no ads) (`KNOTLOOSE_NO_ADS`): plays as on a TV for ads (no ad SDK, no consent questions, boosters and second chances for coins), for play-testing.
- ⬜ 🙋 Device test, then upload `Builds/Android/KnotLoose-1.0.1-9.aab` to production.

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
| ✅ Done | GDD v2 approved; name **Knot Loose** and app ID `com.eqbbusiness.knotloose` confirmed (26 Nov 2026) | |
| Now | Direction A source files (the mock-up images or HTML behind the PDF), if you have them | So the in-game art matches the approved boards exactly |
| M3 | GameAnalytics: ✅ Android keys received; iOS keys still to come | Prototype A analytics |
| M4 | ✅ Play Console app (0.3.0 in testing, 28 Nov). Still needed: the ad-test budget and channel | The Prototype A test |
| M5 | A sailing instructor to check the lessons | No knot ships unchecked |
| M6 | LevelPlay: ✅ Android app key and ad units; AdMob: ✅ Android app ID in the manifest (its rewarded / interstitial units go into LevelPlay's AdMob setup). Still needed: the iOS LevelPlay and AdMob apps and their ad units | Ads |
| M7 | Kamo's final art (in-house or commissioned) and music | The placeholder Kamo is fine until then |
| M7 | A native Japanese speaker with knot knowledge | The knots' Japanese names (no full localisation, 27 Nov) |
