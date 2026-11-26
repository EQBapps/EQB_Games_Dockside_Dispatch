using System.Collections.Generic;

namespace KnotLoose.Core
{
    /// <summary>
    /// The knot definitions (GDD: "Knot curriculum"). Chapter 1, Seto Harbour, for Prototype B: overhand knot, figure-eight
    /// knot, clove hitch, bowline, reef knot and cleat hitch. Each is a flat knot diagram on the grid: straight, square
    /// crossings with the real over / under order. A sailing instructor checks every lesson before release (PLAN.md, M5).
    /// <para>Rope colours: 0 red (the working rope), 3 blue (the second rope of a bend).</para>
    /// </summary>
    public static class KnotLibrary
    {
        private static Dictionary<int, KnotDef> _knots;

        /// <summary>The knot's definition, or null if it hasn't been drawn yet (its level is then an ordinary level).</summary>
        public static KnotDef Get(int knot)
        {
            if (_knots == null) Build();
            return _knots.TryGetValue(knot, out var def) ? def : null;
        }

        public static IEnumerable<KnotDef> All
        {
            get
            {
                if (_knots == null) Build();
                return _knots.Values;
            }
        }

        private static void Build()
        {
            _knots = new Dictionary<int, KnotDef>();
            void Add(KnotDef d) => _knots[d.Knot] = d;

            // 1. Overhand knot: a loop with the end passed through it. Three crossings, alternating over and under.
            Add(KnotDef.Parse(0, "Make a loop and poke the end through it. Nearly every stopper starts here.",
                KnotObject.None, null,
                new[] { (0, "0,3: R5 ^ R1 U4 L4 | D6 | R2 U4 | U3") },
                "UOU",
                new[]
                {
                    "Bring the end up and round to make a loop.",
                    "Down, passing under the standing part.",
                    "Round and up, over the standing part...",
                    "...and out under the top of the loop.",
                }));

            // 2. Figure-eight knot: a loop, round the back of the standing part, then through the loop. Four crossings.
            Add(KnotDef.Parse(1, "Loop over, round the back, then through the loop: you've drawn an 8.",
                KnotObject.None, null,
                new[] { (0, "2,0: U8 ^ R4 D2 L6 | D3 R4 | U4 | U2") },
                "OUOU",
                new[]
                {
                    "Across and back over the standing part, making a loop.",
                    "Round behind the standing part.",
                    "Up, over the near side of the loop...",
                    "...and out under its far side.",
                }));

            // 3. Clove hitch on a rail: round the rail, back over itself to make an X, round again the same way, and the
            //    end tucked under the X.
            Add(KnotDef.Parse(2, "Over and round, cross it over; over and round, tuck it under the cross.",
                KnotObject.Rail, "0,5: R8",
                new[] { (0, "4,10: D2 ^ D6 R2 U5 | L6 | D5 R2 | U8") },
                "OUOOUU",
                new[]
                {
                    "Down over the rail, round and up behind it.",
                    "Across, over the standing part: that's the X.",
                    "Down over the rail again and round behind it.",
                    "Up under the X. Pull both ends.",
                }));

            // 4. Bowline: the small loop (working side on top), the big loop, then the rabbit comes up out of the hole,
            //    round the back of the tree and back down the hole. Drawn with room along the working end for the knot
            //    level's cuts: tighter, every cut deadlocks.
            Add(KnotDef.Parse(3, "Up comes the rabbit out of the hole, round the back of the tree, and back down the hole.",
                KnotObject.None, null,
                new[] { (0, "4,10: D2 ^ D6 R4 U5 L8 | D7 R7 U9 | L6 | D4 R4 D4") },
                "OUOUOOU",
                new[]
                {
                    "Make a small loop, the working side crossing on top.",
                    "Round to make the big loop, then up through the small one.",
                    "Round behind the standing part: the tree.",
                    "Back down through the small loop.",
                }));

            // 5. Reef knot: two ropes. Red lies as a bend; blue's end goes over the bend, under a leg, over both legs, under
            //    the top leg and out over the bend, so each rope's two parts pass the other's bend on the same side.
            Add(KnotDef.Parse(4, "Right over left, then left over right: it lies flat and neat.",
                KnotObject.None, null,
                new[] { (3, "0,7: R6 D4 L6"), (0, "8,4: L1 ^ L3 D2 | L2 U6 | R2 D2 | R4") },
                "OUOOUO",
                new[]
                {
                    "Over the blue bend, then under its lower leg.",
                    "Round and up, over both blue legs.",
                    "Back down under the top leg.",
                    "Out over the blue bend: both red ends lie side by side.",
                }));

            // 6. Cleat hitch: round the far horn, a figure 8 over the top, and a flipped loop over the horn to lock it.
            Add(KnotDef.Parse(5, "Round the far horn, an 8 across the top, then flip a loop to lock it.",
                KnotObject.Cleat, "0,5: R8",
                new[] { (0, "0,1: R6 ^ R2 U7 | L2 D5 L6 U5 | R2 D6 R2 | U5 R3") },
                "UOUOOOOU",
                new[]
                {
                    "Round the far horn, passing under it.",
                    "Over the top and round under the other horn.",
                    "Over the top again, across the first pass: a figure 8.",
                    "Flip a loop over the horn, the end tucked under.",
                }));
        }
    }
}
