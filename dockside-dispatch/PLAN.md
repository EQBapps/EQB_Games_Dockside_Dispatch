# Dockside Dispatch: build plan

The milestones as they happened, then what comes next. The design is in [GDD.md](GDD.md). ✅ done · 🔄 in progress ·
⬜ to do · 🙋 needs something from the team.

**Published:** 0.7.7 (17), live in production on Google Play. **Built, waiting on the device test:** 0.7.8 (18).
**In progress:** 0.8.0 (19).

## Folder layout

| Path | What it is |
|---|---|
| `GDD.md` | The game as designed and built |
| `PLAN.md` | This plan |
| `DocksideDispatch/` | The Unity project (Unity 6000.3.28f1) |
| `art-direction/` | Four art directions; **A, Golden Hour Harbour**, was chosen |
| `store/` | Play listing (`listing.md`, `play/`), App Store listing (`app-store/`), privacy policy, `app-ads.txt`, marketing, promo videos |
| `Tools/` | Store screenshots (`make_store.py`, `make_appstore.py`), promo videos and Shorts (`promo/`) |
| `LevelPlayParked/` | Ad-network adapters taken out until their accounts are approved |
| `BUILD_IOS.md` | The Mac steps for the App Store build |

## History

### Prototype (17 Nov 2026)
- ✅ Market research and the concept note (`research/01-top-charts-market-research.md` §8.1); art direction A chosen. (5305686)
- ✅ Unity project; core rules, solver, level generator, the Golden Hour scene, HUD and boosters. (a13ce5a, cb6bb6d)
- ✅ Play-test fixes and the art pass: low gantry crane, shader water, detailed containers and ships; first Android APK. (4f441f0, b81158a)
- ✅ 0.2.0: Fredoka font, flat palette shading, rounded containers, game logo and icon. (ba0c1bd)
- ✅ Tutorial, sound effects, LevelPlay ads and GameAnalytics wired in. (72bd803)

### 0.3 – 0.5 (17–18 Nov)
- ✅ 0.3.0: LevelPlay ad units and GameAnalytics keys. (7fdc435)
- ✅ 0.4.0: time-of-day skies, famous port skylines, bird fly-bys, the coin economy. 0.4.1: Crane Lift animation. (0bff7dc, db5ca95)
- ✅ 0.5.0: 100 levels, store listing art, release-safe test tools; Crane Lift no longer lifts locked containers. (70b8e19)
- ✅ 0.5.1: 20 port skylines, one per 5 levels, so levels 1–100 never repeat a port. (73ab8d9)
- ✅ Privacy policy drafted, then with EQB's company details, India DPDP Act rights and a Grievance Officer. (d0db2df, 042c479)

### 0.6 (18 Nov)
- ✅ 0.6.0: **Unload mode**, the mode menu, redesigned ship, bay and crane, a rewarded-ad fix. (da750bc)
- ✅ 0.6.1: the Unload unlock flow, new app icon and game logo. (8dd72dc)
- ✅ Test-tools builds: Go to level picker; test tools behind `DOCKSIDE_TEST_TOOLS`. (ae8d853)

### 0.7.0 – 0.7.2: first release (19–23 Nov)
- ✅ Play Store set-up: signed AAB, hosted privacy policy, refreshed listing; an organization developer account, so no
  closed-test rule. (3b68635)
- ✅ 0.7.0 (10): local reminder notifications; Google Play Games sign-in and 17 achievements. (0f6c79f, a2e2f8b, 3a1c2b3)
- ✅ 0.7.1 (11): Unload trucks no longer deadlock at the lane entry. (cefb2a5)
- ✅ 0.7.2 (12): Unload trucks never wait on traffic; first interstitials only after level 6. (4447618)
- ✅ `app-ads.txt` live; policy effective 1 Dec 2026. (33f93bb)
- ✅ **0.7.2 (12) approved and live in production, 23 Nov.**

