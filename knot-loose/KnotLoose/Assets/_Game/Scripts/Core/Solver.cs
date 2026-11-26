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

        public static Result Solve(Board board) => board.Level.LinkCount > 0 ? Search(board) : Greedy(board);

        /// <summary>
        /// Linked ropes break the "any free rope is safe" rule: pulling a leader drags its follower, which can block other
        /// lanes for good. So the solver searches. Pulling a rope that drags nothing is still always safe (it only ever
        /// removes obstacles), so the search takes those straight away and only branches between leaders.
        /// </summary>
        private static Result Search(Board board)
        {
            var result = new Result();
            int n = board.RopeCount;
            var onDeck = new bool[n];
            for (int i = 0; i < n; i++) onDeck[i] = true;
            var shift = new int[n];
            var failed = new HashSet<string>();
            result.Solvable = Dfs(board, onDeck, shift, n, failed, result.Order, result.FreeCounts);
            if (result.FreeCounts.Count > 0)
            {
                result.MinFree = int.MaxValue;
                double sum = 0;
                foreach (int c in result.FreeCounts) { sum += c; result.MinFree = Math.Min(result.MinFree, c); }
                result.MeanFree = sum / result.FreeCounts.Count;
            }
            return result;
        }

        private static bool Dfs(Board board, bool[] onDeck, int[] shift, int remaining, HashSet<string> failed, List<int> order, List<int> frees)
        {
            if (remaining == 0) return true;
            var key = Key(onDeck, shift);
            if (failed.Contains(key)) return false;
            var free = new List<int>();
            for (int r = 0; r < onDeck.Length; r++)
                if (onDeck[r] && board.CanPull(r, onDeck, null, shift)) free.Add(r);
            if (free.Count == 0) { failed.Add(key); return false; }
            // A free rope that drags nothing is a safe move: take it without branching.
            int safe = free.Find(r => board.FollowerOf[r] < 0 || !onDeck[board.FollowerOf[r]]);
            bool hasSafe = free.Exists(r => board.FollowerOf[r] < 0 || !onDeck[board.FollowerOf[r]]);
            var choices = hasSafe ? new List<int> { safe } : free;
            foreach (int r in choices)
            {
                onDeck[r] = false;
                int f = board.FollowerOf[r], old = f >= 0 ? shift[f] : 0;
                if (f >= 0 && onDeck[f]) shift[f] = board.Dragged(f, onDeck, shift);
                order.Add(r);
                frees.Add(free.Count);
                if (Dfs(board, onDeck, shift, remaining - 1, failed, order, frees)) return true;
                order.RemoveAt(order.Count - 1);
                frees.RemoveAt(frees.Count - 1);
                if (f >= 0) shift[f] = old;
                onDeck[r] = true;
            }
            failed.Add(key);
            return false;
        }

        private static string Key(bool[] onDeck, int[] shift)
        {
            var sb = new System.Text.StringBuilder(onDeck.Length * 2);
            for (int i = 0; i < onDeck.Length; i++) sb.Append(onDeck[i] ? (char)('a' + Math.Min(25, shift[i])) : '-');
            return sb.ToString();
        }

        private static Result Greedy(Board board)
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
        /// don't try that rope again until something on the board changes. Knots, hatches and wet ropes play out by the
        /// game's own rules (<see cref="GameSession"/>).
        /// </summary>
        public static double CasualWinRate(Board board, int runs = 400, int seed = 1, int hearts = GameSession.MaxHearts)
        {
            var rng = new Random(seed);
            var tried = new bool[board.RopeCount];
            var candidates = new List<int>();
            int wins = 0;
            for (int run = 0; run < runs; run++)
            {
                var s = new GameSession(board);
                Array.Clear(tried, 0, tried.Length);
                while (!s.Won && s.Hearts > 0 && s.Hearts > GameSession.MaxHearts - hearts)
                {
                    candidates.Clear();
                    for (int r = 0; r < s.OnDeck.Length; r++)
                        if (s.OnDeck[r] && !tried[r] && s.LooksFree(r)) candidates.Add(r);
                    if (candidates.Count == 0)
                        for (int r = 0; r < s.OnDeck.Length; r++)
                            if (s.OnDeck[r] && !tried[r]) candidates.Add(r);
                    if (candidates.Count == 0) break;
                    int pick = candidates[rng.Next(candidates.Count)];
                    switch (s.Pull(pick))
                    {
                        case PullResult.Pulled: Array.Clear(tried, 0, tried.Length); break;
                        case PullResult.Ignored: tried[pick] = true; break;
                        case PullResult.Blocked: tried[pick] = true; break;
                    }
                }
                if (s.Won) wins++;
            }
            return (double)wins / runs;
        }
    }
}
