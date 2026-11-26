using System.Collections.Generic;
using System.Linq;
using KnotLoose.Core;
using NUnit.Framework;

namespace KnotLoose.Tests
{
    public class CoreRulesTests
    {
        private static RopeSpec Rope(int color, params (int x, int y)[] cells) =>
            RopeSpec.From(cells.Select(c => new Pt(c.x, c.y)).ToList(), color);

        /// <summary>
        /// 5 x 5 board. Rope 0 runs across row 2 left to right (tip pointing right, off the board). Rope 1 runs up column 2
        /// (tip pointing up). They cross at (2, 2).
        /// </summary>
        private static LevelData Cross(int top)
        {
            var level = new LevelData { width = 5, height = 5 };
            level.ropes.Add(Rope(0, (0, 2), (1, 2), (2, 2), (3, 2), (4, 2)));
            level.ropes.Add(Rope(1, (2, 0), (2, 1), (2, 2), (2, 3), (2, 4)));
            level.crossings.Add(new CrossingSpec { x = 2, y = 2, top = top, under = 1 - top });
            return level;
        }

        [Test]
        public void CrossingBoard_IsValid() => Assert.IsNull(Cross(0).Validate());

        [Test]
        public void TopRopeMoves_UnderRopeIsPinnedUntilTopIsGone()
        {
            var s = new GameSession(Cross(top: 0));
            Assert.IsTrue(s.CanPull(0));
            Assert.IsFalse(s.CanPull(1));

            Assert.AreEqual(PullResult.Blocked, s.Pull(1));
            Assert.AreEqual(GameSession.MaxHearts - 1, s.Hearts);
            Assert.AreEqual(BlockKind.Under, s.LastBlocks[0].Kind);
            Assert.AreEqual(0, s.LastBlocks[0].Rope);

            Assert.AreEqual(PullResult.Pulled, s.Pull(0));
            Assert.AreEqual(PullResult.Pulled, s.Pull(1));
            Assert.IsTrue(s.Won);
            Assert.AreEqual(2, s.Stars, "one heart lost: two stars");
        }

        [Test]
        public void RopeInTheExitLane_Blocks()
        {
            // Rope 0: (0,0)->(1,0)->(1,1), tip up; its lane is (1,2), (1,3), (1,4). Rope 1 lies across (0..2, 3).
            var level = new LevelData { width = 5, height = 5 };
            level.ropes.Add(Rope(0, (0, 0), (1, 0), (1, 1)));
            level.ropes.Add(Rope(1, (0, 3), (1, 3), (2, 3), (3, 3)));
            Assert.IsNull(level.Validate());
            var s = new GameSession(level);
            Assert.AreEqual(PullResult.Blocked, s.Pull(0));
            Assert.AreEqual(BlockKind.LaneRope, s.LastBlocks[0].Kind);
            Assert.AreEqual(1, s.LastBlocks[0].Rope);
            Assert.AreEqual(new Pt(1, 3), s.LastBlocks[0].Cell);
            Assert.AreEqual(PullResult.Pulled, s.Pull(1));
            Assert.AreEqual(PullResult.Pulled, s.Pull(0));
        }

        [Test]
        public void BollardInTheExitLane_BlocksEvenAfterItsRopeHasGone()
        {
            // Rope 1's tail (a bollard) at (1,3) sits in rope 0's lane. Rope 1 leaves; its bollard stays.
            var level = new LevelData { width = 5, height = 5 };
            level.ropes.Add(Rope(0, (0, 0), (1, 0), (1, 1)));
            level.ropes.Add(Rope(1, (1, 3), (2, 3), (3, 3)));
            var s = new GameSession(level);
            Assert.AreEqual(PullResult.Pulled, s.Pull(1));
            Assert.AreEqual(PullResult.Blocked, s.Pull(0));
            Assert.AreEqual(BlockKind.LanePost, s.LastBlocks[0].Kind);
            Assert.IsFalse(Solver.Solve(level).Solvable);
        }

        [Test]
        public void PegInTheExitLane_Blocks()
        {
            var level = new LevelData { width = 5, height = 5, pegs = new[] { 1, 3 } };
            level.ropes.Add(Rope(0, (0, 0), (1, 0), (1, 1)));
            Assert.IsNull(level.Validate());
            var s = new GameSession(level);
            Assert.AreEqual(PullResult.Blocked, s.Pull(0));
            Assert.AreEqual(BlockKind.LanePost, s.LastBlocks[0].Kind);
        }

        [Test]
        public void ThreeMistakes_Lose_SecondChanceOnce()
        {
            var s = new GameSession(Cross(top: 0));
            for (int i = 0; i < GameSession.MaxHearts; i++) s.Pull(1);
            Assert.IsTrue(s.Lost);
            Assert.AreEqual(PullResult.Ignored, s.Pull(0), "nothing moves once the level is lost");
            Assert.IsTrue(s.SecondChance());
            Assert.AreEqual(GameSession.SecondChanceHearts, s.Hearts);
            Assert.IsFalse(s.SecondChance(), "only one second chance per level");
            Assert.AreEqual(PullResult.Pulled, s.Pull(0));
            Assert.AreEqual(PullResult.Pulled, s.Pull(1));
            Assert.IsTrue(s.Won);
            Assert.AreEqual(1, s.Stars);
        }

