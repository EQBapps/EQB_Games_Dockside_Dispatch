using System;
using System.Collections.Generic;

namespace KnotLoose.Core
{
    /// <summary>
    /// Checks and rates levels.
    /// <para>In the core rules nothing ever gets in the way again once it has gone (ropes only leave; posts never move), so
    /// pulling a free rope never makes another one harder to pull. A greedy pass that keeps pulling any free rope therefore
    /// clears every board that can be cleared at all. Linked ropes (level 25) break this and will need a full search.</para>
    /// </summary>
    public static class Solver
    {
        public class Result
        {
            public bool Solvable;
            /// <summary>One order that clears the board.</summary>
            public readonly List<int> Order = new List<int>();
            /// <summary>How many ropes were free before each pull: few choices means a harder level.</summary>
            public readonly List<int> FreeCounts = new List<int>();
            public double MeanFree;
            public int MinFree;
        }

        public static Result Solve(Board board)
        {
            var result = new Result();
            var onDeck = new bool[board.RopeCount];
            for (int i = 0; i < onDeck.Length; i++) onDeck[i] = true;
            int remaining = board.RopeCount;
            result.MinFree = int.MaxValue;
            double sum = 0;
            while (remaining > 0)
            {
                int first = -1, count = 0;
                for (int r = 0; r < onDeck.Length; r++)
                {
                    if (!onDeck[r] || !board.CanPull(r, onDeck)) continue;
                    if (first < 0) first = r;
                    count++;
                }
                if (first < 0) break;
                result.FreeCounts.Add(count);
                result.MinFree = Math.Min(result.MinFree, count);
                sum += count;
                result.Order.Add(first);
                onDeck[first] = false;
                remaining--;
            }
            result.Solvable = remaining == 0;
            if (result.FreeCounts.Count > 0) result.MeanFree = sum / result.FreeCounts.Count;
            if (result.MinFree == int.MaxValue) result.MinFree = 0;
            return result;
        }

        public static Result Solve(LevelData level) => Solve(new Board(level));

        /// <summary>
        /// Estimated share of casual players who clear the level without running out of hearts. The simulated player
        /// taps ropes that look free (nothing on top of them), but doesn't check exit lanes; after a blocked pull they
        /// don't try that rope again until something on the board changes.
        /// </summary>
        public static double CasualWinRate(Board board, int runs = 400, int seed = 1, int hearts = GameSession.MaxHearts)
        {
            var rng = new Random(seed);
            var onDeck = new bool[board.RopeCount];
            var tried = new bool[board.RopeCount];
            var candidates = new List<int>();
            int wins = 0;
            for (int run = 0; run < runs; run++)
            {
                for (int i = 0; i < onDeck.Length; i++) { onDeck[i] = true; tried[i] = false; }
                int remaining = onDeck.Length, left = hearts;
                while (remaining > 0 && left > 0)
                {
                    candidates.Clear();
                    for (int r = 0; r < onDeck.Length; r++)
                        if (onDeck[r] && !tried[r] && board.LooksFree(r, onDeck)) candidates.Add(r);
                    if (candidates.Count == 0)
                        for (int r = 0; r < onDeck.Length; r++)
                            if (onDeck[r] && !tried[r]) candidates.Add(r);
                    if (candidates.Count == 0) break;
                    int pick = candidates[rng.Next(candidates.Count)];
                    if (board.CanPull(pick, onDeck))
                    {
                        onDeck[pick] = false;
                        remaining--;
                        Array.Clear(tried, 0, tried.Length);
                    }
                    else
                    {
                        left--;
                        tried[pick] = true;
                    }
                }
                if (remaining == 0) wins++;
            }
            return (double)wins / runs;
        }
    }
}
