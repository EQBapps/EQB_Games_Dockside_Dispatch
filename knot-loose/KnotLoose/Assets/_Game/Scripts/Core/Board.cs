using System.Collections.Generic;

namespace KnotLoose.Core
{
    /// <summary>Why a pull failed, and what to flash so the player learns why.</summary>
    public enum BlockKind
    {
        /// <summary>Another rope lies on top of this one at a crossing.</summary>
        Under,
        /// <summary>A rope is in the exit lane.</summary>
        LaneRope,
        /// <summary>A bollard or peg is in the exit lane.</summary>
        LanePost,
        /// <summary>A hatch of another colour is in the exit lane.</summary>
        LaneHatch,
    }

    public readonly struct Block
    {
        public readonly BlockKind Kind;
        /// <summary>The rope in the way (-1 for a bollard or peg).</summary>
        public readonly int Rope;
        public readonly Pt Cell;
        public Block(BlockKind kind, int rope, Pt cell) { Kind = kind; Rope = rope; Cell = cell; }
        public override string ToString() => $"{Kind} rope {Rope} at {Cell}";
    }

    /// <summary>
    /// The fixed layout of a level, ready for rule checks: where every rope runs, its exit lane, every crossing and post.
    /// Which ropes are still on the deck is kept by the caller (<see cref="GameSession"/>, the solver).
    /// </summary>
    public class Board
    {
        public readonly LevelData Level;
        public readonly int Width, Height;
        public readonly int RopeCount;
        /// <summary>Each rope's cells, tail first.</summary>
        public readonly Pt[][] Paths;
        /// <summary>Each rope's exit lane: the cells from the tip, in the tip's direction, to the edge of the board.</summary>
        public readonly Pt[][] Lanes;
        public readonly Dir[] TipDirs;
        /// <summary>Each rope's crossings, in path order (tail first): the cell and the other rope, and whether this one is on top.</summary>
        public readonly List<(Pt cell, int other, bool onTop)>[] Crossings;

        private readonly int[,] _first, _second;   // the ropes in each cell (-1: none)
        private readonly bool[,] _post;            // bollards (every rope's tail) and pegs
        private readonly int[,] _hatch;            // hatch colour + 1 (0: none)

        /// <summary>The tied crossing on each rope (-1: none), as an index into the level's crossings.</summary>
        public readonly int[] TieOf;

        public Board(LevelData level)
        {
            Level = level;
            Width = level.width;
            Height = level.height;
            RopeCount = level.ropes.Count;
            Paths = new Pt[RopeCount][];
            Lanes = new Pt[RopeCount][];
            TipDirs = new Dir[RopeCount];
            Crossings = new List<(Pt, int, bool)>[RopeCount];
            _first = new int[Width, Height];
            _second = new int[Width, Height];
            _post = new bool[Width, Height];
            _hatch = new int[Width, Height];
            TieOf = new int[RopeCount];
            for (int r = 0; r < RopeCount; r++) TieOf[r] = -1;
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                _first[x, y] = _second[x, y] = -1;

            for (int r = 0; r < RopeCount; r++)
            {
                var spec = level.ropes[r];
                var path = new Pt[spec.Length];
                for (int i = 0; i < path.Length; i++)
                {
                    var c = path[i] = spec.Cell(i);
                    if (_first[c.X, c.Y] < 0) _first[c.X, c.Y] = r;
                    else _second[c.X, c.Y] = r;
                }
                Paths[r] = path;
                _post[path[0].X, path[0].Y] = true;
                var dir = TipDirs[r] = Dirs.Between(path[path.Length - 2], path[path.Length - 1]);
                var lane = new List<Pt>();
                for (var p = path[path.Length - 1] + dir.Step(); In(p); p += dir.Step()) lane.Add(p);
                Lanes[r] = lane.ToArray();
                Crossings[r] = new List<(Pt, int, bool)>();
            }
            for (int i = 0; i < level.PegCount; i++)
            {
                var p = level.Peg(i);
                _post[p.X, p.Y] = true;
            }
            for (int i = 0; i < level.HatchCount; i++)
            {
                var h = level.Hatch(i);
                _hatch[h.X, h.Y] = level.HatchColor(i) + 1;
            }
            for (int i = 0; i < level.crossings.Count; i++)
                if (level.crossings[i].tied) TieOf[level.crossings[i].top] = TieOf[level.crossings[i].under] = i;

            var crossingAt = new Dictionary<Pt, CrossingSpec>();
            foreach (var c in level.crossings) crossingAt[c.Cell] = c;
            for (int r = 0; r < RopeCount; r++)
                foreach (var c in Paths[r])
                    if (crossingAt.TryGetValue(c, out var x))
                        Crossings[r].Add((c, x.top == r ? x.under : x.top, x.top == r));
        }

        public bool In(Pt p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>A bollard or peg stands in this cell. They stay after their rope has gone.</summary>
        public bool IsPost(Pt p) => _post[p.X, p.Y];

        /// <summary>The colour of the hatch in a cell (-1: no hatch).</summary>
        public int HatchAt(Pt p) => _hatch[p.X, p.Y] - 1;

        public bool IsPeg(Pt p)
        {
            for (int i = 0; i < Level.PegCount; i++) if (Level.Peg(i) == p) return true;
            return false;
        }

        /// <summary>The ropes running through a cell (-1 where there is none).</summary>
        public (int first, int second) RopesAt(Pt p) => (_first[p.X, p.Y], _second[p.X, p.Y]);

        /// <summary>
        /// Checks the pull rule for a rope still on the deck: it must be on top at every crossing it still has, and its exit
        /// lane must be empty. Every reason it can't move is added to <paramref name="blocks"/> (cleared first), nearest the
        /// tip first. Returns true when the rope can be pulled.
        /// </summary>
        public bool CanPull(int rope, bool[] onDeck, List<Block> blocks = null)
        {
            blocks?.Clear();
            bool ok = true;
            // The exit lane, from the tip outwards: the first thing in the way is the one the rope would hit.
            foreach (var cell in Lanes[rope])
            {
                if (_post[cell.X, cell.Y])
                {
                    ok = false;
                    blocks?.Add(new Block(BlockKind.LanePost, -1, cell));
                    break;
                }
                int hatch = _hatch[cell.X, cell.Y] - 1;
                if (hatch >= 0 && hatch != Level.ropes[rope].color)
                {
                    ok = false;
                    blocks?.Add(new Block(BlockKind.LaneHatch, -1, cell));
                    break;
                }
                int a = _first[cell.X, cell.Y], b = _second[cell.X, cell.Y];
                int hit = a >= 0 && onDeck[a] ? a : b >= 0 && onDeck[b] ? b : -1;
                if (hit >= 0)
                {
                    ok = false;
                    blocks?.Add(new Block(BlockKind.LaneRope, hit, cell));
                    break;
                }
            }
            // Ropes lying on top of this one, from the tip back to the tail.
            var crossings = Crossings[rope];
            for (int i = crossings.Count - 1; i >= 0; i--)
            {
                var (cell, other, onTop) = crossings[i];
                if (onTop || !onDeck[other]) continue;
                ok = false;
                if (blocks == null) break;
                blocks.Add(new Block(BlockKind.Under, other, cell));
            }
            return ok;
        }

        /// <summary>True when the rope has no rope on top of it at any crossing (what a player sees at a glance).</summary>
        public bool LooksFree(int rope, bool[] onDeck)
        {
            foreach (var (_, other, onTop) in Crossings[rope])
                if (!onTop && onDeck[other]) return false;
            return true;
        }
    }
}