        [Test]
        public void Boosters_SnipPeekMend()
        {
            var s = new GameSession(Cross(top: 0));
            Assert.AreEqual(0, s.Peek(), "Peek shows the one free rope");
            Assert.IsFalse(s.Mend(), "no heart to give back yet");
            s.Pull(1);
            Assert.IsTrue(s.Mend());
            Assert.AreEqual(GameSession.MaxHearts, s.Hearts);
            Assert.IsTrue(s.Snip(1), "Snip cuts a pinned rope");
            Assert.IsFalse(s.OnDeck[1]);
            Assert.AreEqual(PullResult.Pulled, s.Pull(0));
            Assert.IsTrue(s.Won);
        }

        [Test]
        public void Validate_RejectsBadBoards()
        {
            var shared = Cross(0);
            shared.crossings.Clear();
            StringAssert.Contains("without a crossing", shared.Validate());

            var bend = new LevelData { width = 5, height = 5 };
            bend.ropes.Add(Rope(0, (0, 2), (1, 2), (2, 2), (2, 3)));        // bends at (2,2)
            bend.ropes.Add(Rope(1, (2, 0), (2, 1), (2, 2), (3, 2), (4, 2)));
            bend.crossings.Add(new CrossingSpec { x = 2, y = 2, top = 0, under = 1 });
            StringAssert.Contains("straight and square", bend.Validate());

            var jump = new LevelData { width = 5, height = 5 };
            jump.ropes.Add(Rope(0, (0, 0), (2, 0)));
            StringAssert.Contains("jumps", jump.Validate());
        }
    }

    public class GeneratorTests
    {
        [Test]
        public void First60Levels_AreValid_Solvable_AndRepeatable()
        {
            for (int n = 1; n <= 60; n++)
            {
                var level = Curriculum.Build(n, 4);
                Assert.IsNotNull(level, $"level {n} could not be built");
                Assert.IsNull(level.Validate(), $"level {n}: {level.Validate()}");
                Assert.IsTrue(Solver.Solve(level).Solvable, $"level {n} can't be cleared");
                Assert.AreEqual(Curriculum.IsHard(n), level.hard);
                Assert.AreEqual(Curriculum.KnotIndex(n), level.knot);
            }
            var a = Curriculum.Build(17, 4);
            var b = Curriculum.Build(17, 4);
            CollectionAssert.AreEqual(a.ropes.SelectMany(r => r.cells), b.ropes.SelectMany(r => r.cells), "same level number, same board");
        }

