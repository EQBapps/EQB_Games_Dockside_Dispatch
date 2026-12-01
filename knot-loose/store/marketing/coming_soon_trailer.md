# Knot Loose: the "coming soon" trailer (1 December 2026)

Two cuts of one cinematic trailer, built on Dockside's promo video template (footage framed on a gradient, the caption
beside it or above it, crossfades, the game's own sounds, an end card), with a cold open, a logo reveal, a full-screen
tour of the four ports and an original score added on top. Everything plays at 0.75x (`PACE` in the script), so each
caption and transition has time to be read.

| File (`store/video/`) | Size | Use |
|---|---|---|
| `knotloose_coming_soon_landscape_1920x1080.mp4` | 16:9, 75.8 s | YouTube (main video), Facebook feed post |
| `knotloose_coming_soon_vertical_1080x1920.mp4` | 9:16, 51.5 s | Instagram Reels, Facebook Reels, YouTube Shorts, TikTok |

H.264 + AAC, 30 fps, about -16 LUFS, true peak under -3 dB. The QR code on the landscape end card was checked: it opens https://games.eqbsolutions.com/#early-access.
The raw clips (2.2 GB) are in `D:\EQB\Promo\kl_trailer`, outside the repo. The mp4s are git-ignored (keep a copy); the `_preview.png` contact sheets are kept.

**Rebuild:**
1. With the project open in the Editor, run `python Tools/promo/rec.py <dir> trailer`. It records 12 shots in both shapes, and changes the Editor's PlayerPrefs, then puts them back.
2. Run `python Tools/promo/make_trailer.py <dir> [landscape|vertical|all] [--preview]`. The captions are in the `LANDSCAPE` and `VERTICAL` lists at the top of that file.

## Storyboard (landscape; the vertical cut is the same story, shorter, titles only)

| Shot | On screen | Text |
|---|---|---|
| Cold open | Lantern Bay at sunset, full screen, letterboxed, slow push-in, no menu | "A quiet harbour." / "And a lot of tangled rope." |
| Logo | The logo lands with a flash and a low hit, a light sweep | "A cosy rope puzzle" |
| Gameplay | Level 14, ropes pulled free | **Only the top rope can move.** Read the tangle, then pull the ropes free, one by one |
| Gameplay | Level 16, a wrong pull snaps back | **Wrong rope? It snaps back.** A wrong pull costs a heart. No timers, ever. |
| Level design | The four ports, full screen: Seto Harbour (morning), Lantern Bay (sunset), Kujira Point (midday), Hoshi Reef (night) | **Four harbour ports** |
| Level design | Boards from Lantern Bay, Kujira Point and Hoshi Reef | **200 levels.** Pegs, hatches, tarps and pulleys join the ropes as you sail on |
| Gameplay | Hard level 20, cleared | **Every 5th level fights back.** Hard levels pay extra coins |
| Knot level | Level 18: the bowline, cut into pieces and untied | **Real knots, taken apart** |
| Knot training | The bowline lesson | **Learn it step by step.** Four steps and a trick from Kamo the gull for every knot |
| Knot tying | Tie-it: over or under at each crossing, pulled tight | **Then tie it yourself** |
| End card | Hoshi Reef at night, blurred | Logo, **COMING SOON**, "to Google Play and the App Store", Google Play and App Store tags, games.eqbsolutions.com, and a QR code to the early-access form (landscape only) |

**Notes:**
- The logo is the game's own, with its 結 hanko stamp (a visual theme; no Japanese text is used anywhere in the video or posts).
- The store names are plain text tags, not the official badges. Apple's and Google's badge rules don't cover "coming soon". Once the listings are live, the real badges can go on the end card.
- The score is synthesised in the script. It is original, so YouTube's Content ID has nothing to match. The four licensed in-game tracks are not used.

## Links

- **Early access:** `https://games.eqbsolutions.com/?utm_source={platform}&utm_medium=video&utm_campaign=kl_coming_soon#early-access`
  - Replace `{platform}` with `youtube`, `instagram` or `facebook`.
- **Channels:** YouTube @EQBGames, Instagram @eqb.games, Facebook "EQB Games".

## Post text

The same rules apply as for every listing:
- written for adults and families;
- no "kids", "learning" or "educational";
- no "best", "#1" or "download now";
- no emoji in titles;
- no Japanese script.

### YouTube (landscape video)

