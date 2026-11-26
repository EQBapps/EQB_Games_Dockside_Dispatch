using System;

namespace KnotLoose.Core
{
    /// <summary>A grid cell. x runs left to right, y bottom to top (the same way round as Unity's world space).</summary>
    public readonly struct Pt : IEquatable<Pt>
    {
        public readonly int X, Y;
        public Pt(int x, int y) { X = x; Y = y; }

        public static Pt operator +(Pt a, Pt b) => new Pt(a.X + b.X, a.Y + b.Y);
        public static Pt operator -(Pt a, Pt b) => new Pt(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Pt a, Pt b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Pt a, Pt b) => !(a == b);
        public bool Equals(Pt o) => this == o;
        public override bool Equals(object o) => o is Pt p && this == p;
        public override int GetHashCode() => X * 7919 + Y;
        public override string ToString() => $"({X},{Y})";

        /// <summary>1 for the four neighbours, more for anything further away.</summary>
        public int Manhattan(Pt o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
    }

    /// <summary>The four directions a rope can run, clockwise from up.</summary>
    public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }

    public static class Dirs
    {
        public static readonly Dir[] All = { Dir.Up, Dir.Right, Dir.Down, Dir.Left };

        public static Pt Step(this Dir d) => d switch
        {
            Dir.Up => new Pt(0, 1),
            Dir.Right => new Pt(1, 0),
            Dir.Down => new Pt(0, -1),
            _ => new Pt(-1, 0),
        };

        public static Dir Opposite(this Dir d) => (Dir)(((int)d + 2) % 4);
        public static Dir TurnLeft(this Dir d) => (Dir)(((int)d + 3) % 4);
        public static Dir TurnRight(this Dir d) => (Dir)(((int)d + 1) % 4);
        public static bool Horizontal(this Dir d) => d == Dir.Left || d == Dir.Right;

        /// <summary>The direction from <paramref name="from"/> to its neighbour <paramref name="to"/>.</summary>
        public static Dir Between(Pt from, Pt to)
        {
            var d = to - from;
            if (d.X == 1 && d.Y == 0) return Dir.Right;
            if (d.X == -1 && d.Y == 0) return Dir.Left;
            if (d.X == 0 && d.Y == 1) return Dir.Up;
            if (d.X == 0 && d.Y == -1) return Dir.Down;
            throw new ArgumentException($"{from} and {to} are not neighbours");
        }
    }
}
