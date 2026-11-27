using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// A <see cref="KnotDef"/> in world units for the lesson and Tie-it: each strand as a <see cref="RopePath"/>, where every
    /// crossing falls on the two strands, where the step rings and Tie-it's start are, and the object's bar.
    /// Knots with a lesson drawing (<see cref="KnotDef.Curves"/>) use its smooth curves; the rest use the grid version,
    /// rounded off. The knot level always uses the grid.
    /// </summary>
    public class KnotGeometry
    {
        /// <summary>How far a rail is drawn past its ends.</summary>
        public const float RailOverhang = 1.4f;

        public readonly KnotDef Def;
        public readonly RopePath[] Paths;
        public readonly Rect Bounds;
        /// <summary>For each of the knot's crossings (same order as <see cref="KnotDef.Crossings"/>): the arc length on the
        /// earlier stretch (0 for the object) and on the later one, and where it is.</summary>
        public readonly (float first, float later, Vector2 at)[] Cross;

        private readonly float _tieStart;
        private readonly float[] _stepEnds;
        private readonly Vector2 _objA, _objB;

        public KnotGeometry(KnotDef def)
        {
            Def = def;
            int n = def.Strands.Count;
            Paths = new RopePath[n];
            Cross = new (float, float, Vector2)[def.Crossings.Count];
            _stepEnds = new float[def.Steps.Count];
            var curves = def.Curves;
            if (curves != null)
            {
                for (int s = 0; s < n; s++)
                {
                    var pts = new List<Vector2>();
                    foreach (var p in curves.Points[s]) pts.Add(new Vector2(p.X, p.Y));
                    Paths[s] = new RopePath(pts);
                }
                for (int k = 0; k < Cross.Length; k++)
                {
                    var x = curves.Crossings[k];
                    Cross[k] = (x.firstAt, x.laterAt, new Vector2(x.at.X, x.at.Y));
                }
                int w = n - 1;
                _tieStart = curves.DistAtControl(w, curves.TieFrom);
                for (int k = 0; k < _stepEnds.Length; k++)
                    _stepEnds[k] = k < curves.StepEnds.Count ? curves.DistAtControl(w, curves.StepEnds[k]) : Paths[w].Length;
                if (curves.HasObject)
                {
                    _objA = new Vector2(curves.ObjectA.X, curves.ObjectA.Y);
                    _objB = new Vector2(curves.ObjectB.X, curves.ObjectB.Y);
                }
            }
            else
            {
                var cellArc = new float[n][];
                for (int s = 0; s < n; s++)
                {
                    var cells = def.Strands[s].Cells;
                    var tipDir = Dirs.Between(cells[cells.Count - 2], cells[cells.Count - 1]);
                    var path = Paths[s] = new RopePath(cells.ToArray(), tipDir, 0f);
                    // Each cell's arc: the nearest point to its centre, searched forward only (a strand passes a crossing
                    // cell twice, so a plain nearest-point search could pick the wrong pass).
                    var arcs = cellArc[s] = new float[cells.Count];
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
                }
                for (int k = 0; k < Cross.Length; k++)
                {
                    var x = def.Crossings[k];
                    Cross[k] = (x.FirstStrand < 0 ? 0 : cellArc[x.FirstStrand][x.FirstIndex], cellArc[x.LaterStrand][x.LaterIndex], RopePath.Centre(x.Cell));
                }
                int w = n - 1;
                _tieStart = cellArc[w][def.TieFrom];
                for (int k = 0; k < _stepEnds.Length; k++)
                    _stepEnds[k] = k < def.Steps.Count - 1 ? cellArc[w][def.Steps[k].End] : Paths[w].Length;
                if (def.ObjectCells.Count > 1)
                {
                    _objA = RopePath.Centre(def.ObjectCells[0]);
                    _objB = RopePath.Centre(def.ObjectCells[def.ObjectCells.Count - 1]);
                }
            }

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var path in Paths)
                foreach (var p in path.Points) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            if (def.Object != KnotObject.None)
            {
                // The bar as drawn (a rail runs on past its ends), so a lesson card always holds all of it.
                var (a, b) = ObjectEnds(def.Object == KnotObject.Rail ? RailOverhang : 0f);
                min = Vector2.Min(min, Vector2.Min(a, b));
                max = Vector2.Max(max, Vector2.Max(a, b));
            }
            Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public int Working => Def.WorkingStrand;
        public RopePath WorkingPath => Paths[Def.WorkingStrand];
        public float WorkingLength => WorkingPath.Length;

        /// <summary>Arc length on the working strand where Tie-it starts.</summary>
        public float TieStart => _tieStart;

        /// <summary>Arc length on the working strand where step <paramref name="k"/> ends (its ring).</summary>
        public float StepEnd(int k) => k >= _stepEnds.Length - 1 ? WorkingLength : _stepEnds[Mathf.Max(0, k)];

        /// <summary>Arc length where step <paramref name="k"/> starts.</summary>
        public float StepStart(int k) => k <= 0 ? TieStart : StepEnd(k - 1);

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
            for (int k = 0; k < Cross.Length; k++)
            {
                var x = Def.Crossings[k];
                if (x.LaterStrand == Working && Cross[k].later >= TieStart - 0.01f) list.Add((x, Cross[k].later));
            }
            return list;
        }

        /// <summary>The object's two end points (the bar or rail), <paramref name="extend"/> past its ends.</summary>
        public (Vector2 a, Vector2 b) ObjectEnds(float extend)
        {
            var d = (_objB - _objA).normalized;
            return (_objA - d * extend, _objB + d * extend);
        }
    }
}
