using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// A <see cref="KnotDef"/> in world units (1 = one grid cell): each strand as a smooth <see cref="RopePath"/>, the
    /// arc length of every cell along it, and where the crossings, step rings and Tie-it start fall.
    /// </summary>
    public class KnotGeometry
    {
        public readonly KnotDef Def;
        public readonly RopePath[] Paths;
        /// <summary>Arc length of each cell's centre along its strand.</summary>
        public readonly float[][] CellArc;
        public readonly Rect Bounds;

        public KnotGeometry(KnotDef def)
        {
            Def = def;
            int n = def.Strands.Count;
            Paths = new RopePath[n];
            CellArc = new float[n][];
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (int s = 0; s < n; s++)
            {
                var cells = def.Strands[s].Cells;
                var tipDir = Dirs.Between(cells[cells.Count - 2], cells[cells.Count - 1]);
                var path = Paths[s] = new RopePath(cells.ToArray(), tipDir, 0f);
                // Each cell's arc: the nearest point to its centre, searched forward only (a strand passes a crossing
                // cell twice, so a plain nearest-point search could pick the wrong pass).
                var arcs = CellArc[s] = new float[cells.Count];
                int j = 0;
                for (int i = 0; i < cells.Count; i++)
                {
                    var c = RopePath.Centre(cells[i]);
                    int best = j;
                    float bestD = float.MaxValue;
                    for (int k = j; k < path.Points.Count && k < j + 40; k++)
                    {
                        float d = (path.Points[k] - c).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = k; }
                    }
                    arcs[i] = path.Arc[best];
                    j = best;
                }
                foreach (var p in path.Points) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            }
            foreach (var c in def.ObjectCells)
            {
                var p = RopePath.Centre(c);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public int Working => Def.WorkingStrand;
        public RopePath WorkingPath => Paths[Def.WorkingStrand];
        public float WorkingLength => WorkingPath.Length;

        /// <summary>Arc length on the working strand where Tie-it starts.</summary>
        public float TieStart => CellArc[Working][Def.TieFrom];

        /// <summary>Arc length on the working strand where step <paramref name="k"/> ends (its ring).</summary>
        public float StepEnd(int k) => k >= Def.Steps.Count - 1 ? WorkingLength : CellArc[Working][Def.Steps[k].End];

        /// <summary>Arc length where step <paramref name="k"/> starts.</summary>
        public float StepStart(int k) => k <= 0 ? TieStart : StepEnd(k - 1);

        public float ArcOf(int strand, int index) => CellArc[strand][index];

        /// <summary>The direction a strand runs at an arc length.</summary>
        public Vector2 Tangent(int strand, float arc)
        {
            var p = Paths[strand];
            var d = p.At(Mathf.Min(arc + 0.06f, p.Length)) - p.At(Mathf.Max(0, arc - 0.06f));
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.right;
        }

        /// <summary>The crossings the player meets in Tie-it, in order, with the arc length on the working strand.</summary>
        public List<(KnotCrossing crossing, float arc)> TieCrossings()
        {
            var list = new List<(KnotCrossing, float)>();
            foreach (var x in Def.TieCrossings()) list.Add((x, ArcOf(Working, x.LaterIndex)));
            return list;
        }

        /// <summary>The object's two end points (the bar or rail), slightly past its end cells.</summary>
        public (Vector2 a, Vector2 b) ObjectEnds(float extend)
        {
            var cells = Def.ObjectCells;
            var a = RopePath.Centre(cells[0]);
            var b = RopePath.Centre(cells[cells.Count - 1]);
            var d = (b - a).normalized;
            return (a - d * extend, b + d * extend);
        }
    }
}
