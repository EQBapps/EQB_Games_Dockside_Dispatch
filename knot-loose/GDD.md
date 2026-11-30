# Knot Loose: Game Design Document

Version 2 (26 Nov 2026), **approved**. It replaces the 20 Nov PDF (`Knot Loose Game Design Document.pdf`) and fixes the problems found in its review. Art direction A, **Sunlit Cel Harbour**, is approved. The task plan is in [PLAN.md](PLAN.md).

## What changed from version 1

| # | Area | Version 1 | Version 2 |
|---|---|---|---|
| 1 | Pull rule | A rope was "fixed" at one end but still left the deck. The exit route was not defined. | The tail is a loop over a bollard and slips off when the rope is pulled. The exit lane is the straight line from the tip to the board edge, and anything in it blocks. See [Core gameplay](#core-gameplay). |
| 2 | Knot levels | A knot was cut into 4–8 segments, which could deadlock. The "Knots" element shared its name with knot levels. | The cuts must leave a removal order, and the level tool rejects a knot board without one. The level-15 element is renamed **Tied ropes**. |
| 3 | Knot data | One path with ordered crossings. | 1–2 strands plus an optional object (post, ring, rail, cleat or another line). This covers bends and hitches. |
| 4 | Curriculum | Monkey's fist, Turk's head and heaving line knot. | All three are replaced by simpler knots: anchor bend, buntline hitch and Ashley stopper knot. The three removed knots return later as festival knots with their own wrapping mode. |
| 5 | Wet ropes | Locked until a Snip, so a level could need a booster. | A swollen rope costs 1 heart and its countdown restarts. No level ever needs a booster. |
| 6 | Prototype | 2 weeks for the puzzle, Tie-it and 6 lessons together. | Prototype A (2 weeks): the puzzle and the ad test. Prototype B (+2 weeks): Tie-it and the first 6 knots. |
| 7 | CPI target | Said "US test" but tested in a low-cost market. | CPI and click-through rate are measured in a small US campaign. Retention is measured in a low-cost market. |
| 8 | Content and pass | 150 levels and a $4.99/month pass at launch. | 200 levels at launch. The Captain's Pass waits for soft-launch data. The From-memory guide path is free for everyone. |
| 9 | Difficulty | Knot levels fell on the difficulty spikes. | Hard levels are every 5th level. Knot levels are never Hard levels. |
| 10 | Hint | Shimmer after 5 seconds. | Shimmer after 12 seconds. |
| 11 | Japanese | 「ひと結び」 for the overhand knot. | 「止め結び」. Every name is still checked by a native speaker. |
| 12 | Tech | In-app purchases were listed as new. iOS was not covered. | In-app purchases, Game Center, the tracking prompt and the iOS build are all reused from Dockside. Every screen size is supported from the first build. |
| 13 | Store policy | Not covered. | Same rules as Dockside: no kid-directed wording, not in the Families programme, and gambling ads blocked from the first day. |

## Overview

Knot Loose is a hybrid-casual rope-untangling puzzle set in an anime harbour town. Every few levels the player also learns to tie a real sailor's knot. It is EQB Games' second title, after Dockside Dispatch.

**Pitch:** Every tangle has an order. Pull the right rope first, then learn to tie the knot yourself, with Kamo the seagull deckhand.

| | |
|---|---|
| Genre | Escape / untangle puzzle with a knot-learning layer |
| Platforms | Android and iOS from the first build. Every screen size: phones in portrait; tablets, iPads, Chromebooks and foldables either way round; Android TV with a remote. |
| Session | 5–10 minutes. A level takes 20–60 seconds. |
| Business model | Free. Rewarded and capped interstitial ads, boosters, a no-ads purchase. |
| Art direction | A, Sunlit Cel Harbour: summer-anime cel shading and the mascot Kamo |
| Engine | Unity 6000.3 (6.3 LTS), reusing the Dockside Dispatch code |
| Name | **Knot Loose** (decided 26 Nov 2026). Store title "Knot Loose: Rope Puzzle"; Japanese store title むすび港 (Musubi Harbour). App ID `com.eqbbusiness.knotloose`. Logo: `branding/knot-loose/`. |
| Status | Design approved; Prototype A in progress |

**What makes it different:** ropes cross over and under each other, so the puzzle is about reading depth, not just finding clear paths. Each knot level is a real knot taken apart, and the Tie-it mini-game then teaches the player to tie it.

## Design pillars and audience

Four pillars decide every feature. A feature that serves none of them is cut.

1. **Relaxing but clever.** The main puzzle has no timers. A mistake costs a heart, and there is no timer fail. No level ever needs a booster to win.
2. **Every pull feels great.** The rope snakes out along its own path with a swish and a sparkle. This moment is what the ads show.
3. **You walk away knowing a real knot.** Every knot is correct and named in English and Japanese. Lessons are short and optional, but rewarded.
4. **A harbour you want to visit.** A sunny anime port town with a friendly mascot, readable at a glance on a small phone.

**Audience:** casual players aged 25–55 who like calm brain games and ASMR, plus anime fans and people who enjoy practical skills (sailing, camping, crafts). These are the same players as escape and sort puzzles, with a teaching hook most competitors lack.

**Store policy:** the same as Dockside Dispatch.
- Store copy is written for adults.
- No kid-directed wording, and no "educational" claims.
- Not in the Families programme.
- The target age group is declared as adults. Kamo and the cel style make an "appeals to children" review likely, so the store listing and the first-run screens are written with that in mind.
- Gambling and casino ad categories are blocked in every ad network before the first public build.

**Markets:** soft launch in the Philippines, Canada and Australia, as the research recommends. The game is in English only (team decision, 27 Nov 2026): Japanese is part of the theme (the knots' Japanese names, the 結 stamp, the ports), not a language of the game. Japan is not a planned market.

## Core gameplay

The player clears a deck of crossed mooring ropes by pulling them off one at a time, top rope first.

### The board

- The deck is a grid of **9 × 11 cells** (columns × rows).
- A **rope** is a chain of neighbouring cells, from its **tail** to its **tip**:
  - The tail is a loop over an iron **bollard**.
  - The tip is drawn as an arrowhead and points the way the rope slides out. Its direction is from the second-to-last cell into the last one.
- Two ropes may share a cell only as a **crossing**:
  - Both ropes pass straight through the cell, one across and one up-and-down.
  - Neither rope ends there.
  - One rope is on top. At the crossing, the rope on top is drawn whole and the one underneath is hidden.
- A rope never crosses itself.
- **Bollards and pegs are part of the deck.** They stay after their rope has gone.

### The rules

1. **Tap a rope to pull it.** Its tail loop slips off the bollard and the rope slides out tip first. It follows its own path, then runs straight along its **exit lane** and leaves the deck. The exit lane is the line of cells from the tip, in the tip's direction, to the edge of the board.
2. **A rope can be pulled only if both are true:**
   - It is on top at every crossing it still has.
   - Its exit lane has nothing in it: no other rope, bollard or peg.
3. **A blocked pull snaps back** with a twang and costs 1 heart. The rope that blocked it flashes, so the player learns why: the rope on top at a crossing, or the first thing in the exit lane.
4. **Win:** every rope is off the deck. **Lose:** all 3 hearts are gone.
5. **Second chance:** after a loss, once per level, +2 hearts for a rewarded video or 120 coins.

**No dead ends.** In the core rules, pulling a free rope never makes another rope harder to pull. Any free rope is a safe move, and the board can always be cleared. The challenge is *reading* which ropes are free. Linked ropes (level 25) are the first element that adds real order puzzles. From then on the solver searches every order.

**Reading the board.** A pullable rope gets a faint shimmer after 12 seconds without a move. This hint is switched off from level 20.

**Stars.** 3 stars for no hearts lost, 2 for one heart lost, 1 for any win. Stars count toward chapter rewards.

**Knot levels.** The ropes form a real knot taken apart, such as the bowline on level 18. Clearing it opens the knot lesson and the Tie-it mini-game. See [Knot curriculum](#knot-curriculum) for which levels these are.

## Game loops

Three nested loops:
- **Core loop (20–60 seconds a level):** read the tangle › tap a rope (top first) › it slides out or snaps back › deck clear: coins and stars › next level.
- **Meta loop (per session):** knot level won › knot lesson and Tie-it › Knot Log grows › port reward (rope style, Kamo outfit) › next knot, next port.
- **Long-term loop (weeks and seasons):** daily knot and streak › weekly league › seasonal festival port.

The knot lesson and Tie-it are the bridge from the puzzle to the meta game. Each knot learned grows the Knot Log and moves the player toward the next port.

## Mechanics and when they arrive

A new element arrives about every 8–12 levels. It always comes with a Kamo card and 2 easy levels to learn it. Elements never arrive on a Hard level (every 5th), so tied ropes, hatches and wet ropes start one level after the round numbers.

| From level | Element | Rule | What it adds |
|---|---|---|---|
| 1 | Over/under crossings | Only a rope with nothing on top can move | The core read |
| 8 | Pegs | Fixed posts on the deck. A rope's path bends round them, and a peg in an exit lane blocks it. | Route matters, not just order |
| 16 | Tied ropes | Two ropes knotted together where they cross. The first tap on either rope loosens the knot (no heart); after that each rope pulls as normal. | One extra move per tie |
| 26 | Linked ropes | Pulling a rope drags the rope tied to its tail 2 cells along its own path | Can free or block others. The first real order puzzles. |
| 36 | Hatches | A hatch in an exit lane lets only ropes of its colour through | Colour gates on exit lanes |
| 46 | Wet ropes | A counter shows N moves. If the rope is still on deck when it reaches 0, it swells: 1 heart is lost and the counter starts again. | A gentle move-based timer that never makes a level unwinnable |
| 61 | Tarps | A tarp hides the crossings under it until a rope next to it is gone | Hidden information |
| 76 | Pulleys | A rope whose exit lane meets a pulley leaves the other way: tail first, out past its bollard, so the lane behind its tail must be clear. A small arrow behind the bollard shows it. | Reverses an exit |

**Boosters** use the same three slots as Dockside, so the economy code carries over:
- **Snip:** cut and remove any one rope.
- **Peek:** highlight one rope that can be pulled safely.
- **Mend:** get a lost heart back.

The first two of each booster are free, given during the level that introduces it.

## Tie-it mini-game

After a knot level, the player ties that knot by dragging the rope's working end through it, step by step, in under a minute.

**When it appears:** on the knot-lesson screen, after a knot level is won.
- It is optional, with a clear Skip button.
- The first tie pays +30 coins and **1 booster** (the one the player has fewest of), and adds the knot to the Knot Log.
- Any learned knot can be replayed from the Knot Log.

**Controls:**
1. **The strands.** The standing part (blue) is fixed. The working end (red) sits under the player's thumb. Bends (two ropes joined) show a second rope in the second colour. The step list says which end moves next.
2. **The object.** Hitches tie round an object drawn on screen: a post, ring, rail, cleat or another line. The object is part of the knot definition. Passing behind it works like an under crossing.
3. **Dragging.** Drag the end along the path. Each step of the lesson (for example "up through the loop") is one stretch of path, ending at a glowing ring.
4. **Crossings.** Where the path meets the rope or the object, it splits into two lanes, *over* and *under*. Drag into the right lane, and the rope then draws on top of or beneath the other part.
5. **Mistakes.** In the wrong lane, the end waits at the crossing with a soft boing for another try; off the path, it simply waits for the finger to come back. Nothing has to be redone, no hearts are lost, and Kamo points at the right lane after 2 misses. A lane is picked by a clear move to one side or by tapping its OVER / UNDER chip, so a wobbling finger on a phone doesn't count as a choice. (Changed 27 Nov after phone testing: springing back to the last ring meant redoing a whole step after one slip.)
6. **Pull tight.** The last step is a drag on the standing part. A tension meter fills:
   - Released in the green zone, the knot cinches with a sparkle burst and a horn toot.
   - Released too early, it stays loose. Released too late, the rope slips. Either way, try again.

**Remote, gamepad and accessibility input:** the "tap the next ring" option replaces dragging. At each crossing the player picks *over* or *under* with up/down (or a tap). This is how Tie-it works on Android TV.

**Modes:**

| Mode | Where | Guide path shown | Reward |
|---|---|---|---|
| Guided | First time, after the knot level | Yes, plus Kamo's rhyme | +30 coins, 1 booster, knot added to the Knot Log |
| From memory | Knot Log replay | Only the rings; the full path can be switched on (free, but then no Mastered stamp) | 3 stars marks the knot "Mastered": a gold stamp and a rope-style piece |
| Daily knot | Home screen, once a day | No | Coins and a streak, which feeds the weekly league |

**Scoring (From memory and Daily):** 3 stars = no wrong lanes and tension released in the green; 2 stars = up to 2 wrong lanes; 1 star = finished.

**Try it for real.** After a guided tie, a card suggests practising with a shoelace or a charging cable and links to the knot's Knot Log page. A one-line note says the game is for learning only, not for climbing, rescue or any other safety-critical use.

**Built from the same data.** Each knot is defined once, and the knot level's board and the Tie-it steps both come from that definition, so they always match. A definition has:
- 1 or 2 **strands**: a standing part and a working end each.
- An optional **object**: a post, ring, rail, cleat or another line.
- Each strand's **path**, with an ordered list of crossings: over or under, against which strand or the object.
- The **steps**: stretches of path ending at rings, each with a one-line instruction.

## Knot curriculum

The launch game teaches 24 knots in 4 port chapters of 6, from simple stoppers to a decorative finale.
- **Knot levels:** 3, 7, 12 and 18, then every 5 levels (23, 28, … 118). Every chapter is 30 levels.
- **Hard levels:** every level divisible by 5. Knot levels never land on one.

| # | Chapter (port) | Level | Knot | Japanese name (reference only: not shown in the game) | Used aboard for |
|---|---|---|---|---|---|
| 1 | Seto Harbour | 3 | Overhand knot | 止め結び | The simplest stopper; the base of many knots |
| 2 | Seto Harbour | 7 | Figure-eight knot | 8の字結び | Stopper that keeps a line from running out of a block |
| 3 | Seto Harbour | 12 | Clove hitch | 巻き結び | Quick hitch to a post or rail (object: post) |
| 4 | Seto Harbour | 18 | Bowline | もやい結び | Fixed loop for mooring lines; doesn't slip or jam |
| 5 | Seto Harbour | 23 | Reef knot | 本結び | Tying reef points on a sail; two ends |
| 6 | Seto Harbour | 28 | Cleat hitch | クリート結び | Making a line fast to a cleat (object: cleat) |
| 7 | Lantern Bay | 33 | Sheet bend | 一重つなぎ | Joining two lines of different thickness (two strands) |
| 8 | Lantern Bay | 38 | Double sheet bend | 二重つなぎ | A more secure join for slippery line (two strands) |
| 9 | Lantern Bay | 43 | Round turn and two half hitches | ひと回し二結び | Mooring to a ring or post under load (object: ring) |
| 10 | Lantern Bay | 48 | Rolling hitch | ローリングヒッチ | Taking the strain off another line (object: line) |
| 11 | Lantern Bay | 53 | Figure-eight loop | 8の字結び（ループ） | Strong fixed loop at a line's end |
| 12 | Lantern Bay | 58 | Slipped reef knot | 引き解け本結び | A reef knot that releases with one pull |
| 13 | Kujira Point | 63 | Trucker's hitch | 南京結び | Tensioning a line to lash down cargo (object: rail) |
| 14 | Kujira Point | 68 | Halyard hitch | ハリヤードヒッチ | Attaching a halyard to a sail (object: ring) |
| 15 | Kujira Point | 73 | Constrictor knot | コンストリクターノット | A binding that grips hard (object: post) |
| 16 | Kujira Point | 78 | Alpine butterfly | バタフライノット | A loop in the middle of a line |
| 17 | Kujira Point | 83 | Timber hitch | ねじり結び | Towing or hoisting a spar (object: spar) |
| 18 | Kujira Point | 88 | Bowline on a bight | 二重もやい結び | Two fixed loops; a makeshift seat |
| 19 | Hoshi Reef | 93 | Anchor bend | いかり結び | Making a line fast to an anchor ring (object: ring) |
| 20 | Hoshi Reef | 98 | Buntline hitch | バントラインヒッチ | A hitch that won't shake loose (object: ring) |
| 21 | Hoshi Reef | 103 | Carrick bend | キャリックベンド | Joining heavy hawsers (two strands) |
| 22 | Hoshi Reef | 108 | Sheepshank | 縮め結び | Shortening a line without cutting it. The lesson says it only holds under load. |
| 23 | Hoshi Reef | 113 | Ashley stopper knot | アシュレイストッパーノット | A bulky stopper for a large hole |
| 24 | Hoshi Reef | 118 | Agemaki knot | 総角結び（あげまき） | Traditional Japanese decorative knot (kazari-musubi); the finale |

**Festival knots (after launch):** the monkey's fist, Turk's head and heaving line knot are built from many wraps. They don't fit a 9 × 11 board or a sub-minute Tie-it. They come back in seasonal festival events, with a separate "count the wraps" mode.

**Checks before release:**
- No Japanese script appears in the game (team decision, 30 Nov 2026): the names above are for reference, so no native-speaker check is needed.
- A sailing instructor checks every lesson.

**Knot Log:** one page per knot, with:
- the lesson steps and Kamo's memory trick
- its uses and both names
- the Mastered stamp and the best Tie-it time

Completing a chapter's 6 knots unlocks that port's rope style and a Kamo outfit.

## Level design

Levels are generated from a seed, proven solvable by construction, then checked and rated by a solver. This is the same pipeline as Dockside Dispatch.

**Generation (backwards from the answer).** Ropes are placed in reverse removal order, from the last rope off to the first. Each new rope (it comes off earlier than every rope already placed) must:
1. Lie **on top** at every crossing with a rope already placed.
2. Have an **exit lane** clear of every rope and bollard already placed.
3. Put its **bollard** outside the exit lanes of every rope already placed, because bollards stay on the deck.

Every level is then solvable by design. Elements for the level number (pegs, ties, hatches and so on) are added after, and the level is checked again.

**Knot levels** are shaped by hand:
1. The knot's path, from its definition, is laid on the grid.
2. It is cut into 4–8 rope segments that keep the knot's real over/under order.
3. The cuts must leave a removal order. A real knot's crossings go round in a circle (A over B, B over C, C over A), so a cut must break every such circle. The level tool runs the solver and rejects a knot board that deadlocks.
4. The generator then only adds decoy ropes around the knot.

**Solver and rating.**
- The solver confirms the level can be won. Before linked ropes, any free rope is safe, so a greedy check is enough. From linked ropes on, it searches every order.
- It counts how many ropes are free at each step: few choices means a hard level.
- A simulated casual player (random pulls among plausible ropes, as in Dockside) estimates the win rate. It must fall in the target band for that level number.

**Difficulty curve:** a sawtooth.
- Difficulty climbs across each 5 levels, spikes on the Hard level (every 5th), then drops for a breather.
- Each new element arrives on an easy level.
- Knot levels are medium difficulty: they are the reward moment, not the wall.
- The rope count grows from 3 on level 1 to about 12–14 by level 100.

**Content target:** 200 levels at launch, baked to JSON. That is 4 chapters of 30 levels for the 24 knots (levels 1–120), then 80 more levels that revisit the four ports. Past the last level, the late levels repeat, as in Dockside.

**Readability rules for the generator:**
- A crossing is at least 2 cells from any other crossing on the same rope.
- No more than 2 ropes run side by side.
- Every rope is at least 3 cells long.
- On a 5-inch phone, a cell is at least 9 mm.

## Economy and monetisation

The game earns from ads first and adds purchases at soft launch. Starting values mirror Dockside, so both games can be tuned from the same data.

**Coins in:** 20 per level won (30 on a Hard level, as in Dockside), +10 for 3 stars, +30 for a first guided tie, plus daily knot and chapter rewards.

| Spend | Coins | Or |
|---|---|---|
| Peek | 40 | Rewarded video |
| Mend | 60 | Rewarded video |
| Snip | 90 | Rewarded video |
| Second chance (+2 hearts) | 120 | Rewarded video |
| Rope style | 300–800 | Chapter reward |
| Kamo outfit | 500–1,000 | Chapter reward |

**Ads.**
- Rewarded videos are always the player's choice.
- Interstitials show only after a won level, from level 10, at most once every 2 levels and every 5 minutes.
- An interstitial never follows a knot lesson or Tie-it, so learning never ends in an ad.
- Gambling and casino categories are blocked in every network, as for Dockside.

**Purchases at launch:**
- **No ads:** US$3.99, the same as Dockside Premium. It removes interstitials; rewarded videos stay optional.
- **Starter bundle:** US$1.99 (coins, 3 of each booster, an exclusive rope style).
- **Coin packs:** 500 coins US$0.99, 3,000 coins US$4.99 (20% extra), 7,000 coins US$9.99 (40% extra); tuned from launch data.

**Captain's Pass (after soft launch, if the data supports it):** a monthly subscription with no interstitials, daily coins, and a monthly Kamo outfit and rope style. It needs a steady supply of new content (festival ports, festival knots) before it is worth offering. App Store subscriptions also need auto-renew terms and a restore button. Learning aids are never behind the pass.

Prices are placeholders, to be set from soft-launch data.

## Art direction: Sunlit Cel Harbour (direction A)

The look is summer slice-of-life anime: flat cel colours, thick ink outlines, a bright sky over a warm wooden deck. Direction A was chosen from four explored for the same moment (level 18, the bowline board). The four boards are in the version 1 PDF, pages 9–10.

**Palette:**

| Role | Colour |
|---|---|
| Ink outline | #2A2140 |
| Sky | #6EC4FF to #D6F0FF |
| Sea | #2B8FD6 |
| Deck planks | #EDBE82, with #D9A266 seams; rail #8C4B2A |
| UI panels | White, 3 px ink border, 4 px hard ink drop shadow |
| Ropes | Red #F0504A, yellow #FFC93C, cream #FFF3D6, blue #2F9BE0, green #2DB37A, indigo #4B4FC9 |
| Win / primary button | Blue #2F5BD9; red banner #F0504A |

**Ropes:**
- Each rope is drawn as an 18 px ink outline, a 12 px colour body and a twist pattern on top. These are sizes at the 1080-wide design size and scale with the cell.
- Every colour has its own twist pattern (dots, dashes, long dashes and so on), so the board works without colour vision.
- The top rope at a crossing is drawn whole, with a soft shadow on the rope beneath it.
- Tips are arrowheads. Tails sit on iron bollards.

**Anime touches:**
- Speed lines and a short impact frame on each pull.
- A sweat drop and a bounce on a mistake.
- Sparkle bursts on a cleared board.
- Chapter openings use an anime "eyecatch" title card.
- Shop signs and banners carry short Japanese text.

**Kamo the seagull deckhand:** a white seagull with an orange beak and a white sailor cap with a blue band. Cheerful, a little clumsy, and a knot nerd.
- Hosts every lesson and hint.
- Has at least 6 expressions: happy, cheering, thinking, oops, sleepy and proud.
- Kamo's outfits (raincoat, festival yukata, captain's coat) are chapter rewards.
- Before final art, Kamo is checked against well-known bird mascots so the design isn't too close to an existing one.

**Type:** M PLUS Rounded 1c (Bold and ExtraBold for the UI). It covers Latin and Japanese in one family and is under the SIL Open Font License.

**Places:** each chapter is a fictional anime port with its own skyline and time of day:
- Seto Harbour: morning.
- Lantern Bay: sunset, paper lanterns.
- Kujira Point: overcast, whale-watching boats.
- Hoshi Reef: starry night. The night-port mock-up (direction D) becomes the Hoshi Reef chapter and the festival events.

## Audio

Sound sells the pull. Every successful pull gets a rope swish whose pitch rises with each rope freed, so a clean run plays a little scale.

| Moment | Sound |
|---|---|
| Tap and pull | Rope swish rising in pitch, soft wooden creak |
| Rope leaves the deck | Light pop and sparkle |
| Blocked pull | Tight twang and a snap-back boing |
| Board cleared | Ship's horn, gulls, short jingle |
| Tie-it, right lane | Soft click; a rope rub as the end slides |
| Tie-it, pull tight | A creak building to a cinch, then a horn toot |
| Kamo | Short chirps and squawks, no spoken lines |

**Music:** light, sunny slice-of-life anime themes on acoustic guitar, ukulele and glockenspiel, with koto or shamisen accents. One theme per port, plus a calmer theme for lessons and the Knot Log. Music and sound effects have separate volume controls, and haptics can be turned off.

## Screens, onboarding and accessibility

The player is never more than 2 taps from the next level.

| Screen | What it holds |
|---|---|
| Harbour map (home) | Current port, Play button with the level number, daily knot, Knot Log, shop |
| Level | Board, level and port name, hearts, knot banner on knot levels, Snip / Peek / Mend |
| Win | Stars, coins, next level; on knot levels, the way into the lesson |
| Knot lesson | 4-step diagram, Kamo's trick, uses, Tie-it and Next level buttons |
| Tie-it | Rope, guide path, rings, tension meter, Skip |
| Knot Log | All 24 knots by port: learned, Mastered, locked |
| Shop | Boosters, coins, no ads, starter bundle, outfits, rope styles |
| Settings | Music, sound effects, vibration, Tie-it tap mode, reminders, privacy, Kamo's tips (English only; every rope colour always has its twist pattern) |

**Every screen size from the first build:**
- **Phones (smallest width under 600 dp; iPhone):** portrait only. The board fills the width, with the HUD above it and the boosters below. The layout is checked from 16:9 (iPhone SE) to 21:9 (tall Android phones) and on folded foldables.
- **Large screens (600 dp and up: tablets, iPads, Chromebooks, unfolded foldables, Google Play Games on PC):** either way round.
  - In portrait, the phone layout with a bigger board.
  - In landscape, the board is centred and fills the height. The HUD goes in a column on the left and the boosters in a column on the right, as in Dockside's landscape layout.
- **iPad windows** can be resized (Split View, Stage Manager). The layout updates live.
- **Android TV:** landscape with overscan margins.
  - The remote's arrows move a highlight between ropes (to the nearest rope in that direction), and OK pulls.
  - Tie-it uses the "tap the next ring" input.
  - No ads; Premium unlocks the game after the first chapter, as in Dockside.
- **Safe areas:** notches, the Dynamic Island, rounded corners and the home indicator are kept clear on every device.
- **Touch targets:** at least 48 dp. A tap is matched to the nearest rope within half a cell, so thin ropes are easy to hit.

**Onboarding:**
1. Level 1: 3 ropes, no crossings. Kamo points at the right rope.
2. Level 2: the first crossing. Kamo explains "top rope first".
3. Level 3: the first knot level (overhand knot) and the first guided Tie-it, kept very short.
4. From level 4, boosters are introduced one at a time, each with 2 free uses.

**Accessibility:**
- A twist pattern for every rope colour.
- Crossings are shown by shape (the rope on top is drawn whole), not by colour.
- Text at least 14 pt at the design size.
- Reduced motion (the system setting) turns off speed lines and screen shake.
- In Tie-it, the "tap the next ring" option replaces dragging.
- Every button can be reached with a remote, gamepad or keyboard.

## Tech

Knot Loose reuses most of the Dockside Dispatch codebase. Only the rope model, rope rendering, the pull animation and Tie-it are new.

| Area | Reused from Dockside | New for Knot Loose |
|---|---|---|
| Engine and project | Unity 6000.3, URP, Input System, IL2CPP / ARM64 | 2D orthographic board camera |
| Game rules | Pure C# `Core` assembly with no UnityEngine; events played back as animations | Rope, crossing and knot models; pull and block rules |
| Levels | Seeded generator, solver, casual-player difficulty rating, baked JSON, `LevelRepository` | Backwards rope generator; knot definitions (strands, object, crossings, steps) |
| Screens | `ScreenInfo` (phone / large screen / TV, safe area, overscan), `OrientationScaler`, `NavInput` (remote and keyboard), `MotionPrefs` | Board fitting for every aspect ratio; rope selection with the remote |
| UI | Runtime-built uGUI kit (`UiFactory`), focus ring | Direction A panel style (ink border, hard shadow); M PLUS Rounded 1c |
| Rendering | — | Rope renderer: a smoothed path turned into an outlined mesh strip with a scrolling twist pattern; depth order at crossings |
| Animation | `Tween` | The rope snakes out along its own path; snap-back spring |
| Tie-it | — | Drag along a path with lane choice at crossings; tension meter; "tap the next ring" input |
| Services | LevelPlay ads (`AdManager`, privacy consent, the iOS tracking prompt), GameAnalytics, Play Games achievements and Game Center, local reminders, Unity IAP (`Premium`), in-app review prompt, `SaveData`, `Sfx` | Knot Log data |
| Build | `BuildTools` (APK, signed AAB, iOS Xcode project and Simulator), `ProjectSetup`, `IosPostProcess` (orientations per device, tracking text) | — |

**Sharing code with Dockside.** For now the shared parts are copied into the Knot Loose project under the `KnotLoose` namespace, so Dockside's release builds can't be affected. Once Dockside's iOS version is live, the shared parts move into one internal Unity package used by both games, so fixes land in both.

## Prototype tests and KPIs

**Prototype A: the puzzle (2 weeks).**
- **Scope:** 40 generated levels, hearts, the 3 boosters, onboarding, analytics, and every screen size. No Tie-it, shop or meta game yet.
- **Ad creatives:** at least 10, captured from the build. The over/under weave must show in the first 3 seconds.
- **Two tests:**
  - A small **US campaign** (about US$500) measures cost per install and click-through rate.
  - A **low-cost market** campaign (US$500–1,500) measures retention and playtime.
- **Pass bar:**

| Measure | Target | Where measured | Why it matters |
|---|---|---|---|
| CPI | ≤ US$0.70 | US campaign | The ad creatives work |
| Playable-ad click-through rate | Top quartile | US campaign | The pull moment sells |
| Day-1 retention | ≥ 40% | Low-cost market | The core puzzle holds |
| Day-0 playtime | ≥ 15 min | Low-cost market | Sessions are long enough for ads to pay |

**Prototype B: the teaching hook (+2 weeks).**
- **Scope:** Tie-it, chapter 1's 6 knots with lessons, Kamo with 3 expressions.
- **Pass bar:**

| Measure | Target | Why it matters |
|---|---|---|
| First guided Tie-it finished | ≥ 60% of players who reach it | The teaching hook lands |
| Tie-it skip rate | ≤ 40% | Lessons aren't felt as a chore |
| Level-3 to level-4 drop-off | ≤ 10% | The first knot doesn't scare players off |
| Day-1 retention | Not lower than Prototype A | Tie-it adds, not subtracts |

**Analytics events** (GameAnalytics, same naming as Dockside):
- level start, complete and fail, with hearts and boosters used
- `knot_lesson_open`
- `tieit_start`, `tieit_complete` and `tieit_skip`, with mode, wrong lanes and time
- `knot_mastered`
- booster and coin flows
- ad events with ad revenue

## Risks

| Risk | Mitigation |
|---|---|
| Escape puzzles are crowded | The over/under weave and the knot lessons must show in the first 3 seconds of every ad; make 10+ creatives before more content |
| Tie-it feels like homework and hurts retention | Optional, under 45 seconds, rewarded, never followed by an ad. Watch the skip rate. Prototype B tests it separately. |
| A knot is taught wrong | Every lesson is checked by a sailing instructor; a safety note says it is not for safety-critical use |
| The Japanese theme reads as shallow or wrong | Japan is in the look only (ports, boats, the hanko stamp); no Japanese text in the game |
| Crossings are hard to read on small phones | Readability rules in the generator; test on a 5-inch phone and on a 21:9 phone |
| Kamo is too close to an existing mascot | Design review against well-known bird mascots before final art |
| The game is reviewed as appealing to children | Adult-facing store copy, adult target age group, no Families programme, gambling ads blocked |

## Open questions

- Who reviews the knots: a contracted sailing instructor or a sailing-club partnership?
- Cross-promotion with Dockside, with Kamo appearing at the Dockside harbour: after Knot Loose's soft launch.
- Kamo's final art: drawn in-house or commissioned?
