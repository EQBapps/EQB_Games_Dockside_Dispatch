using System;
using System.Collections.Generic;

namespace KnotLoose.Core
{
    public enum PullResult
    {
        /// <summary>The rope slid off the deck.</summary>
        Pulled,
        /// <summary>Something is in the way: the rope snaps back and a heart is lost.</summary>
        Blocked,
        /// <summary>No such rope on the deck, or the level is already over: nothing happens.</summary>
        Ignored,
        /// <summary>The rope was tied to another: this tap loosened the knot (no heart lost). It can be pulled next.</summary>
        Untied,
    }

    /// <summary>The three boosters, in the same slots as Dockside's (so the economy code carries over).</summary>
    public enum BoosterType { Snip = 0, Peek = 1, Mend = 2 }

    /// <summary>
    /// One play of a level: which ropes are still on the deck, hearts, moves. Pure rules with no Unity code, so it can
    /// be tested and used by the solver; the views play its results back as animations.
    /// </summary>
    public class GameSession
    {
        public const int MaxHearts = 3;
        /// <summary>Hearts given back by a second chance.</summary>
        public const int SecondChanceHearts = 2;

        public readonly Board Board;
        public readonly bool[] OnDeck;
        public int Hearts { get; private set; } = MaxHearts;
        /// <summary>Hearts lost in this play (a Mend doesn't take one back off this count: stars are for clean play).</summary>
        public int HeartsLost { get; private set; }
        public int Moves { get; private set; }
        public int Remaining { get; private set; }
        public bool SecondChanceUsed { get; private set; }

        public bool Won => Remaining == 0;
        public bool Lost => Hearts <= 0 && !Won;
        public bool Over => Won || Lost;
        public int Freed => Board.RopeCount - Remaining;

        /// <summary>3 stars for no hearts lost, 2 for one, 1 for any win.</summary>
        public int Stars => !Won ? 0 : HeartsLost == 0 ? 3 : HeartsLost == 1 ? 2 : 1;

        /// <summary>Why the last blocked pull failed, nearest the tip first.</summary>
        public readonly List<Block> LastBlocks = new List<Block>();

        public event Action<int> RopeRemoved;

        /// <summary>Tied crossings still knotted (index into the level's crossings).</summary>
        public readonly bool[] Knotted;
        /// <summary>Moves left on each wet rope before it swells (0 for a dry rope).</summary>
        public readonly int[] WetLeft;
        /// <summary>Wet ropes that swelled on the last move (each cost a heart).</summary>
        public readonly List<int> LastSwelled = new List<int>();
        /// <summary>How far each rope has been dragged by its leader, in cells (linked ropes).</summary>
        public readonly int[] Shift;
        /// <summary>The rope dragged on the last move (-1: none).</summary>
        public int LastDragged { get; private set; } = -1;
        /// <summary>Tarps still covering their crossings.</summary>
        public readonly bool[] TarpClosed;
        /// <summary>Tarps lifted on the last move.</summary>
        public readonly List<int> LastLifted = new List<int>();

        public GameSession(LevelData level) : this(new Board(level)) { }

        public GameSession(Board board)
        {
            Board = board;
            OnDeck = new bool[board.RopeCount];
            for (int i = 0; i < OnDeck.Length; i++) OnDeck[i] = true;
            Remaining = board.RopeCount;
            Knotted = new bool[board.Level.crossings.Count];
            for (int i = 0; i < Knotted.Length; i++) Knotted[i] = board.Level.crossings[i].tied;
            WetLeft = new int[board.RopeCount];
            for (int r = 0; r < WetLeft.Length; r++) WetLeft[r] = board.Level.ropes[r].wet;
            Shift = new int[board.RopeCount];
            TarpClosed = new bool[board.Level.TarpCount];
            for (int i = 0; i < TarpClosed.Length; i++) TarpClosed[i] = true;
        }

        public bool CanPull(int rope) => rope >= 0 && rope < OnDeck.Length && OnDeck[rope] && Board.CanPull(rope, OnDeck, null, Shift);

        /// <summary>A crossing hidden under a tarp that is still closed.</summary>
        public bool Hidden(Pt cell)
        {
            for (int i = 0; i < TarpClosed.Length; i++)
                if (TarpClosed[i] && Board.Level.Tarp(i).Contains(cell)) return true;
            return false;
        }

        /// <summary>What a player can see: nothing visible lies on top of the rope.</summary>
        public bool LooksFree(int rope) => Board.LooksFree(rope, OnDeck, Shift, Hidden);

