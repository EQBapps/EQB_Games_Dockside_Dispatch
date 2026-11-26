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

Category: Puzzle. Tags: Puzzle, Casual, Relaxing. Contact email and privacy policy: the same as Dockside's, on games.eqbsolutions.com.

## Graphics

| File | Use |
|---|---|
| `../../branding/knot-loose/KnotLoose_Icon_Play512.png` | App icon, 512 x 512 |
| `play/feature_graphic_1024x500.png` | Feature graphic |
| `play/screenshots/phone_01..06.png` | Phone screenshots, 1080 x 1920, captioned |
| `../KnotLoose/Assets/_Game/Branding/TV_Banner.png` | Android TV banner (320 x 180; make a 1280 x 720 copy before the TV release) |

Made by `python Tools/promo/make_ads.py <clips> store` from clips recorded with `Tools/promo/rec.py`.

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

The IDs must match exactly. Set each product **Active**. App Store Connect gets the same two IDs as non-consumables later.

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

A playable ad (the GDD's CTR measure) is not built yet: it needs an HTML5 version of one level. Build it if the video
CTRs come in close to the bar.
