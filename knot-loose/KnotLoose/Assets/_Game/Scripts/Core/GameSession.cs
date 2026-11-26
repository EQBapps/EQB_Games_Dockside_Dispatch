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

        public GameSession(LevelData level) : this(new Board(level)) { }

        public GameSession(Board board)
        {
            Board = board;
            OnDeck = new bool[board.RopeCount];
            for (int i = 0; i < OnDeck.Length; i++) OnDeck[i] = true;
            Remaining = board.RopeCount;
        }

        public bool CanPull(int rope) => rope >= 0 && rope < OnDeck.Length && OnDeck[rope] && Board.CanPull(rope, OnDeck);

        /// <summary>Tap on a rope: it slides off if nothing is in the way, otherwise it snaps back and costs a heart.</summary>
        public PullResult Pull(int rope)
        {
            LastBlocks.Clear();
            if (Over || rope < 0 || rope >= OnDeck.Length || !OnDeck[rope]) return PullResult.Ignored;
            Moves++;
            if (!Board.CanPull(rope, OnDeck, LastBlocks))
            {
                Hearts--;
                HeartsLost++;
                return PullResult.Blocked;
            }
            Remove(rope);
            return PullResult.Pulled;
        }

        /// <summary>Snip booster: cut any rope off the deck, blocked or not. Its bollard stays.</summary>
        public bool Snip(int rope)
        {
            if (Over || rope < 0 || rope >= OnDeck.Length || !OnDeck[rope]) return false;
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

        /// <summary>Every rope that can be pulled now, in rope order.</summary>
        public List<int> FreeRopes()
        {
            var list = new List<int>();
            for (int r = 0; r < OnDeck.Length; r++)
                if (OnDeck[r] && Board.CanPull(r, OnDeck)) list.Add(r);
            return list;
        }

        private void Remove(int rope)
        {
            OnDeck[rope] = false;
            Remaining--;
            RopeRemoved?.Invoke(rope);
        }
    }
}
