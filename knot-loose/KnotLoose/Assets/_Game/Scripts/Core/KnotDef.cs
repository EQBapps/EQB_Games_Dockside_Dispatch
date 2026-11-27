using System;
using System.Collections.Generic;

namespace KnotLoose.Core
{
    /// <summary>What a hitch is tied round (GDD: "Tie-it mini-game", the object). Drawn under or over the rope.</summary>
    public enum KnotObject { None, Rail, Cleat }

    /// <summary>One rope of a knot, laid on the grid cell by cell (x right, y up), in the order it is tied.</summary>
    public class KnotStrand
    {
        public readonly int Color;
        public readonly List<Pt> Cells;
        public KnotStrand(int color, List<Pt> cells) { Color = color; Cells = cells; }
    }

    /// <summary>
    /// A crossing in a knot: where a later stretch of rope is laid across an earlier one (or across the object). The
    /// player chooses over or under at these in Tie-it; on the knot level they become crossings between rope pieces.
    /// </summary>
    public class KnotCrossing
    {
        public Pt Cell;
        /// <summary>The stretch laid first: its strand (-1 = the object) and cell index on that strand.</summary>
        public int FirstStrand, FirstIndex;
        /// <summary>The stretch laid across it.</summary>
        public int LaterStrand, LaterIndex;
        /// <summary>The later stretch goes over the earlier one.</summary>
        public bool LaterOver;
        public bool WithObject => FirstStrand < 0;
    }

    /// <summary>One step of the lesson and of Tie-it: the working end runs to a ring at cell <see cref="End"/> of the working strand.</summary>
    public class KnotStep
    {
        public readonly int End;
        public readonly string Text;
        public KnotStep(int end, string text) { End = end; Text = text; }
    }

    /// <summary>
    /// A knot, defined once (GDD: "Built from the same data"): its strands, the object it is tied round, every crossing
    /// with over or under, and the steps. The knot level's board and the Tie-it lesson both come from this.
    /// </summary>
    public class KnotDef
    {
        /// <summary>Index into <see cref="KnotCatalog"/>.</summary>
        public int Knot;
        /// <summary>Kamo's memory trick.</summary>
        public string Trick;
        public KnotObject Object;
        /// <summary>The object's cells, a straight line (empty for none).</summary>
        public List<Pt> ObjectCells = new List<Pt>();
        /// <summary>The ropes in the order they are laid. The last one holds the working end the player moves.</summary>
        public List<KnotStrand> Strands = new List<KnotStrand>();
        /// <summary>Cells of the working strand already laid when Tie-it starts (the standing part).</summary>
        public int TieFrom;
        /// <summary>Exactly four steps (the lesson's 4-step diagram); the last one ends at the working end.</summary>
        public List<KnotStep> Steps = new List<KnotStep>();
        /// <summary>Every crossing, in the order the rope is laid.</summary>
        public List<KnotCrossing> Crossings = new List<KnotCrossing>();
        /// <summary>The lesson drawing: smooth curves for the lesson and Tie-it (null: the grid version is used, rounded).</summary>
        public KnotCurves Curves;

        /// <summary>Adds the lesson drawing (see <see cref="KnotCurves.Parse"/>). <see cref="Validate"/> checks it matches.</summary>
        public KnotDef Draw(string objectLine, params string[] strands)
        {
            Curves = KnotCurves.Parse(objectLine, strands);
            return this;
        }

        public int WorkingStrand => Strands.Count - 1;
        public KnotStrand Working => Strands[Strands.Count - 1];
        public KnotCatalog.Knot Info => KnotCatalog.Get(Knot);

        /// <summary>The crossings the player meets in Tie-it, in order (those the working end makes after <see cref="TieFrom"/>).</summary>
        public IEnumerable<KnotCrossing> TieCrossings()
        {
            foreach (var x in Crossings)
                if (x.LaterStrand == WorkingStrand && x.LaterIndex >= TieFrom) yield return x;
        }

        /// <summary>The step a working-strand cell belongs to (0..3).</summary>
        public int StepOf(int index)
        {
            for (int i = 0; i < Steps.Count; i++) if (index <= Steps[i].End) return i;
            return Steps.Count - 1;
        }

        /// <summary>
        /// Builds a knot from paths written as a start cell and moves, e.g. "0,3: R5 ^ R1 U4 L4 | D6 | R2 U4 | U3".
        /// Moves are U, D, L, R with a count. In the working strand (the last), "^" marks where Tie-it picks the rope up and
        /// each "|" ends a step (the end of the path ends the last). <paramref name="overs"/> gives, for every crossing in
        /// laying order, whether the later stretch goes Over or Under ("O" / "U").
        /// </summary>
        public static KnotDef Parse(int knot, string trick, KnotObject obj, string objectPath, (int color, string path)[] strands,
                                    string overs, string[] steps)
        {
            var def = new KnotDef { Knot = knot, Trick = trick, Object = obj };
            if (obj != KnotObject.None) def.ObjectCells = Walk(objectPath, out _, out _);
            for (int s = 0; s < strands.Length; s++)
            {
                var cells = Walk(strands[s].path, out int tieFrom, out var ends);
                def.Strands.Add(new KnotStrand(strands[s].color, cells));
                if (s != strands.Length - 1) continue;
                def.TieFrom = tieFrom;
                ends.Add(cells.Count - 1);
                if (ends.Count != steps.Length) throw new ArgumentException($"knot {knot}: {ends.Count} step ends for {steps.Length} steps");
                for (int i = 0; i < steps.Length; i++) def.Steps.Add(new KnotStep(ends[i], steps[i]));
            }
            def.FindCrossings(overs);
            return def;
        }

