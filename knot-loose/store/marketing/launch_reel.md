# Knot Loose: the launch reel (3 December 2026)

An "out now" reel for the Google Play launch. It starts from the 20-second script, plays everything at 0.6x so each
pull is easy to follow, and goes on from the untied Bowline to its lesson and to tying it in Tie-it, and ends on a card with a QR code to the Play listing: 45 seconds in all. It is built from the trailer's gameplay clips (no new recording) by `Tools/promo/make_launch_reel.py`, with the
game's own sounds (at their normal pitch) and the trailer's original synthesised score. There is no voiceover yet
(see "Voiceover").

| File (`store/video/`) | Size | Use |
|---|---|---|
| `knotloose_launch_reel_vertical_1080x1920.mp4` | 9:16, 45.0 s | Instagram Reels, YouTube Shorts, Facebook Reels, TikTok, WhatsApp Status |
| `knotloose_launch_reel_landscape_1920x1080.mp4` | 16:9, 45.0 s | X, Facebook feed post |

H.264 + AAC, 30 fps, about -15 LUFS. The mp4s are git-ignored: keep a copy. The raw clips are in `D:\EQB\Promo\kl_trailer`.

**Rebuild:** `python Tools/promo/make_launch_reel.py D:\EQB\Promo\kl_trailer [vertical|landscape|all] [--preview] [--vo voice.wav]`
The speed is `mt.PACE` near the top of the script; scene lengths there are in game time (on screen they last 1/0.6 as long).

## Storyboard

| Time | On screen | Text |
|---|---|---|
| 0:00-0:04 | Close-up of level 18, a real knot (the Bowline) cut into pieces; the finger pulls the first rope | **This knot looks impossible...** |
| 0:04-0:12 | Level 14 in the game frame: ropes pulled free one by one, top rope first | **Until you find the right rope.** |
| 0:12-0:21 | Montage: Lantern Bay (44), Kujira Point (74), Hoshi Reef (104, a tarp), a Hard level (20, "No timer, only hearts") | **No rush. Just pure untangling.** |
| 0:21-0:24 | Back on the Bowline: the last rope comes free, Level cleared ("You untied the Bowline. Now learn to tie it!"), the win chime | - |
| 0:24-0:28 | The Bowline lesson card: four steps with pictures and Kamo's trick | **Learn the knot step by step** |
| 0:28-0:38 | Tie-it: lead the rope along the dots; OVER or UNDER at a crossing; pull it tight, "Knot tied!" | **Then tie it yourself** (tags: Lead the rope through / Over or under? / Pull it tight) |
| 0:38-0:45 | End card on the morning harbour: logo, **OUT NOW**, Free to play, the official Google Play badge, a QR code to the Play listing ("Scan to get it on Google Play"), Search "Knot Loose". Vertical: one column. Landscape: the QR code on the right | |

The video opens straight on gameplay (no studio logo, no fade from black) and its last frame holds the end card.

## Changes from the brief

- Speed and length: everything plays at 0.6x, the knot lesson and Tie-it are added, and the end card holds 7 s so the QR
  code can be scanned, so the reel runs 45 s, not 20 s.
- QR code: `https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose` (`PLAY_URL` in the script),
  checked by decoding a rendered frame of each cut.
- "Until you find the right **thread**": the game's pieces are ropes, so the caption says **rope**.
- "Knot Loose - **Free** on Google Play": the game has in-app purchases, so the card says **Free to play**, with the
  official "Get it on Google Play" badge (`eqb-games-site/assets/img/google-play-badge.png`, not scaled up or tinted).
- "A finger drags one pin/end, making it look even tighter": in the game a pinned rope can't move; the hook shows the
  first real pull on the Bowline instead. (A wrong pull that snaps back is in the trailer's `fail_l16` clip if wanted.)
- "No internet required" (voiceover only): the levels are all in the app and the code carries on offline, but it
  hasn't been checked on a phone in airplane mode. Check that before recording the line, or leave it out.
- X: a 16:9 cut is made (the landscape layout); no 1:1 crop.

## Voiceover

No voice is recorded; the reel works muted, as most reels are watched. To add one, record these lines (a calm, warm
voice, unhurried to match the 0.6x pace) as one WAV that starts at 0:00, then rebuild with `--vo voice.wav`. The music
dips under the voice. It writes `..._vo.mp4` next to the plain cut.

| Starts | Line |
|---|---|
| 0:00 | "Ever stare at a mess and just want to fix it?" |
| 0:05 | "In Knot Loose, every tangle has a clean way out. You just have to spot the right order." |
| 0:13 | "No timers. No internet needed. Just calm, satisfying puzzles for a five-minute break." |
| 0:22 | "Every few levels, the tangle is a real sailor's knot." |
| 0:25 | "Learn it step by step..." |
| 0:29 | "...then tie it yourself: over, under, and pull it tight." |
| 0:38 | "Unwind your brain. Knot Loose is free to play, now on Google Play." |

## Links

Play Store, with a referrer so installs show by source in Play Console (Acquisition reports):
`https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose&referrer=utm_source%3D{platform}%26utm_medium%3Dsocial%26utm_campaign%3Dkl_launch`
Replace `{platform}` with `instagram`, `youtube`, `facebook`, `x` or `whatsapp`.

## Post text

The same rules as every listing: written for adults and families; no "kids", "learning" or "educational"; no "best",
"#1" or "download now"; no emoji in titles; no Japanese script.

### Instagram Reel (vertical)

```
This knot looks impossible... until you find the right rope.

Knot Loose is out now on Google Play. Ropes lie over and under each other, and only the one on top can slide free. Read the tangle, pull them free one by one, and every few levels untie a real sailor's knot, then learn to tie it yourself.

200 levels across four harbour ports. No timers. Free to play.

Get it on Google Play: link in bio. iPhone coming soon.

#KnotLoose #PuzzleGame #CosyGames #RelaxingGames #IndieGame #MobileGames #AndroidGames #SailorKnots #NewGame
```
- Bio link: the Play link with `utm_source%3Dinstagram`.
- Cover frame: the end card (about 0:40) or the hook (0:01).

### YouTube Shorts (vertical)

- **Title:** `This knot looks impossible... Knot Loose, out now on Google Play #Shorts` (72 characters)
- **Description:** the Instagram caption, with the Play link (`utm_source%3Dyoutube`) instead of "link in bio".
- **Pinned comment:** `Free to play on Google Play: https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose`

### Facebook (Reel: vertical; or feed post: landscape)

```
Knot Loose is out now on Google Play.

It's our second game: a calm rope puzzle set in a sunlit harbour. Only the rope on top can slide free, so read the tangle and pull them free one by one. Every few levels it's a real knot cut into pieces: untie it, learn it with Kamo the gull, then tie it yourself.

- 200 levels across four harbour ports
- 24 real knots to untie and tie
- No timers, play at your own pace
- Phones, tablets, Chromebooks and Android TV
- Free to play

https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose&referrer=utm_source%3Dfacebook%26utm_medium%3Dsocial%26utm_campaign%3Dkl_launch

#KnotLoose #PuzzleGame #CosyGames
```

### X (landscape video; 256 characters, with the link counted as 23)

```
This knot looks impossible... until you find the right rope.

Knot Loose is out now on Google Play: a calm rope puzzle with 200 levels, 24 real knots to untie and tie, and no timers. Free to play.

https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose&referrer=utm_source%3Dx%26utm_medium%3Dsocial%26utm_campaign%3Dkl_launch

#KnotLoose #PuzzleGame #IndieGame
```
