# Weekend Shorts: 28–29 November 2026

Five vertical videos for YouTube Shorts, Instagram Reels, Facebook Reels and TikTok.
- Files: `store/video/shorts/` (1080 × 1920, 30 fps, 17–22 s with gameplay at 0.75x, H.264 + AAC at about -15 LUFS). The mp4s are git-ignored, so keep a copy of the folder.
- Rebuild: `python Tools/promo/rec_shorts.py <dir> all` (records from the open Editor), then (playback speed: PLAYBACK at the top of make_shorts.py)
  `python Tools/promo/make_shorts.py <dir>`.

Every video starts on moving gameplay with its hook already on screen. Captions sit in the upper-middle of the frame,
clear of the like/share buttons and the caption bar. Each one ends on the logo and "Free on Google Play".

## The five videos

| # | File | Hook (first frame) | What happens |
|---|---|---|---|
| 1 | `1_one_slot_left.mp4` | "One wrong tap and the holding bay is full." | Level 9, Singapore at sunset: one free slot left, a long container in the bay. The key goes out, the lock opens, the ships sail, "Level complete!" |
| 2 | `2_zero_timers.mp4` | "Zero timers. Just clean harbour sorting." | Unload level 34 at night, trucks leaving one after another. No music, only the game's own sounds. |
| 3 | `3_wrong_move.mp4` | "Both go on a ship. Only one wins." | Level 18, Mumbai: A and B both fit a waiting ship. Take A and the holding bay fills. Rewind, take B, level cleared. Ends "Can you clear Mumbai?" |
| 4 | `4_sky_follows_clock.mp4` | "The sky in this puzzle follows your clock." | The same Hong Kong level from 8:00 to 22:00, then Singapore, Dubai, Amsterdam, Tokyo and Venice at night. "20 ports. Plays offline." |
| 5 | `5_tv_no_ads.mp4` | "A harbour puzzle for your TV. No ads." | The TV version with the remote's gold cursor, then a slow zoom onto the colour symbols. |

### Changes from the brief (so every claim is true)

- **#3:** The brief's hook was "90% of players tap the Mystery Container first."
  - We have no data for "90%", so the video doesn't claim it.
  - A mystery container can't be tapped until its path is clear. Only then does its colour show, so the brief's opening move can't happen in the game.
  - The video uses a real trap instead, found by searching every move on the level. At move 10 of level 18, two containers can each go straight onto a ship. One of them leaves a level that can no longer be won.
- **#5:**
  - The game is single-player, so "co-op" is out.
  - On Android TV the first 15 levels of each mode are free, and one purchase unlocks the rest. So the end card says "No ads on Android TV · 15 free levels per mode", not "free on Android TV".
  - The living-room footage still needs filming (see below). Until then this cut shows the game's TV build on a drawn TV.
- **#4:** The sky follows the phone's clock in five steps: morning, midday, afternoon, sunset and night. It doesn't change minute by minute. The times on screen (8:00, 12:00, 15:00, 18:30, 22:00) each fall in one of those steps.

### To film for #5 (optional, makes it stronger)

1. Use a phone, held vertically. Show the TV in a lived-in room, with a hand on the remote in the foreground, for 3–4 seconds.
2. Use an adult's hand, and keep children's faces out of shot.
3. Send the clip over. It replaces the first 4 seconds; the captions and the end card stay.

## Schedule (IST, the audience's evening and weekend peaks)

| When | Video | Why then |
|---|---|---|
| Sat 28 Nov, 11:00 | #1 One slot left | The strongest hook goes out first, when weekend scrolling starts. |
| Sat 28 Nov, 20:30 | #2 Zero timers | A calm night-time clip for the evening wind-down. |
| Sun 29 Nov, 11:00 | #3 Wrong move | A challenge post. Answer comments through the day to keep it moving. |
| Sun 29 Nov, 17:30 | #4 Sky follows your clock | Goes out around sunset. |
| Sun 29 Nov, 20:30 | #5 TV, no ads | Family TV time. |

Post each video to all four platforms at the same time. On TikTok and Instagram, add the game's own sound as the
original audio, not a trending track: the clips are cut to their sound effects.

## Links

- **Bio / channel link:** `https://play.google.com/store/apps/details?id=com.eqbbusiness.docksidedispatch&referrer=utm_source%3D{platform}%26utm_medium%3Dshorts%26utm_campaign%3Dweekend_nov28`
  - Replace `{platform}` with `youtube`, `instagram`, `facebook` or `tiktok`.
  - Play Console then shows installs per platform under Store performance → Acquisition.
- **Custom store listings:** if the "Puzzlers" and "Families" listings exist, use their `listing=` links instead:
  - Puzzlers for #1 and #3;
  - Families for #5.
- **Pinned comment** on every post: `Search "Dockside Dispatch" on Google Play. Free, no timers, 200 levels.`

## Post text

The rules from `phase0.md` still apply:
- written for adults;
- no "kids", "learning" or "educational";
- no "best" or "#1";
- no emoji in titles.

YouTube titles are at most 100 characters and end with #Shorts.

**#1 One slot left**
- YouTube title: `One slot left in the holding bay. Can you clear it? #Shorts`
- Caption: `One wrong tap and the bay is full. Key first, then the lock, then the long container. Dockside Dispatch, free on Google Play.`
- Tags: `#puzzlegame #androidgames #mobilegames #cosygames #indiegame`

**#2 Zero timers**
- YouTube title: `No timers. Just harbour sorting at night. #Shorts`
- Caption: `Sound on. Trucks, cranes and nothing to rush. Dockside Dispatch, free on Google Play.`
- Tags: `#satisfying #relaxinggames #cosygames #puzzlegame #androidgames`

**#3 Wrong move**
- YouTube title: `Both go on a ship. Only one wins. Which would you pick? #Shorts`
- Caption: `A or B? One of them makes this Mumbai level impossible. Tell us which one you'd pick before the rewind.`
- Tags: `#puzzle #brainteaser #puzzlegame #androidgames #mobilegames`
- Reply to comments: confirm right or wrong picks, and never give away other levels' answers.

**#4 Sky follows your clock**
- YouTube title: `The sky in this puzzle game follows your clock #Shorts`
- Caption: `Morning, midday, sunset or night: the harbour matches the time on your phone. 20 world ports, plays offline.`
- Tags: `#cosygames #puzzlegame #androidgames #indiegame #gamedev`

**#5 TV, no ads**
- YouTube title: `A harbour puzzle on your TV, with no ads #Shorts`
- Caption: `Dockside Dispatch plays on Android TV with the remote. No ads on TV, and the first 15 levels of each mode are free. Colour-blind friendly symbols on every container.`
- Tags: `#androidtv #googletv #puzzlegame #familygamenight #cosygames`

## What to watch on Monday

- Per video:
  - YouTube: viewed vs swiped away; Instagram: 3-second hold.
  - Average view duration. Above 80% of 15 s means the hook worked.
- Comments on #3: if A/B picks are lively, make more "which one?" posts from other levels. The search can find more traps.
- Play Console installs by `utm_source` for 28 Nov – 1 Dec, compared with the weekend before.
