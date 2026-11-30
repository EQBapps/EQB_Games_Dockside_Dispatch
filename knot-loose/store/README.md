# Knot Loose: store listing and the Prototype A ad test (PLAN.md, M4)

## Rules for every listing, ad and post

Knot Loose is marketed to adults and families, like Dockside Dispatch. It stays outside the Play Families program. Avoid:
- Wording aimed at children ("kids", "children", "ages 7+", "educational", "learning game").
- Learning-outcome claims ("boosts memory", "trains your brain"). Plain facts are fine: "learn to tie 24 real knots".
- Superlatives and calls to action Play rejects ("best", "#1", "download now"), and emoji in the title.
- Any suggestion that the knots are safe for real loads: listings end with the "for fun and practice only" line.

## Listing text (`play/listings/`)

| | Text |
|---|---|
| App name (30 max) | **Knot Loose: Rope Untangle** (25). Alternative to A/B test later: *Knot Loose: Untie & Tie Knots* (29). |
| Short description (80 max) | Untangle the ropes, top rope first, then learn to tie the real knots you undid. (79) |
| Short description, early access | Early access: untangle the ropes, then tie the real knots you just undid. (73) |
| Full description | `main_en.txt` (launch) and `early_access_en.txt` (the test build: 40 levels, 6 knots) |

Category: Puzzle. Tags: Puzzle, Casual, Relaxing. Contact email: the same as Dockside's.

**Privacy policy:** Knot Loose needs its own page; Dockside's names Dockside, its Premium and its game modes throughout.
`privacy-policy.html` is Knot Loose's, adapted from Dockside's (same company, partners, rights and contact sections; Knot
Loose's saved data, analytics events, purchases and Settings menu). **Live at
https://games.eqbsolutions.com/knot-loose/privacy-policy/** (28 Nov 2026; on the EQB Games site, folder
`/var/www/games.eqbsolutions.com/knot-loose/privacy-policy/`). Put that address in Play Console > App content > Privacy
policy. The game links to it from Settings and the privacy consent card. Re-upload the file after any edit.

## Graphics