### 0.7.3 – 0.7.5 (20–23 Nov)
- ✅ 0.7.3 (13): **Undo replaces Shuffle**; animated tutorial cards with 3D demos; the icon pause menu. (7bd2d2e)
- ✅ 0.7.4 (14): tutorial cards that measure and scale themselves; Meta, Liftoff, Mintegral and InMobi adapters
  (AppLovin's publisher account was rejected, so its adapter was removed). (f57f12f)
- ✅ iOS App Store prep: Apple's tracking prompt, Game Center, iOS reminders, the iOS build. (ea11e3d)
- ✅ 0.7.5 (15): Google AdMob for Android. (718622e)

### 0.7.6 (24 Nov): big screens, TV and Premium
- ✅ Tablets, Chromebooks and PC in landscape; Android TV and Google TV with the remote, no ads on TV.
- ✅ Harder early levels: twists arrive at 4 / 8 / 12 / 15, Hard levels every 5th with fewer berths up to level 20,
  levels picked on the casual and greedy win rates; 1 starting booster for new players.
- ✅ **Dockside Premium** (`premium_unlock`, INR 250): no interstitials; the TV unlock after 15 levels per mode.
- ✅ ARMv7 + ARM64, OpenGL ES 3 then Vulkan, for TVs. (414d6cf)
- ✅ Live in production, 24 Nov.

### 0.7.7 (25–28 Nov): **live in production**
- ✅ R8 code shrinking; the in-app review prompt; GameAnalytics coverage (Premium business events, ad clicks and
  failures, errors, custom dimensions); the TV mode menu no longer covers the logo; Phase 0 store assets. (39e4d10)
- ✅ Promo videos, the YouTube banner; weekend Shorts and their builder. (bbc8e6a, c4d763c)
- ✅ iPhone and iPad support, the Mac build guide, App Store screenshots. (3b0cd68)
- ✅ The privacy policy one tap away: Pause > Privacy and the consent card (the address as text on TV). (aac3357)
- ✅ Store bundle built 28 Nov, release notes (`store/play/listings/release_notes_0.7.7.txt`). (83b9900)

## Next

### 0.7.8 (18): Play's recommended actions (built 28 Nov, 8bc262d)
- ✅ Edge to edge on every Android version (androidx `EdgeToEdge.enable` at start-up).
- ✅ Leaner R8 rules (only the Unity classes called from Java are kept) and resource shrinking (the notification icons kept).
- ✅ Mintegral, Liftoff and Meta parked: they had no approved accounts, and Liftoff's SDK was the only user of the
  deprecated status-bar colour calls. Test APK 84.6 → 79.0 MB.
- ⬜ 🙋 Device test: edge to edge on Android 14 and 15+, notifications, ads, Premium, Play Games.
- ⬜ Store bundle and release notes. 0.8.0 includes all of this, so 0.7.8 may ship as part of it.

### 0.8.0 (19): feel, shop and rewards
- ✅ **Background ambience** instead of music: synthesised in-house (`Tools/make_ambience.py`, no licence), two seamless
  64 s loops streamed from disk (about 1.5 MB in the build), its own Music tile (`Runtime/Ambience.cs`).
  - Load: a mellow, distant sea (six slow swells a loop), a faint breeze, now and then a soft bird call; a far-off
    ship's horn every 2-4 minutes.
  - Unload: the same distant sea and the low murmur of the town; now and then a far-off horn (trucks, a car, a ship).
  - Tuned on the team's phones (30 Nov). The first version was "too loud and intrusive"; the second, all deep rumble,
    vanished on a phone speaker (which plays little below about 350 Hz). The third keeps the sound in the mid-range a
    phone can play (soft surf and a gentle wash, nothing above about 3 kHz, no hiss), gentle swells, and is levelled
    as a phone hears it. Then (team's choice) -32 dB on average, with each wave fading in to its peak over about 3.5 s
    and out over 4 s into a short lull (peaks about -27 dB, lulls about -45 dB), so the sea is heard rolling in and out.
- ✅ **Vibration** on taps, a ship's departure, the win and a blocked move; the VIBRATE permission; a Vibration tile
  (Android phones and tablets, never TV). After the team's test (30 Nov: nothing felt on wrong moves or a full bay)
  it plays through `Plugins/Android/HapticsBridge.java`: Android's tuned tick and click effects, a firm double buzz
  for a wrong move, a longer one when the bay fills; the first build's single 12-35 ms pulse was too weak on phones.
- ✅ **Shop**, from the gold Shop button in the pause menu (it replaces the Remove ads button) and "Get coins" on the
  out-of-booster card:
  - starter bundle `starter_bundle` (US$1.99, once per account): 500 coins and 3 of each booster;
  - coin packs `coins_small` / `coins_medium` / `coins_large`: 500 / 3,000 / 7,000 coins at US$0.99 / 4.99 / 9.99,
    consumable, each order paid out once by transaction ID;
  - Remove ads (Premium), or Unlock the full game on TV; Restore purchases on iOS.
- ✅ **Double coins:** a rewarded video on the win card doubles that win's coins (not on TV).
- ✅ **Hard-level booster award:** every Hard level cleared gives 1 free booster, taking turns Extra Berth, Crane Lift,
  Undo, shown on the win card.
- ✅ Docs: this plan, the GDD, the repo README.
- ✅ Built and checked in the Editor (30 Nov): 60 EditMode tests pass; the pause menu, shop, win card and out-of-booster
  card captured on a phone; the Load loop playing. Version 0.8.0 (19); release notes `store/play/listings/release_notes_0.8.0.txt`.
- ✅ **Released (30 Nov):** store bundle 0.8.0 (19) (146.2 MB, upload key verified) uploaded to **production at 100%** with
  the release notes in `store/play/listings/release_notes_0.8.0.txt`, through fastlane supply; sent for Google's review.
  Birds in the Load ambience now come after every second wave, about every 20 s (the team's choice).
- ⬜ 🙋 Device test of the 0.8.0 test APK (ambience, vibration, shop purchases with a license tester, double coins, the
  Hard-level award, edge to edge), then the store bundle.
- ⬜ 🙋 Create `starter_bundle` and the three coin packs in Play Console. Images: `store/play/iap/product_*_1080.png`
  (`Tools/make_products.py`); IDs, prices and tags: `store/listing.md`.
- ⬜ Store listing and screenshots updated for the shop and the ambience; release notes; store bundle.

### 0.8.1 (20): AdMob policy fixes (1 Dec)
An audit against AdMob's program policies (support.google.com/admob/answer/6128543) found three things to fix, done in the code:
- ✅ **Certified consent in the EEA, the UK and Switzerland.** AdMob only allows personalised ads there with consent from a
  Google-certified, IAB TCF consent tool. Our own yes/no card wasn't one, and it was shown only when the phone's region
  setting was European. Android now uses Google's User Messaging Platform (`Plugins/Android/ConsentBridge.java`,
  `Runtime/Ads/Consent.cs`, `com.google.android.ump:user-messaging-platform:3.1.0`): it decides from the player's location,
  and LevelPlay reads its answer itself. Ads start only once UMP allows ad requests. Pause > Privacy shows "Ad privacy
  choices" (Google's form again) where the player had to answer; "Do not sell/share" stays. iOS and the Editor keep our
  own card, now also shown for a European time zone. Test-tools builds act as if in the EEA, and Pause > Privacy has
  "Test: reset ad consent".
- ✅ **The ad break comes before the win card**, at the end of the level after a short pause, instead of after the Next
  level tap (AdMob's guidance: an ad straight after Next can catch a tap meant for the game). Same caps as before (from
  level 6, every 2 levels and 5 minutes; none with the Unload unlock card, the reminder question or the rating card).
- ✅ **Video buttons say what they are:** "Watch video: 2x coins", "Watch video: +2 slots", "Watch video: +1" (they were
  "Double coins", "+2 bay slots" and "+1 free", with only a video icon).
- ⬜ 🙋 AdMob > Privacy & messaging: create and publish the European regulations (GDPR) message for Dockside (Android),
  with the privacy policy link. Publish it before this update ships: without a message, UMP can't collect consent in Europe and the game keeps ads off there.
- ⬜ 🙋 Block gambling and casino ad categories in AdMob, Unity Ads and InMobi.
- ⬜ Device test with the test-tools APK, then the version bump, store bundle and release notes.

## Later

- ⬜ **Meta loop** (the concept's biggest missing promise): daily shipping contracts, and port stars that restore a
  landmark in each port.
- ⬜ Play Games cloud save.
- ⬜ 🙋 **iOS release:** Apple Developer enrollment, the App Store Connect app, then [BUILD_IOS.md](BUILD_IOS.md) on the
  Mac. An iOS AdMob app ID, then the iOS AdMob pod and `GADApplicationIdentifier`.
- ⬜ 🙋 Re-add Mintegral, Liftoff and Meta once their accounts are approved ([LevelPlayParked/README.md](LevelPlayParked/README.md)).
- ⬜ Weekly leagues and seasonal events (need a small server).
- ⬜ Move the code shared with Knot Loose into one internal Unity package (Knot Loose's PLAN.md, M9).

## Needed from the team

| When | What | Why |
|---|---|---|
| 0.7.8 / 0.8.0 | The device test (phone, tablet, TV) | Edge to edge, ads, purchases and Play Games on real devices |
| 0.8.0 | `starter_bundle`, `coins_small`, `coins_medium`, `coins_large` created and active in Play Console | The shop shows no prices until they exist |
| 0.8.0 | A final music decision: keep the synthesised ambience, or license tracks later. A stock-music licence normally covers one product, so Knot Loose's tracks can't simply be reused. | Audio |
| Later | Ad-network account approvals (Mintegral, Liftoff, Meta) | More fill |
| Later | Apple Developer enrollment, the App Store Connect app, an iOS AdMob app ID | The iOS release |
