using System;
using System.Collections.Generic;
using System.Linq;

namespace KnotLoose.Core
{
    /// <summary>
    /// What each level number holds (GDD: "Knot curriculum", "Difficulty curve"): board size, rope count, hard and knot
    /// levels, the port, and the difficulty band the casual-player win rate must fall in.
    /// </summary>
    public static class Curriculum
    {
        public const int ChapterLength = 30, Knots = 24, LaunchLevels = 200;
        /// <summary>The pullable-rope shimmer hint is shown up to this level.</summary>
        public const int HintUntil = 19;
        /// <summary>Pegs (GDD: "Mechanics and when they arrive").</summary>
        public const int PegsFrom = 8;
        /// <summary>Tied ropes, hatches and wet ropes (GDD: "Mechanics and when they arrive"; <see cref="LevelElements"/>).</summary>
        public const int TiesFrom = 16, HatchesFrom = 36, WetFrom = 46;   // the GDD table says 15, 35, 45: all Hard levels, so one later
        public const int LinksFrom = 26, TarpsFrom = 61, PulleysFrom = 76;   // 25, 60 and 75 in the GDD, also Hard levels

        /// <summary>The level that brings in a new element, and the one after it, are a little easier.</summary>
        public static bool Introduces(int level) => level == PegsFrom || level == TiesFrom || level == HatchesFrom || level == WetFrom ||
                                                    level == LinksFrom || level == TarpsFrom || level == PulleysFrom;

        public static readonly string[] Ports = { "Seto Harbour", "Lantern Bay", "Kujira Point", "Hoshi Reef" };

        /// <summary>Every 5th level is a Hard level. Knot levels never are.</summary>
        public static bool IsHard(int level) => level % 5 == 0;

        /// <summary>The knot taken apart on this level (0..23), or -1. Knot levels: 3, 7, 12, 18, then every 5 to 118.</summary>
        public static int KnotIndex(int level)
        {
            switch (level)
            {
                case 3: return 0;
                case 7: return 1;
                case 12: return 2;
                case 18: return 3;
            }
            if (level >= 23 && level <= 118 && (level - 23) % 5 == 0) return 4 + (level - 23) / 5;
            return -1;
        }

        /// <summary>The port chapter a level belongs to (the four ports repeat after level 120).</summary>
        public static int Chapter(int level) => ((Math.Max(1, level) - 1) / ChapterLength) % Ports.Length;

        public static string Port(int level) => Ports[Chapter(level)];

        /// <summary>The generator settings for a level. The sawtooth climbs across each 5 levels and drops after the Hard one.</summary>
        public static GenParams Params(int level)
        {
            int n = Math.Max(1, level);
            var p = new GenParams();
            if (n <= 2) { p.Width = 6; p.Height = 7; }
            else if (n <= 5) { p.Width = 7; p.Height = 9; }
            else if (n <= 10) { p.Width = 8; p.Height = 10; }
            else { p.Width = 9; p.Height = 11; }

            if (n == 1) { p.Ropes = 3; p.Crossings = 0; p.MaxLength = 4; p.Colors = 3; return p; }
            if (n == 2) { p.Ropes = 4; p.Crossings = 1; p.MaxLength = 4; p.Colors = 3; return p; }

            double baseRopes = 4 + 8 * (1 - Math.Exp(-(n - 2) / 40.0));
            int saw = new[] { 0, 0, 1, 1, 2 }[(n - 1) % 5];   // positions 1..5 in each block of five; the 5th is Hard
            p.Ropes = (int)Math.Round(baseRopes) + saw;
            p.Ropes = Math.Min(p.Ropes, p.Width * p.Height / 7);
            // Longer ropes as the game goes on: they sweep across the deck and cross more of the others.
            double tangle = 0.6 + 0.8 * Math.Min(1.0, n / 40.0);
            p.Crossings = (int)Math.Round(p.Ropes * tangle);
            p.MinLength = n < 10 ? 3 : 5;
            p.MaxLength = 5 + Math.Min(9, n / 4);
            p.Pegs = n < PegsFrom ? 0 : Math.Min(4, 1 + (n - PegsFrom) / 15);
            p.Colors = n <= 6 ? 4 : n <= 15 ? 5 : 6;
            return p;
        }