| File | Use |
|---|---|
| `../../branding/knot-loose/KnotLoose_Icon_Play512.png` | App icon, 512 x 512 |
| `play/feature_graphic_1024x500.png` | Feature graphic |
| `play/screenshots/phone_01..08.png` | Phone screenshots, 1080 x 1920, captioned |
| `play/screenshots/tablet_01..08.png` | 7-inch and 10-inch tablet screenshots, 1920 x 1200, captioned |
| `play/screenshots/chromebook_01..08.png` | Chromebook screenshots, 1920 x 1080, captioned |
| `play/screenshots/tv_01..08.png` | Android TV screenshots, 1920 x 1080, the game's TV screen as it is (no captions) |
| `play/tv_banner_1280x720.png` | Android TV banner for Play (the game's own copy is 320 x 180) |
| `play/foldable/01..08_*.png` | Foldable screenshots, captioned: unfolded 1:1 (1600 x 1600) and 4:3 (2048 x 1536), the outer screen folded 10:16 (1200 x 1920), then 3:4 (1536 x 2048) and the same shapes again; the three Play requires come first |

Screenshots (the harbour at sunset, Lantern Bay's own look, whatever the time of day): `python Tools/promo/store_shots.py` captures every scene at every device size in the open Editor, then adds the
captions (`capture` / `compose`, a device or scene name to redo just that one). Raw captures go to `play/raw/` (not kept in
git). The feature graphic: `python Tools/promo/make_ads.py <clips> store`.

Upload 8 per device: Play shows the first 3 or 4 most; their order is the board, a knot level, the lesson, Tie-it.

## Data safety (Play Console > App content > Data safety)

Based on what the game and its partners collect (see `privacy-policy.html`). Check each partner's own Data safety
guidance before submitting (Google Play SDK Index: Unity LevelPlay and its networks, GameAnalytics, Play Games Services).
The answers should match Dockside's form, with the extra purchase item.

- Does the app collect or share any of the required user data types? **Yes.**
- Is all collected data encrypted in transit? **Yes** (every partner uses HTTPS).
- Can users request that their data be deleted? **Yes**: by email (privacy policy, section 10); Play Games data from the
  player's Play Games profile.
- Account creation: **none** (the app doesn't have accounts; Play Games sign-in is Google's).

| Data type | Collected | Shared | Optional? | Purposes |
|---|---|---|---|---|
| Location > Approximate location (from the IP address, by ad partners) | Yes | Yes (ad networks) | No | Advertising or marketing, Analytics, Fraud prevention, security and compliance |
| App activity > App interactions (levels, boosters, Tie-it, achievements) | Yes | No | No | Analytics, App functionality (achievements) |
| App activity > Other actions (ads seen, clicked, completed) | Yes | Yes (ad networks) | No | Advertising or marketing, Analytics |
| App info and performance > Diagnostics (error reports, SDK stability) | Yes | No | No | Analytics, App functionality |
| Financial info > Purchase history (purchase started, completed or cancelled; no payment details) | Yes | No | No | App functionality (each coin order paid out once), Analytics |
| Device or other IDs (advertising ID, the GameAnalytics install ID) | Yes | Yes (ad networks) | No | Advertising or marketing, Analytics, Fraud prevention, security and compliance |

Not collected: name, email, contacts, photos, files, precise location, health, messages, web history. Payment details stay
with Google Play. "Shared" here means sent to the ad networks for their own use; GameAnalytics works as our service
provider, which Play counts as collected, not shared.

Other App content answers: ads **Yes**; target audience **13+** (not designed for children, outside Families); content rating
questionnaire as Dockside (no violence, gambling, user content or chat); app access: nothing locked behind a login.

## Music (in the game)

Four licensed stock tracks (the team's purchases, 30 Nov 2026; the source zips are kept outside the repo), trimmed to
loop with a fade at each end and loudness-matched, in `KnotLoose/Assets/_Game/Resources/Music/`. Streamed Vorbis at 32 kHz
(quality 0.3): about 4.4 MB in the build.

Loudness cap (team decision, 30 Nov: "max 32 dB, it is a bit loud at times"): `Tools/level_music.py` holds every 3-second
stretch at or under -32 dB as a phone hears it in the game (350 Hz high-pass, times the Music volume 0.38; the same
measure as Dockside's -32 dB ambience), and a mostly quiet track's swells to 6 dB over its own median. Seto Harbour's
swells came down up to 4.3 dB (now at most -36), Kujira Point up to 2.5 dB; Lantern Bay and the calm theme barely moved.
Rerun it after replacing a track.

| File | Track | Plays |
|---|---|---|
| `music_seto.ogg` | MARiAN, "Sunrise" (2:20, whole) | Seto Harbour levels, and the harbour home while it is the player's port |
| `music_lantern.ogg` | RV Studio, "Background" (1:30, whole) | Lantern Bay |
| `music_kujira.ogg` | "Atmospheric Nature Landscape" (short instrumental version, first 2:52) | Kujira Point |
| `music_calm.ogg` | "Ambient Calm Relaxing" (first 3:02) | Hoshi Reef; the lessons, Tie-it and the Knot Log |

**YouTube and other videos:** "Sunrise" is registered with Content ID (Identifyy / Haawk). A store video or Short using it
will be claimed: clear the claim with the licence (https://www.haawk.com/whitelist), or use another track in videos.

## Ad creatives (`ads/`)

Made by `python Tools/promo/make_ads.py <clips> all` (about 15 s each; the listing video 26 s). Each opens on a different hook, which
is what the test compares:

| Hook | Files | Opening line | Tests whether people respond to... |
|---|---|---|---|
| toprope | `knotloose_toprope_v/s.mp4` | "Only the TOP rope can move" | the core rule as a challenge |
| fail | `knotloose_fail_v/s.mp4` | "Wrong rope? SNAP!" | a mistake (fail openings often stop the scroll) |
| bowline | `knotloose_bowline_v/s.mp4` | "Can you untie a bowline?" | a real, named knot |
| learn | `knotloose_learn_v/s.mp4` | "Learn real sailor knots" | the lessons and Tie-it |
| hard | `knotloose_hard_v.mp4` | "Every 5th level fights back" | difficulty |
| satisfying | `knotloose_satisfying_v.mp4` | "So satisfying..." | the pull itself |
| listing | `knotloose_listing_l.mp4` | logo, then each feature | the Play listing video (upload to YouTube) |

`v` = 9:16 (TikTok, Reels, Shorts, Google App campaigns), `s` = 1:1 (Facebook and Instagram feeds), `l` = 16:9.
The end card says "Free on Google Play": only run them once the early-access listing is live.

## In-app products (Play Console > Monetise > Products > In-app products)

Play only lets you add products once a build that uses billing has been uploaded (any track; internal testing is fine).

| Product ID | Name | Type | Price | What it gives |
|---|---|---|---|---|
| `premium_unlock` | No ads | One-time, non-consumable (managed product) | US$3.99 | No ads between levels; on TV, every level after the first port |
| `starter_bundle` | Starter bundle | One-time, non-consumable (managed product) | US$1.99 | 500 coins, 3 of each booster, the Captain's Brass rope style |
| `coins_small` | Pouch of coins | Consumable | US$0.99 | 500 coins |
| `coins_medium` | Bag of coins | Consumable | US$4.99 | 3,000 coins (20% extra) |
| `coins_large` | Chest of coins | Consumable | US$9.99 | 7,000 coins (40% extra) |

The IDs must match exactly. Set each product **Active**, and let Play set the local prices from the US price for every
country (the launch is worldwide). In Play Console's one-time products a consumable is a product the app consumes after
each purchase: there is no separate setting; the game confirms (consumes) each coin order once it has added the coins.
App Store Connect gets the same IDs later: the first two as non-consumables, the coin packs as consumables.

Product images (1:1, 32-bit PNG, no text or branding): `branding/knot-loose/product_coins_small_1080.png` (a pouch),
`_medium_1080.png` (an open sack), `_large_1080.png` (a chest), made by `python Tools/make_branding.py coins`.
Tags: `coins_small`: coins, currency, small pack, consumable, puzzle · `coins_medium`: coins, currency, medium pack,
bonus coins, consumable · `coins_large`: coins, currency, large pack, bonus coins, consumable.

## The test, step by step

1. **Play Console** (needs you): create the app *Knot Loose*, package `com.eqbbusiness.knotloose`.
   - Fill in the app content forms as for Dockside: privacy policy, ads (yes), data safety (GameAnalytics, LevelPlay),
     target audience 13+ (not designed for children), content rating.
   - Upload a release AAB to **open testing**, so the game has a public "early access" store page.
   - Paste `early_access_en.txt`, the icon, feature graphic and screenshots.
2. **US creative test, about US$500** (GDD: CPI ≤ US$0.70, playable-ad CTR in the top quartile).
   - Meta (Advantage+ app campaign) or TikTok, Android, United States.
   - One ad set per hook, the same budget each, 5–7 days. No hook gets more spend early.
   - Compare CTR, installs per 1,000 impressions (IPM) and CPI per hook. Keep the 2 best.
3. **Retention test, US$500–1,500**, in a low-cost English-speaking market (the Philippines, or India).
   - The 2 best hooks only. GameAnalytics measures day-1 retention (pass: 40% or more) and day-0 playtime
     (pass: 15 minutes or more).
4. **Go / no-go** against the GDD's Prototype A pass bar. A miss on CPI with good retention means fixing the creatives, not the game.

**Playable ad** (the GDD's CTR measure), in `ads/playable/`:
- `knot_loose_playable_mraid.html`: for LevelPlay (ironSource Ads), Unity Ads, Meta, Mintegral and Liftoff. It is MRAID 2.0: it waits for the ad to be on screen, and "Play free" calls `mraid.open` with the Play listing.
- `knot_loose_playable_google.zip`: for Google Ads HTML5 (Exit API, 320 × 480 and up).
- `preview.html` opens in any browser.

It's level 15 (Seto Harbour, Hard), with the real ropes and rules. Each build is about 100 KB, with everything inline.
Rebuild with `python Tools/promo/make_playable.py <level.json>`. The level JSON comes from `Tools/levels`
(`dotnet run -c Release -- adexport <LevelsDir> 15 level15.json`), which checks each rope's blockers against the game's
rules. Check it in each network's playable preview tool
before a campaign.
