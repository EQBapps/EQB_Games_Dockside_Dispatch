using System;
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
        private readonly int[,] _firstIdx, _secondIdx;   // ...and the cell's index on that rope's path
        /// <summary>Lane cells and the ropes whose lanes they are (with the index along the lane): a dragged rope's tip
        /// moves into its lane, and then fills those cells.</summary>
        private readonly Dictionary<Pt, List<(int rope, int index)>> _laneUsers = new Dictionary<Pt, List<(int, int)>>();
        /// <summary>For each crossing in <see cref="Crossings"/>, the cell's index on this rope and on the other.</summary>
        public readonly List<(int mine, int theirs)>[] CrossIdx;

        /// <summary>The rope dragged when this one is pulled off (-1: none), and the reverse.</summary>
        public readonly int[] FollowerOf, LeaderOf;
        /// <summary>How far a leader drags its follower, in cells.</summary>
        public const int DragCells = 2;
        private readonly bool[,] _post;            // bollards (every rope's tail) and pegs
        private readonly int[,] _hatch;            // hatch colour + 1 (0: none)
        private readonly bool[,] _pulley;

        /// <summary>Ropes that leave tail first (their forward lane meets a pulley); their <see cref="Lanes"/> run back from the tail.</summary>
        public readonly bool[] Reversed;
        /// <summary>Each rope's forward lane (from the tip), whatever way it leaves.</summary>
        public readonly Pt[][] ForwardLanes;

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
            _firstIdx = new int[Width, Height];
            _secondIdx = new int[Width, Height];
            CrossIdx = new List<(int, int)>[RopeCount];
            FollowerOf = new int[RopeCount];
            LeaderOf = new int[RopeCount];
            for (int r = 0; r < RopeCount; r++) FollowerOf[r] = LeaderOf[r] = -1;
            for (int i = 0; i < level.LinkCount; i++)
            {
                FollowerOf[level.links[i * 2]] = level.links[i * 2 + 1];
                LeaderOf[level.links[i * 2 + 1]] = level.links[i * 2];
            }
            _post = new bool[Width, Height];
            _hatch = new int[Width, Height];
            _pulley = new bool[Width, Height];
            for (int i = 0; i < level.PulleyCount; i++) _pulley[level.Pulley(i).X, level.Pulley(i).Y] = true;
            Reversed = new bool[RopeCount];
            ForwardLanes = new Pt[RopeCount][];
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
                    if (_first[c.X, c.Y] < 0) { _first[c.X, c.Y] = r; _firstIdx[c.X, c.Y] = i; }
                    else { _second[c.X, c.Y] = r; _secondIdx[c.X, c.Y] = i; }
                }
                Paths[r] = path;
                if (LeaderOf[r] < 0) _post[path[0].X, path[0].Y] = true;   // a follower's tail is tied to its leader, not to a bollard
                var dir = TipDirs[r] = Dirs.Between(path[path.Length - 2], path[path.Length - 1]);
                var lane = new List<Pt>();
                for (var p = path[path.Length - 1] + dir.Step(); In(p); p += dir.Step()) lane.Add(p);
                ForwardLanes[r] = lane.ToArray();
                if (lane.Exists(c => _pulley[c.X, c.Y]))
                {
                    // A pulley ahead: the rope leaves tail first, back along its first stretch and out past its bollard.
                    Reversed[r] = true;
                    var back = Dirs.Between(path[1], path[0]);
                    lane.Clear();
                    for (var p = path[0] + back.Step(); In(p); p += back.Step()) lane.Add(p);
                }
                Lanes[r] = lane.ToArray();
                for (int i = 0; i < Lanes[r].Length; i++)
                {
                    if (!_laneUsers.TryGetValue(Lanes[r][i], out var users)) _laneUsers[Lanes[r][i]] = users = new List<(int, int)>();
                    users.Add((r, i));
                }
                Crossings[r] = new List<(Pt, int, bool)>();
                CrossIdx[r] = new List<(int, int)>();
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
                for (int i = 0; i < Paths[r].Length; i++)
                {
                    var c = Paths[r][i];
                    if (!crossingAt.TryGetValue(c, out var x)) continue;
                    int other = x.top == r ? x.under : x.top;
                    Crossings[r].Add((c, other, x.top == r));
                    CrossIdx[r].Add((i, Array.IndexOf(Paths[other], c)));
                }
        }

        public bool In(Pt p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>A bollard or peg stands in this cell. They stay after their rope has gone.</summary>
        public bool IsPost(Pt p) => _post[p.X, p.Y];

        public bool IsPulley(Pt p) => _pulley[p.X, p.Y];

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
        /// The rope on the deck occupying a cell (other than <paramref name="except"/>), or -1. A dragged rope
        /// (<paramref name="shift"/> cells along) has left the first cells of its path and filled the first cells of its lane.
        /// </summary>
        public int Occupant(Pt cell, bool[] onDeck, int[] shift, int except = -1)
        {
            int a = _first[cell.X, cell.Y], b = _second[cell.X, cell.Y];
            if (a >= 0 && a != except && onDeck[a] && _firstIdx[cell.X, cell.Y] >= Shift(shift, a)) return a;
            if (b >= 0 && b != except && onDeck[b] && _secondIdx[cell.X, cell.Y] >= Shift(shift, b)) return b;
            if (shift != null && _laneUsers.TryGetValue(cell, out var users))
                foreach (var (r, i) in users)
                    if (r != except && onDeck[r] && i < shift[r]) return r;
            return -1;
        }

        private static int Shift(int[] shift, int rope) => shift == null ? 0 : shift[rope];

        /// <summary>
        /// Where a follower ends up when its leader leaves: up to <see cref="DragCells"/> cells further along its lane,
        /// stopping early at a post, a hatch of another colour or a rope in the way. Returns its new shift.
        /// </summary>
        public int Dragged(int follower, bool[] onDeck, int[] shift)
        {
            int s = shift[follower];
            var lane = Lanes[follower];
            for (int k = 0; k < DragCells && s < lane.Length; k++)
            {
                var c = lane[s];
                int hatch = _hatch[c.X, c.Y] - 1;
                if (_post[c.X, c.Y] || (hatch >= 0 && hatch != Level.ropes[follower].color) || Occupant(c, onDeck, shift, follower) >= 0) break;
                s++;
            }
            return s;
        }

        /// <summary>
        /// Checks the pull rule for a rope still on the deck: it must be on top at every crossing it still has, and its exit
        /// lane must be empty. Every reason it can't move is added to <paramref name="blocks"/> (cleared first), nearest the
        /// tip first. Returns true when the rope can be pulled. <paramref name="shift"/>: how far each rope has been dragged
        /// (linked ropes); null when none has.
        /// </summary>
        public bool CanPull(int rope, bool[] onDeck, List<Block> blocks = null, int[] shift = null)
        {
            blocks?.Clear();
            bool ok = true;
            // The exit lane, from the (possibly dragged) tip outwards: the first thing in the way is the one it would hit.
            var lane = Lanes[rope];
            for (int li = Shift(shift, rope); li < lane.Length; li++)
            {
                var cell = lane[li];
                if (_post[cell.X, cell.Y] || _pulley[cell.X, cell.Y])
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
                int hit = Occupant(cell, onDeck, shift, rope);
                if (hit >= 0)
                {
                    ok = false;
                    blocks?.Add(new Block(BlockKind.LaneRope, hit, cell));
                    break;
                }
            }
            // Ropes lying on top of this one, from the tip back to the tail (a dragged rope has left its first crossings).
            var crossings = Crossings[rope];
            for (int i = crossings.Count - 1; i >= 0; i--)
            {
                var (cell, other, onTop) = crossings[i];
                if (onTop || !onDeck[other]) continue;
                var (mine, theirs) = CrossIdx[rope][i];
                if (mine < Shift(shift, rope) || theirs < Shift(shift, other)) continue;
                ok = false;
                if (blocks == null) break;
                blocks.Add(new Block(BlockKind.Under, other, cell));
            }
            return ok;
        }

        /// <summary>
        /// True when the rope has no rope on top of it at any crossing the player can see (what they see at a glance).
        /// <paramref name="hidden"/>: crossings under a tarp, which can't be seen.
        /// </summary>
        public bool LooksFree(int rope, bool[] onDeck, int[] shift = null, Func<Pt, bool> hidden = null)
        {
            for (int i = 0; i < Crossings[rope].Count; i++)
            {
                var (cell, other, onTop) = Crossings[rope][i];
                if (onTop || !onDeck[other]) continue;
                var (mine, theirs) = CrossIdx[rope][i];
                if (mine < Shift(shift, rope) || theirs < Shift(shift, other)) continue;
                if (hidden != null && hidden(cell)) continue;
                return false;
            }
            return true;
        }
    }
}