        /// <summary>The knot (tied crossing) still holding this rope, or -1.</summary>
        public int KnotOn(int rope)
        {
            int t = Board.TieOf[rope];
            if (t < 0 || !Knotted[t]) return -1;
            var x = Board.Level.crossings[t];
            int other = x.top == rope ? x.under : x.top;
            return OnDeck[other] ? t : -1;
        }

        /// <summary>
        /// Tap on a rope: a rope still tied to another loosens its knot (no heart); otherwise it slides off if nothing
        /// is in the way, or snaps back and costs a heart. Every tap counts down the wet ropes.
        /// </summary>
        public PullResult Pull(int rope)
        {
            LastBlocks.Clear();
            LastSwelled.Clear();
            LastLifted.Clear();
            LastDragged = -1;
            if (Over || rope < 0 || rope >= OnDeck.Length || !OnDeck[rope]) return PullResult.Ignored;
            Moves++;
            PullResult result;
            int knot = KnotOn(rope);
            if (knot >= 0)
            {
                Knotted[knot] = false;
                result = PullResult.Untied;
            }
            else if (!Board.CanPull(rope, OnDeck, LastBlocks, Shift))
            {
                Hearts--;
                HeartsLost++;
                result = PullResult.Blocked;
            }
            else
            {
                Remove(rope);
                result = PullResult.Pulled;
            }
            if (!Won) CountDownWet();
            return result;
        }

        /// <summary>Each move, every wet rope still on the deck gets closer to swelling; at 0 it costs a heart and starts again.</summary>
        private void CountDownWet()
        {
            for (int r = 0; r < WetLeft.Length; r++)
            {
                if (!OnDeck[r] || Board.Level.ropes[r].wet <= 0) continue;
                if (--WetLeft[r] > 0) continue;
                WetLeft[r] = Board.Level.ropes[r].wet;
                if (Hearts <= 0) continue;
                Hearts--;
                HeartsLost++;
                LastSwelled.Add(r);
            }
        }

        /// <summary>Snip booster: cut any rope off the deck, blocked or not. Its bollard stays.</summary>
        public bool Snip(int rope)
        {
            if (Over || rope < 0 || rope >= OnDeck.Length || !OnDeck[rope]) return false;
            LastLifted.Clear();
            LastDragged = -1;
            Remove(rope);
            return true;
        }

        /// <summary>Peek booster: a rope that can be pulled safely right now (-1 if none, which a valid level never has).</summary>
        public int Peek()
        {
            var free = FreeRopes();
            return free.Count > 0 ? free[0] : -1;
        }

        /// <summary>Mend booster: one heart back (not above the maximum).</summary>
        public bool Mend()
        {
            if (Over || Hearts >= MaxHearts) return false;
            Hearts++;
            return true;
        }

        /// <summary>After a loss, once per level: hearts back so play can go on.</summary>
        public bool SecondChance()
        {
            if (!Lost || SecondChanceUsed) return false;
            SecondChanceUsed = true;
            Hearts = SecondChanceHearts;
            return true;
        }

        /// <summary>
        /// No rope can be pulled and the level isn't won: the board is jammed for good (only a linked rope dragged into
        /// the way can do this; knots, wet ropes and tarps never stop a rope that is otherwise free). A Snip still helps.
        /// </summary>
        public bool Jammed => !Won && FreeRopes().Count == 0;

        /// <summary>Every rope that can be pulled now, in rope order.</summary>
        public List<int> FreeRopes()
        {
            var list = new List<int>();
            for (int r = 0; r < OnDeck.Length; r++)
                if (OnDeck[r] && Board.CanPull(r, OnDeck, null, Shift)) list.Add(r);
            return list;
        }

        private void Remove(int rope)
        {
            OnDeck[rope] = false;
            Remaining--;
            // A linked rope is dragged along its own path (into its lane) by the rope leaving.
            int f = Board.FollowerOf[rope];
            if (f >= 0 && OnDeck[f])
            {
                int to = Board.Dragged(f, OnDeck, Shift);
                if (to != Shift[f]) LastDragged = f;
                Shift[f] = to;
            }
            // A tarp lifts once a rope that ran under it has gone.
            for (int i = 0; i < TarpClosed.Length; i++)
            {
                if (!TarpClosed[i]) continue;
                var t = Board.Level.Tarp(i);
                foreach (var c in Board.Paths[rope])
                    if (t.Contains(c)) { TarpClosed[i] = false; LastLifted.Add(i); break; }
            }
            RopeRemoved?.Invoke(rope);
        }
    }
}