        private static List<Pt> Walk(string path, out int tieFrom, out List<int> stepEnds)
        {
            tieFrom = 0;
            stepEnds = new List<int>();
            var parts = path.Split(':');
            var xy = parts[0].Split(',');
            var cur = new Pt(int.Parse(xy[0].Trim()), int.Parse(xy[1].Trim()));
            var cells = new List<Pt> { cur };
            foreach (var token in parts[1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (token == "^") { tieFrom = cells.Count - 1; continue; }
                if (token == "|") { stepEnds.Add(cells.Count - 1); continue; }
                var d = token[0] switch { 'U' => Dir.Up, 'D' => Dir.Down, 'L' => Dir.Left, 'R' => Dir.Right, _ => throw new ArgumentException($"bad move {token}") };
                int n = int.Parse(token.Substring(1));
                for (int i = 0; i < n; i++) { cur += d.Step(); cells.Add(cur); }
            }
            return cells;
        }

        /// <summary>Lays the object, then every strand in order, and records each crossing with its over / under.</summary>
        private void FindCrossings(string overs)
        {
            var laid = new Dictionary<Pt, (int strand, int index)>();
            for (int i = 0; i < ObjectCells.Count; i++) laid[ObjectCells[i]] = (-1, i);
            for (int s = 0; s < Strands.Count; s++)
            {
                var cells = Strands[s].Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    if (laid.TryGetValue(cells[i], out var first))
                    {
                        int k = Crossings.Count;
                        if (k >= overs.Length) throw new ArgumentException($"knot {Knot}: more crossings than over/under marks ({overs.Length})");
                        Crossings.Add(new KnotCrossing
                        {
                            Cell = cells[i], FirstStrand = first.strand, FirstIndex = first.index,
                            LaterStrand = s, LaterIndex = i, LaterOver = overs[k] == 'O',
                        });
                    }
                    else laid[cells[i]] = (s, i);
                }
            }
            if (Crossings.Count != overs.Length) throw new ArgumentException($"knot {Knot}: {Crossings.Count} crossings but {overs.Length} over/under marks");
        }

        public List<Pt> CellsOf(int strand) => strand < 0 ? ObjectCells : Strands[strand].Cells;

        /// <summary>Null when the knot obeys the drawing rules, otherwise what is wrong.</summary>
        public string Validate()
        {
            for (int s = -1; s < Strands.Count; s++)
            {
                var cells = CellsOf(s);
                for (int i = 1; i < cells.Count; i++)
                    if (cells[i].Manhattan(cells[i - 1]) != 1) return $"strand {s} jumps at {cells[i]}";
            }
            var count = new Dictionary<Pt, int>();
            for (int s = -1; s < Strands.Count; s++)
                foreach (var c in CellsOf(s)) count[c] = count.TryGetValue(c, out int n) ? n + 1 : 1;
            foreach (var kv in count)
                if (kv.Value > 2) return $"three stretches meet at {kv.Key}";
            foreach (var x in Crossings)
            {
                bool? a = Axis(x.FirstStrand, x.FirstIndex), b = Axis(x.LaterStrand, x.LaterIndex);
                if (a == null || b == null || a == b) return $"the crossing at {x.Cell} isn't straight and square";
            }
            if (Steps.Count != 4) return "a knot needs four steps (the lesson's 4-step diagram)";
            int prev = TieFrom;
            foreach (var st in Steps)
            {
                if (st.End <= prev) return "step ends must move forward along the working strand";
                prev = st.End;
            }
            if (TieFrom < 1) return "Tie-it must start with some standing part laid";
            return Curves?.Check(this);
        }

        /// <summary>True: the stretch runs straight across (left-right) at this cell; false: up-down; null: it turns or ends here.</summary>
        private bool? Axis(int strand, int i)
        {
            var cells = CellsOf(strand);
            if (strand < 0)
            {
                if (cells.Count < 2) return null;
                return cells[0].Y == cells[1].Y;
            }
            if (i == 0 || i == cells.Count - 1) return null;
            var a = Dirs.Between(cells[i - 1], cells[i]);
            var b = Dirs.Between(cells[i], cells[i + 1]);
            return a == b ? a.Horizontal() : (bool?)null;
        }
    }
}