        /// <summary>The share of casual players who should clear the level (centre of the band, ± 0.1).</summary>
        public static double TargetWinRate(int level)
        {
            if (level <= 3) return 0.95;
            double centre = 0.5 + 0.45 * Math.Exp(-level / 30.0);
            if (IsHard(level)) centre -= 0.15;
            else if (KnotIndex(level) >= 0) centre += 0.05;   // the knot level is the reward, not the wall
            if (Introduces(level) || Introduces(level - 1)) centre += 0.1;   // a new element comes on an easy level
            return Math.Max(0.25, centre);
        }

        /// <summary>
        /// Builds a level: several seeds are generated and the one whose casual win rate is closest to the target is kept.
        /// Knot levels are built from the knot's definition instead (<see cref="KnotLevelBuilder"/>). Deterministic for a
        /// level number.
        /// </summary>
        public static LevelData Build(int level, int candidates = 12)
        {
            // Knot levels: the real knot taken apart, once the knot has been drawn (KnotLibrary).
            var knot = KnotIndex(level) >= 0 ? KnotLibrary.Get(KnotIndex(level)) : null;
            if (knot != null)
            {
                var data = KnotLevelBuilder.Build(knot, level);
                if (data != null) return data;
            }

            double target = TargetWinRate(level);
            // If the full settings won't build, or only build boards far harder than the target (the elements add up),
            // ease off a step at a time: fewer crossings first, then fewer ropes. The closest board wins.
            LevelData overall = null;
            double overallScore = double.MaxValue;
            // Link levels are built round an order puzzle (LinkPuzzle), gentler on the level that brings links in; only
            // if no seed builds one does the level fall back to an ordinary board.
            for (int pass = LevelElements.Links(level) > 0 ? 0 : 1; pass < 2 && overall == null; pass++)
            {
                bool puzzle = pass == 0;
                for (int relax = 0; relax < 8; relax++)
                {
                    var p = Params(level);
                    p.Crossings = Math.Max(0, (int)Math.Round(p.Crossings * Math.Pow(0.85, relax)));
                    p.Ropes = Math.Max(3, p.Ropes - relax / 2);
                    LevelData best = null;
                    double bestScore = double.MaxValue;
                    var scored = new List<(double score, LevelData data)>();
                    for (int i = 0; i < candidates * 3 && (best == null || i < candidates); i++)
                    {
                        var data = puzzle
                            // Every third candidate without the rope holding C down: a gentler puzzle, so a level
                            // has easier and harder boards to choose from.
                            ? LinkPuzzle.Generate(p, level * 1000 + relax * 100 + i, hold: level != LinksFrom && i % 3 != 2)
                            : LevelGenerator.Generate(p, level * 1000 + relax * 100 + i);
                        if (data == null) continue;
                        LevelElements.Add(data, level, level * 1000 + relax * 100 + i);
                        if (data.Validate() != null) continue;
                        var board = new Board(data);
                        if (!Solver.Solve(board).Solvable) continue;   // can't happen by construction: belt and braces
                        double score = Math.Abs(Solver.CasualWinRate(board, 300, level) - target);
                        scored.Add((score, data));
                        if (score < bestScore) { bestScore = score; best = data; }
                    }
                    if (best == null) continue;
                    // From link levels on, 300 plays are too few to tell boards apart (orders that jam make the result
                    // swing), and the board that merely looked closest wins: measure the three best again, five times as
                    // long, and take the closest of those.
                    if (level >= LinksFrom && scored.Count > 1)
                    {
                        bestScore = double.MaxValue;
                        foreach (var (_, d) in scored.OrderBy(c => c.score).Take(3))
                        {
                            double score = Math.Abs(Solver.CasualWinRate(new Board(d), 1500, level * 7 + 1) - target);
                            if (score < bestScore) { bestScore = score; best = d; }
                        }
                    }
                    if (bestScore < overallScore) { overallScore = bestScore; overall = best; }
                    // Close enough: within 0.15, or 0.10 from link levels on (where the measure above is the longer one).
                    // Hard levels are each block's wall, so from link levels on they are aimed tighter: 0.05 (28 Nov;
                    // at 0.10 several landed 0.08-0.12 too hard over 3,000 plays).
                    if (overallScore <= (level < LinksFrom ? 0.15 : IsHard(level) ? 0.05 : 0.10)) break;
                }
            }
            if (overall == null) return null;
            overall.number = level;
            overall.hard = IsHard(level);
            overall.knot = KnotIndex(level);
            return overall;
        }
    }
}