        [Test]
        public void Generator_MeetsTheReadabilityRules()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var level = LevelGenerator.Generate(new GenParams { Ropes = 10, Crossings = 7, Pegs = 2, MaxLength = 9 }, seed);
                if (level == null) continue;
                var board = new Board(level);
                Assert.IsTrue(Solver.Solve(board).Solvable, $"seed {seed}");
                for (int r = 0; r < board.RopeCount; r++)
                {
                    Assert.GreaterOrEqual(board.Paths[r].Length, 3, $"seed {seed} rope {r} too short");
                    // Crossings at least 2 cells apart along a rope.
                    var idx = board.Crossings[r].Select(c => System.Array.IndexOf(board.Paths[r], c.cell)).OrderBy(i => i).ToList();
                    for (int i = 1; i < idx.Count; i++) Assert.GreaterOrEqual(idx[i] - idx[i - 1], 3, $"seed {seed} rope {r}");
                    // A rope never lies in its own exit lane.
                    Assert.IsFalse(board.Lanes[r].Any(c => board.Paths[r].Contains(c)), $"seed {seed} rope {r}");
                }
            }
        }

        [Test]
        public void KnotLevels_FollowTheCurriculum()
        {
            var knotLevels = Enumerable.Range(1, 130).Where(n => Curriculum.KnotIndex(n) >= 0).ToList();
            Assert.AreEqual(KnotCatalog.All.Length, knotLevels.Count);
            CollectionAssert.AreEqual(new[] { 3, 7, 12, 18, 23, 28 }, knotLevels.Take(6));
            Assert.AreEqual(118, knotLevels.Last());
            Assert.IsFalse(knotLevels.Any(Curriculum.IsHard), "knot levels are never Hard levels");
            for (int k = 0; k < knotLevels.Count; k++)
                Assert.AreEqual(k / 6, Curriculum.Chapter(knotLevels[k]), $"knot {k} is in the wrong port");
        }
    }

    public class KnotTests
    {
        [Test]
        public void ChapterOneKnots_AreDrawnAndFollowTheRules()
        {
            for (int k = 0; k < 6; k++)
            {
                var def = KnotLibrary.Get(k);
                Assert.IsNotNull(def, $"knot {k} isn't drawn");
                Assert.IsNull(def.Validate(), $"{def.Info.Name}: {def.Validate()}");
                Assert.IsTrue(def.TieCrossings().Any(), $"{def.Info.Name} has no crossings to tie");
            }
        }

        [Test]
        public void KnotLevels_AreTheRealKnotTakenApart()
        {
            foreach (int level in new[] { 3, 7, 12, 18, 23, 28 })
            {
                var def = KnotLibrary.Get(Curriculum.KnotIndex(level));
                var data = KnotLevelBuilder.Build(def, level, 3);
                Assert.IsNotNull(data, $"level {level}: no cut of the {def.Info.Name} works");
                Assert.IsNull(data.Validate(), $"level {level}: {data.Validate()}");
                Assert.IsTrue(Solver.Solve(data).Solvable, $"level {level} can't be cleared");
                int knotCrossings = def.Crossings.Count(x => !x.WithObject);
                Assert.GreaterOrEqual(data.crossings.Count, knotCrossings, $"level {level} lost some of the knot's crossings");
                Assert.AreEqual(def.Knot, data.knot);
            }
        }
    }

    public class ElementTests
    {
        private static RopeSpec Rope(int color, params (int x, int y)[] cells) =>
            RopeSpec.From(cells.Select(c => new Pt(c.x, c.y)).ToList(), color);

        /// <summary>The 5 x 5 crossing board: rope 0 across row 2 (tip right), rope 1 up column 2 (tip up), 0 on top.</summary>
        private static LevelData Cross()
        {
            var level = new LevelData { width = 5, height = 5 };
            level.ropes.Add(Rope(0, (0, 2), (1, 2), (2, 2), (3, 2), (4, 2)));
            level.ropes.Add(Rope(1, (2, 0), (2, 1), (2, 2), (2, 3), (2, 4)));
            level.crossings.Add(new CrossingSpec { x = 2, y = 2, top = 0, under = 1 });
            return level;
        }

        [Test]
        public void TiedRopes_FirstTapLoosens_NoHeart()
        {
            var level = Cross();
            level.crossings[0].tied = true;
            var s = new GameSession(level);
            Assert.AreEqual(PullResult.Untied, s.Pull(1), "the first tap on either rope loosens the knot");
            Assert.AreEqual(GameSession.MaxHearts, s.Hearts);
            Assert.AreEqual(PullResult.Blocked, s.Pull(1), "then the rules are as usual: rope 1 is under rope 0");
            Assert.AreEqual(PullResult.Pulled, s.Pull(0));
            Assert.AreEqual(PullResult.Pulled, s.Pull(1));
            Assert.IsTrue(s.Won);
        }

        [Test]
        public void Hatch_LetsOnlyItsOwnColourThrough()
        {
            var level = new LevelData { width = 5, height = 3 };
            level.ropes.Add(Rope(2, (0, 1), (1, 1), (2, 1)));   // tip at (2,1), lane (3,1), (4,1)
            level.hatches = new[] { 4, 1, 3 };                    // a hatch of colour 3 in that lane
            Assert.IsNull(level.Validate());
            Assert.IsFalse(new Board(level).CanPull(0, new[] { true }), "another colour's hatch blocks");
            level.hatches = new[] { 4, 1, 2 };
            Assert.IsTrue(new Board(level).CanPull(0, new[] { true }), "its own colour's hatch lets it through");
        }

        [Test]
        public void WetRope_SwellsAtZero_CostsAHeart_AndStartsAgain()
        {
            var level = Cross();
            level.ropes[1].wet = 2;
            var s = new GameSession(level);
            s.Pull(1);   // blocked: a heart, and the counter goes 2 -> 1
            Assert.AreEqual(1, s.WetLeft[1]);
            Assert.AreEqual(GameSession.MaxHearts - 1, s.Hearts);
            s.Pull(0);   // pulled: 1 -> 0, swells: another heart, counter back to 2
            Assert.AreEqual(1, s.LastSwelled.Count);
            Assert.AreEqual(2, s.WetLeft[1]);
            Assert.AreEqual(GameSession.MaxHearts - 2, s.Hearts);
        }

        [Test]
        public void ElementLevels_AreValidAndSolvable()
        {
            foreach (int level in new[] { Curriculum.TiesFrom, 20, Curriculum.HatchesFrom, 40, Curriculum.WetFrom, 60 })
            {
                var data = Curriculum.Build(level);
                Assert.IsNull(data.Validate(), $"level {level}: {data.Validate()}");
                Assert.IsTrue(Solver.Solve(data).Solvable, $"level {level} can't be cleared");
                Assert.AreEqual(LevelElements.Ties(level), data.crossings.Count(x => x.tied), $"level {level} ties");
                Assert.AreEqual(LevelElements.WetRopes(level), data.ropes.Count(r => r.wet > 0), $"level {level} wet ropes");
            }
        }
    }
}
