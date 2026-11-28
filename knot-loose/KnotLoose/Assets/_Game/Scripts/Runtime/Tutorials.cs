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
                    Id = "first", Title = "Pull the ropes free!", Sticker = remote ? "stk_dpad" : "stk_sparkle",
                    Body = remote ? "Pick a rope with the arrows, then press OK. Choose one with nothing lying on top."
                                  : "Tap a rope with nothing lying on top. It slides out along its arrow.",
                    At = () => { int r = s.Peek(); return r >= 0 ? Middle(b, r) : (Vector2?)null; },
                    Pointer = !remote, Radius = 1.1f,
                };
            if (n == 2)
                return new Tip
                {
                    Id = "top", Title = "Top rope first!", Sticker = "stk_star",
                    Body = "Where two ropes cross, only the one on top can move.",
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
                return Element("pegs", "Pegs!", "Pegs stay put. A rope can't slide out past one.", "stk_peg", PegInALane(level, b));
            if (n == Curriculum.TiesFrom)
            {
                var t = Element("ties", "Tied ropes!", "Tap a gold knot to loosen it first. That's free: no heart lost.", "stk_knot", TieKnot(level, b));
                t.Until = Tip.Done.Untie;
                return t;
            }
            if (n == Curriculum.LinksFrom)
                return Element("links", "Linked ropes!", "A cord joins two ropes: pull one and it drags the other. Mind the order!", "stk_link", Link(b), "kamo_thinking");
            if (n == Curriculum.HatchesFrom)
                return Element("hatches", "Hatches!", "A hatch only lets a rope of its own colour slide through.", "stk_lock",
                               level.HatchCount > 0 ? Centre(level.Hatch(0)) : (Vector2?)null);
            if (n == Curriculum.WetFrom)
                return Element("wet", "Wet ropes!", "The number counts your moves. Free it before 0, or it swells and costs a heart.", "stk_drop", WetRope(level, b));
            if (n == Curriculum.TarpsFrom && level.TarpCount > 0)
            {
                var r = level.Tarp(0);
                var t = Element("tarps", "Tarps!", "A tarp hides the crossings under it. It lifts once a rope under it is gone.", "stk_tarp",
                                new Vector2(r.x + r.w * 0.5f, r.y + r.h * 0.5f), "kamo_thinking");
                t.Radius = Mathf.Max(r.w, r.h) * 0.62f;
                return t;
            }
            if (n == Curriculum.PulleysFrom)
                return Element("pulleys", "Pulleys!", "A pulley in its way turns a rope round: it backs out, tail first.", "stk_pulley",
                               level.PulleyCount > 0 ? Centre(level.Pulley(0)) : (Vector2?)null, "kamo_thinking");
            // A booster's first level (4, 6 and 9 in play: nothing else is new there).
            if (newBooster.HasValue) return BoosterTip(newBooster.Value);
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
        public static Tip ClearTheWay(Vector2 at) => new Tip
        {
            Id = "lane", Title = "Clear the way!", Pose = "kamo_thinking", Sticker = "stk_path",
            Body = "A rope also needs a clear path: nothing may lie across its arrow's way.",
            At = Fixed(at), Pointer = false,
        };

        public static Tip BoosterTip(BoosterType t)
        {
            var tip = new Tip { Id = "booster_" + t, Booster = t, Until = Tip.Done.Booster, Pose = "kamo_cheer", Dim = false };
            switch (t)
            {
                case BoosterType.Peek:
                    tip.Title = "A free Peek!"; tip.Sticker = "icon_peek";
                    tip.Body = $"Stuck? Peek shows a rope that's safe to pull. Your first {Monetization.FreeOnIntro} are free.";
                    break;
                case BoosterType.Snip:
                    tip.Title = "A free Snip!"; tip.Sticker = "icon_snip";
                    tip.Body = $"Snip cuts any one rope off the deck. Your first {Monetization.FreeOnIntro} are free.";
                    break;
                default:
                    tip.Title = "A free Mend!"; tip.Sticker = "icon_mend";
                    tip.Body = $"Lost a heart? Mend gives one back. Your first {Monetization.FreeOnIntro} are free.";
                    break;
            }
            return tip;
        }

        private static Tip Element(string id, string title, string body, string sticker, Vector2? at, string pose = "kamo_point") => new Tip
        {
            Id = id, Title = title, Body = body, Sticker = sticker, Pose = pose, At = Fixed(at), Pointer = at.HasValue,
        };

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