**Title** (60 of 100 characters):
`Knot Loose | Coming soon to Google Play and the App Store`

**Description:**
```
Knot Loose is a cosy rope puzzle from EQB Games, coming soon to Google Play and the App Store.

Ropes cross over and under each other on the deck of a sunlit harbour, and only a rope with nothing lying on top of it can slide free. Read the tangle, pull the right rope, and clear the deck. Pull a pinned one and it snaps back.

Every few levels the tangle is a real sailor's knot cut into pieces: the bowline, the clove hitch, the reef knot and more. Untie it, learn it step by step with Kamo the gull, then tie it yourself in Tie-it: lead the rope through, choose over or under at every crossing, and pull it tight.

- 200 levels across four harbour ports: Seto Harbour, Lantern Bay, Kujira Point and Hoshi Reef
- 24 real knots to untie, learn and tie
- No timers. Every 5th level fights back.
- Pegs, hatches, tarps and pulleys arrive as you sail on
- Colour-blind friendly: every rope colour has its own pattern
- Phones, tablets, Chromebooks and Android TV
- Free to play

Get early access before launch:
https://games.eqbsolutions.com/?utm_source=youtube&utm_medium=video&utm_campaign=kl_coming_soon#early-access

Also from EQB Games: Dockside Dispatch, a calm harbour puzzle, on Google Play.

The knots in the game are for fun and practice only. Don't rely on them to hold real loads.

0:00 A quiet harbour
0:12 Only the top rope can move
0:24 Four harbour ports, 200 levels
0:47 Real knots: untie, learn, tie

#KnotLoose #PuzzleGame #CosyGames
```
The chapter times match the 75.8 s cut (at 0.75x). YouTube needs at least three chapters, starting at 0:00, each at least 10 seconds long. If the cut changes, the scene start times are printed by `make_trailer.py`'s scene list (landscape: logo 0:08, gameplay 0:12, wrong rope 0:19, ports 0:24, levels 0:34, hard 0:42, knot 0:47, lesson 0:53, Tie-it 0:58, end card 1:07).

**Tags:**
`Knot Loose, rope puzzle, untangle puzzle, knot puzzle, sailor knots, tie knots, bowline, cosy game, relaxing puzzle game, mobile puzzle game, Android game, iPhone game, EQB Games, coming soon, game trailer`

**Pinned comment:** `Coming soon to Google Play and the App Store. Get early access: games.eqbsolutions.com`

### Instagram (Reel: the vertical video)

**Caption:**
```
A quiet harbour. And a lot of tangled rope.

Knot Loose is our new cosy rope puzzle. Only the top rope can move: read the tangle, pull them free, then learn and tie the real knots you just undid. Bowline, clove hitch, reef knot and 21 more.

200 levels across four harbour ports. No timers.

Coming soon to Google Play and the App Store. Early access: link in bio.

#KnotLoose #PuzzleGame #CosyGames #RelaxingGames #IndieGame #MobileGames #Knots #SailorKnots #GameTrailer #ComingSoon
```
- Put the early-access link, with `utm_source=instagram`, in the bio.
- Cover frame: the logo shot (about 0:07).
- Use the video's own sound, not a trending track: it's cut to the music.

### Facebook (feed post: landscape video; or a Reel: the vertical video)

```
Our second game is nearly here.

Knot Loose is a cosy rope puzzle set in a sunlit harbour. Ropes lie over and under each other, and only the one on top can slide free. Every few levels the tangle is a real knot cut into pieces. Untie it, learn it step by step with Kamo the gull, then tie it yourself.

- 200 levels across four harbour ports
- 24 real knots to untie and tie
- No timers, and a hard level every fifth one
- Phones, tablets, Chromebooks and Android TV

Coming soon to Google Play and the App Store. Want to play it before launch? Join early access:
https://games.eqbsolutions.com/?utm_source=facebook&utm_medium=video&utm_campaign=kl_coming_soon#early-access

#KnotLoose #PuzzleGame #CosyGames
```
- **For a Facebook Reel**, use the Instagram caption, with the link written out instead of "link in bio".

### YouTube Shorts (optional: the vertical video)

- **Title:** `A quiet harbour. A lot of tangled rope. Knot Loose, coming soon #Shorts` (71 characters)
- **Description:** the Instagram caption, with the early-access link (`utm_source=youtube`) instead of "link in bio".
