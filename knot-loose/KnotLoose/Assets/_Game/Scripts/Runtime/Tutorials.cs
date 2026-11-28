using System;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>One thing Kamo explains: his words, pose and sticker, and what he spotlights.</summary>
    public class Tip
    {
        public enum Done { Pull, Untie, Booster }

        public string Id, Title, Body, Pose = "kamo_point", Sticker;
        /// <summary>A point on the board to spotlight (board units), asked for every frame; null = nothing to point at.</summary>
        public Func<Vector2?> At;
        /// <summary>The spotlight's radius, in board units.</summary>
        public float Radius = 0.85f;
        /// <summary>Or a booster button to spotlight.</summary>
        public BoosterType? Booster;
        public bool Pointer = true, Dim = true;
        /// <summary>What ends the spotlight (the words stay for the level).</summary>
        public Done Until = Done.Pull;
    }

    /// <summary>
    /// Kamo's tutorials (GDD: "Onboarding"): what he says on each level that brings something new, and the one-time
    /// reactions to what the player does (a wrong pull, the last heart, a wet rope swelling). Each element he introduces
    /// is spotlit on the board itself; one idea per bubble, in a sentence or two.
    /// The one-time tips are remembered in PlayerPrefs ("kl.tip.&lt;id&gt;").
    /// </summary>
    public static class Tutorials
    {
        public static bool Seen(string id) => PlayerPrefs.GetInt("kl.tip." + id, 0) == 1;

        public static void MarkSeen(string id)
        {
            PlayerPrefs.SetInt("kl.tip." + id, 1);
            PlayerPrefs.Save();
        }

        // =====================================================================
        // Kamo's tips, as the "Kamo's tips" page lists them (Settings), and their words on the levels
        // =====================================================================

        /// <summary>One of Kamo's tips: its words, sticker and pose, a short label for the list, and the level it comes on.</summary>
        public readonly struct Entry
        {
            public readonly string Id, Label, Title, Body, Sticker, Pose;
            public readonly int Level;

            public Entry(string id, int level, string label, string title, string body, string sticker, string pose = "kamo_point")
            {
                Id = id; Level = level; Label = label; Title = title; Body = body; Sticker = sticker; Pose = pose;
            }
        }

        public static readonly Entry[] Catalog =
        {
            new Entry("first", 1, "Pulling ropes", "Pull the ropes free!", "Tap a rope with nothing lying on top. It slides out along its arrow.", "stk_sparkle"),
            new Entry("remote", 1, "The remote", "On the remote", "Pick a rope with the arrows, then press OK to pull it.", "stk_dpad"),
            new Entry("hearts", 1, "Hearts & stars", "Hearts and stars", "Each wrong pull costs a heart: lose all three and you try again. Clear a level without losing one for 3 stars.", "stk_heartbreak", "kamo_happy"),
            new Entry("top", 2, "Top rope first", "Top rope first!", "Where two ropes cross, only the one on top can move.", "stk_star"),
            new Entry("lane", 2, "Clear the way", "Clear the way!", "A rope also needs a clear path: nothing may lie across its arrow's way.", "stk_path", "kamo_thinking"),
            new Entry("knot", 3, "Real knots", "Real knots", "Some levels are a real knot cut into pieces. Untie it, then learn to tie it yourself.", "stk_knot", "kamo_happy"),
            new Entry("peek", Monetization.IntroLevel(BoosterType.Peek), "Peek", "Peek", "Stuck? Peek shows a rope that's safe to pull.", "icon_peek", "kamo_cheer"),
            new Entry("hard", 5, "Hard levels", "Hard levels", $"Every 5th level fights back: no timer, only hearts. Clear one for {Monetization.HardWinCoins} coins!", "stk_flame", "kamo_cheer"),
            new Entry("snip", Monetization.IntroLevel(BoosterType.Snip), "Snip", "Snip", "Snip cuts any one rope off the deck.", "icon_snip", "kamo_cheer"),
            new Entry("pegs", Curriculum.PegsFrom, "Pegs", "Pegs!", "Pegs stay put. A rope can't slide out past one.", "stk_peg"),
            new Entry("mend", Monetization.IntroLevel(BoosterType.Mend), "Mend", "Mend", "Lost a heart? Mend gives one back.", "icon_mend", "kamo_cheer"),
            new Entry("ties", Curriculum.TiesFrom, "Tied ropes", "Tied ropes!", "Tap a gold knot to loosen it first. That's free: no heart lost.", "stk_knot"),
            new Entry("links", Curriculum.LinksFrom, "Linked ropes", "Linked ropes!", "A cord joins two ropes: pull one and it drags the other. Mind the order!", "stk_link", "kamo_thinking"),
            new Entry("jammed", Curriculum.LinksFrom, "Jammed decks", "Jammed!", "If no rope can move, the deck is jammed: Snip a rope or try the level again.", "stk_snap", "kamo_oops"),
            new Entry("hatches", Curriculum.HatchesFrom, "Hatches", "Hatches!", "A hatch only lets a rope of its own colour slide through.", "stk_lock"),
            new Entry("wet", Curriculum.WetFrom, "Wet ropes", "Wet ropes!", "The number counts your moves. Free it before 0, or it swells and costs a heart.", "stk_drop"),
            new Entry("tarps", Curriculum.TarpsFrom, "Tarps", "Tarps!", "A tarp hides the crossings under it. It lifts once a rope under it is gone.", "stk_tarp", "kamo_thinking"),
            new Entry("pulleys", Curriculum.PulleysFrom, "Pulleys", "Pulleys!", "A pulley in its way turns a rope round: it backs out, tail first.", "stk_pulley", "kamo_thinking"),
        };

        public static Entry Get(string id) => Array.Find(Catalog, e => e.Id == id);

        // ---- The remote (TV, gamepad, keyboard) ----

        /// <summary>Which way the boosters lie from the board: right of it in landscape (TV), under it in portrait.</summary>
        public static string HelperWay => ScreenInfo.Landscape ? "right" : "down";

        /// <summary>Kamo's line about the remote on a level (with the boosters once the player has any).</summary>
        public static string RemoteLine(bool boosters) => boosters
            ? $"Arrows pick a rope, OK pulls it. Go {HelperWay} past the last rope for Snip, Peek and Mend. Back pauses."
            : "Pick a rope with the arrows, then press OK to pull it. Back pauses the game.";

        /// <summary>The whole remote guide (Kamo's tips page).</summary>
        public static string RemoteGuide =>
            $"Arrows pick a rope and OK pulls it. Go {HelperWay} past the last rope to reach Snip, Peek and Mend, and OK uses one. " +
            "In menus, the arrows move between buttons and OK chooses. Back pauses a level, closes a card, and opens Settings at the harbour.";

        /// <summary>The tips a player has reached, in the order they come (the remote's only with a remote).</summary>
        public static List<Entry> Unlocked(int level, bool remote)
        {
            var list = new List<Entry>();
            foreach (var e in Catalog)
                if (e.Level <= level && (e.Id != "remote" || remote)) list.Add(e);
            return list;
        }

        // =====================================================================
        // Kamo's chatter: his cheers during play (streaks, the last rope). Settings can switch them off; they come at
        // most once a level, and from level 10 once every 3 levels, so he never nags. Tips and hints always show.
        // =====================================================================

        public static bool Chatter
        {
            get => PlayerPrefs.GetInt("kl.kamo.chatter", 1) == 1;
            set { PlayerPrefs.SetInt("kl.kamo.chatter", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool MayReact(int level)
        {
            if (!Chatter) return false;
            if (level < 10) return true;
            int last = PlayerPrefs.GetInt("kl.kamo.react", 0);
            return level < last || level - last >= 3;
        }

        public static void MarkReacted(int level)
        {
            PlayerPrefs.SetInt("kl.kamo.react", level);
            PlayerPrefs.Save();
        }

        private static readonly (string title, string body)[] Cheers =
        {
            ("Nice pulling!", "Four ropes in a row, not one slip."),
            ("On a roll!", "Smooth work. The deck's clearing nicely."),
            ("Shipshape!", "Clean pulls, every one. Keep it up!"),
        };

        public static (string title, string body) Cheer(int level) => Cheers[Mathf.Abs(level) % Cheers.Length];

        /// <summary>
        /// A hint when the player keeps getting the same thing wrong (the second wrong pull of a kind on a level): the
        /// rule again, in other words.
        /// </summary>
        public static (string title, string body, string sticker) Hint(BlockKind kind, bool peg)
        {
            switch (kind)
            {
                case BlockKind.Under: return ("Top rope first!", "That one's pinned. Look for a rope with nothing lying on it.", "stk_star");
                case BlockKind.LaneRope: return ("Clear the way!", "Something lies across its path. Free that rope first.", "stk_path");
                case BlockKind.LaneHatch: return ("Hatches!", "A hatch only lets a rope of its own colour through.", "stk_lock");
                default: return (peg ? "Pegs!" : "Blocked!", peg ? "A peg stands in its path. Try a rope going another way." : "Something fixed stands in its path. Try another rope.", peg ? "stk_peg" : "stk_snap");
            }
        }

        private static Vector2 Centre(Pt p) => RopePath.Centre(p);

        private static Vector2 Middle(Board b, int r) => Centre(b.Paths[r][b.Paths[r].Length / 2]);

        /// <summary>
        /// The level's own tip, or null. Level 1 and 2 teach the two core rules; a knot level names its knot; the first
        /// level with each element spotlights one; a booster's first level introduces it; the "clear the way" rule comes
        /// on the first early level that shows it; Hard levels say what they are.
        /// </summary>
        public static Tip ForLevel(int n, LevelData level, GameSession s, BoosterType? newBooster, bool remote)
        {
            var b = s.Board;
            if (n == 1)
                return new Tip
                {
                    Id = "first", Title = Get("first").Title, Sticker = remote ? "stk_dpad" : "stk_sparkle",
                    Body = remote ? "Pick a rope with the arrows, then press OK. Choose one with nothing lying on top." : Get("first").Body,
                    At = () => { int r = s.Peek(); return r >= 0 ? Middle(b, r) : (Vector2?)null; },
                    Pointer = !remote, Radius = 1.1f,
                };
            if (n == 2)
                return new Tip
                {
                    Id = "top", Title = Get("top").Title, Sticker = Get("top").Sticker, Body = Get("top").Body,
                    At = Fixed(TopCrossing(s)), Pointer = false,
                };
            if (level.knot >= 0)
            {
                var knot = KnotCatalog.Get(level.knot);
                return new Tip
                {
                    Id = "knot", Title = $"Untie the {knot.Name}", Pose = "kamo_happy", Sticker = "stk_knot",
                    Body = $"{knot.Japanese} · A real knot cut into pieces. Free the top rope first.", At = null,
                };
            }
            if (n == Curriculum.PegsFrom)
                return Element("pegs", PegInALane(level, b));
            if (n == Curriculum.TiesFrom)
            {
                var t = Element("ties", TieKnot(level, b));
                t.Until = Tip.Done.Untie;
                return t;
            }
            if (n == Curriculum.LinksFrom)
                return Element("links", Link(b));
            if (n == Curriculum.HatchesFrom)
                return Element("hatches", level.HatchCount > 0 ? Centre(level.Hatch(0)) : (Vector2?)null);
            if (n == Curriculum.WetFrom)
                return Element("wet", WetRope(level, b));
            if (n == Curriculum.TarpsFrom && level.TarpCount > 0)
            {
                var r = level.Tarp(0);
                var t = Element("tarps", new Vector2(r.x + r.w * 0.5f, r.y + r.h * 0.5f));
                t.Radius = Mathf.Max(r.w, r.h) * 0.62f;
                return t;
            }
            if (n == Curriculum.PulleysFrom)
                return Element("pulleys", level.PulleyCount > 0 ? Centre(level.Pulley(0)) : (Vector2?)null);
            // A booster's first level (4, 6 and 9 in play: nothing else is new there).
            if (newBooster.HasValue) return BoosterTip(newBooster.Value, remote);
            if (n <= 30 && !Seen("lane") && LaneBlock(s) is Vector2 lane) return ClearTheWay(lane);
            if (level.hard)
                return new Tip
                {
                    Id = "hard", Title = "Hard level!", Pose = "kamo_cheer", Sticker = "stk_flame",
                    Body = $"No timer, only hearts. Clear it for {Monetization.HardWinCoins} coins!", At = null,
                };
            return null;
        }

        /// <summary>"Clear the way!": a rope with nothing on top that still can't move, because something lies across its path.</summary>
        public static Tip ClearTheWay(Vector2 at)
        {
            var e = Get("lane");
            return new Tip { Id = "lane", Title = e.Title, Pose = e.Pose, Sticker = e.Sticker, Body = e.Body, At = Fixed(at), Pointer = false };
        }

        public static Tip BoosterTip(BoosterType t, bool remote = false)
        {
            var tip = new Tip { Id = "booster_" + t, Booster = t, Until = Tip.Done.Booster, Pose = "kamo_cheer", Dim = false };
            switch (t)
            {
                case BoosterType.Peek: tip.Title = "A free Peek!"; break;
                case BoosterType.Snip: tip.Title = "A free Snip!"; break;
                default: tip.Title = "A free Mend!"; break;
            }
            var e = Get(t.ToString().ToLowerInvariant());
            tip.Sticker = e.Sticker;
            tip.Body = remote ? $"{e.Body} First {Monetization.FreeOnIntro} free. Go {HelperWay} past the last rope, then OK."
                              : $"{e.Body} Your first {Monetization.FreeOnIntro} are free.";
            return tip;
        }

        private static Tip Element(string id, Vector2? at)
        {
            var e = Get(id);
            return new Tip { Id = id, Title = e.Title, Body = e.Body, Sticker = e.Sticker, Pose = e.Pose, At = Fixed(at), Pointer = at.HasValue };
        }

        private static Func<Vector2?> Fixed(Vector2? at) => at.HasValue ? () => at : (Func<Vector2?>)null;

        /// <summary>A crossing whose top rope can be pulled now (the "top rope first" example).</summary>
        private static Vector2? TopCrossing(GameSession s)
        {
            var b = s.Board;
            for (int r = 0; r < b.RopeCount; r++)
            {
                if (!s.CanPull(r)) continue;
                foreach (var (cell, other, onTop) in b.Crossings[r])
                    if (onTop && s.OnDeck[other]) return Centre(cell);
            }
            return null;
        }

        /// <summary>Where a rope with nothing on top is stopped by something across its path, or null.</summary>
        public static Vector2? LaneBlock(GameSession s)
        {
            var b = s.Board;
            var blocks = new List<Block>();
            for (int r = 0; r < b.RopeCount; r++)
            {
                if (!s.OnDeck[r] || b.CanPull(r, s.OnDeck, blocks, s.Shift)) continue;
                if (blocks.Count == 1 && blocks[0].Kind == BlockKind.LaneRope) return Centre(blocks[0].Cell);
            }
            return null;
        }

        private static Vector2? PegInALane(LevelData level, Board b)
        {
            if (level.PegCount == 0) return null;
            for (int i = 0; i < level.PegCount; i++)
            {
                var peg = level.Peg(i);
                for (int r = 0; r < b.RopeCount; r++)
                    foreach (var c in b.Lanes[r])
                        if (c.X == peg.X && c.Y == peg.Y) return Centre(peg);
            }
            return Centre(level.Peg(0));
        }

        private static Vector2? TieKnot(LevelData level, Board b)
        {
            for (int r = 0; r < b.RopeCount; r++)
                if (b.TieOf[r] >= 0) return Centre(level.crossings[b.TieOf[r]].Cell);
            return null;
        }

        private static Vector2? Link(Board b)
        {
            for (int l = 0; l < b.RopeCount; l++)
            {
                int f = b.FollowerOf[l];
                if (f >= 0) return (Centre(b.Paths[l][0]) + Centre(b.Paths[f][0])) * 0.5f;
            }
            return null;
        }

        private static Vector2? WetRope(LevelData level, Board b)
        {
            for (int r = 0; r < b.RopeCount; r++)
                if (level.ropes[r].wet > 0) return Middle(b, r);
            return null;
        }

        /// <summary>
        /// Kamo's reaction to the first wrong pull of each kind: what stopped it, with the thing spotlit. Null once that
        /// kind has been explained. The first one also says what a heart is for.
        /// </summary>
        public static Tip Blocked(IReadOnlyList<Block> blocks, Board b)
        {
            if (blocks.Count == 0) return null;
            var block = blocks[0];
            string id, title, body, sticker = "stk_snap";
            switch (block.Kind)
            {
                case BlockKind.Under:
                    id = "oops_under"; title = "Oops, pinned!"; body = "The flashing rope lies on top of it. Free that one first.";
                    break;
                case BlockKind.LaneRope:
                    id = "oops_lane"; title = "In the way!"; body = "The flashing rope lies across its path. Move that one first.";
                    sticker = "stk_path";
                    break;
                case BlockKind.LaneHatch:
                    id = "oops_hatch"; title = "Wrong colour!"; body = "This hatch only lets a rope of its own colour through.";
                    sticker = "stk_lock";
                    break;
                default:
                    bool peg = b.IsPeg(block.Cell);
                    id = peg ? "oops_peg" : "oops_post"; title = "Blocked!";
                    body = peg ? "A peg stands in its path, and pegs never move." : "Something fixed stands in its path. Try another rope.";
                    sticker = peg ? "stk_peg" : "stk_snap";
                    break;
            }
            if (Seen(id)) return null;
            if (!Seen("hearts")) body = body.TrimEnd('.') + ". Each wrong pull costs a heart.";
            var at = Centre(block.Cell);
            return new Tip { Id = id, Title = title, Body = body, Pose = "kamo_oops", Sticker = sticker, At = () => at, Pointer = false, Dim = false };
        }
    }
}
