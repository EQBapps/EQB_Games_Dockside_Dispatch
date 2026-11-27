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
                }).Draw(null,
                "0.3,3 3,3.1 ^ 5.2,3.4 6.4,4.8 6,7.2 4.2,8 2.6,7.2 | 2.2,5 2.3,2.4 3,1.2 | 4,1.6 4.2,3 4.2,5.5 | 4.1,7.6 4,9"));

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
                }).Draw(null,
                // The classic picture: the tree (standing part) from the top, the hole below it, the big loop under that;
                // the rabbit comes up through the hole, round behind the tree and back down into the big loop.
                "5,11.3 5,10.4 ^ 5,8.8 5,7 5,5.6 5.6,4.6 7.2,4.5 8.4,4.9 8.7,6.6 8.2,7.6 7.2,7.8 5,7.8 2.8,7.8 1.4,7.6 | " +
                "1,5.5 1.1,2.2 2.2,1 5,0.7 6.8,1.1 7.2,2.5 7.2,4.5 7.2,6.5 7.2,8.8 6.6,9.6 | 5,9.7 3.4,9.6 2.8,8.8 | " +
                "2.8,7 3.3,6.4 5,6.3 5.8,5.7 5.8,4.5 5.8,2.6"));

            // 7. Sheet bend (port 2, Lantern Bay): blue holds a bight; red goes through it, round the back of both legs and
            //    tucks under itself, both tails ending on the same side. Drawn as the bowline with its big loop cut (the two
            //    are the same knot), seen from the other side so the tuck reads "under itself" as the tying guides say.
            Add(KnotDef.Parse(6, "Through the bight, round the back of both legs, and tuck it under itself.",
                KnotObject.None, null,
                new[] { (3, "7,0: U9 L6 D4 R4 D4"), (0, "4,10: D2 ^ D6 | R4 U5 | L8 | D2") },
                "UOUUOUO",
                new[]
                {
                    "Down through the blue bight, over its leg.",
                    "Round the back: under both blue legs.",
                    "Back across: over blue, under yourself, over blue.",
                    "Out beside the blue tail, on the same side.",
                }).Draw(null,
                // The lesson drawing: blue's bight standing up, legs down; red comes down through it, round the back of
                // both legs and back across, under itself.
                "6.5,0.3 6.5,4.8 6.4,8.2 5,9.2 3.6,8.2 3.5,4.6 3.5,0.3",
                "5,11.2 5,10.2 ^ 5,8.2 5,6.5 4.3,5.6 3.5,5 2.6,4.3 | 2.4,3.4 3.5,3 5,2.7 6.5,3 7.8,3.6 8.2,5 | 7.7,6.2 6.5,6.5 5,6.5 3.5,6.5 2.2,6.5 | 1.6,5.5 1.5,3 1.6,1"));

            // 8. Double sheet bend: the sheet bend with a second turn round the back of both legs and a second tuck under
            //    itself, beside the first.
            Add(KnotDef.Parse(7, "A sheet bend with one more turn: round twice, tuck twice.",
                KnotObject.None, null,
                new[] { (3, "5,0: U9 L3 D3 R2 D6"), (0, "3,10: D2 ^ D5 | R3 U5 L6 | D6 R7 | U5 L6") },
                "UOUUOUOUUOOUO",
                new[]
                {
                    "Down through the blue bight, over its leg.",
                    "Round the back of both legs and back across, under yourself.",
                    "Down and round the back of both legs again.",
                    "Back across, under yourself again, beside the first turn.",
                }).Draw(null,
                "6.5,0.2 6.5,5 6.4,8.6 5,9.6 3.6,8.6 3.5,5 3.5,0.2",
                "5,11.6 5,10.6 ^ 5,8.6 5,6.6 5,5.6 4.4,4.7 3.5,4.3 2.7,3.8 | 2.5,3.1 3.5,2.9 5,2.8 6.5,2.9 7.7,3.2 8.2,4.5 " +
                "8.1,6.2 7.6,7.2 6.5,7.4 5,7.4 3.5,7.4 2.2,7.4 | 1.3,6.8 1.2,4 1.4,2.2 2.4,1.8 3.5,1.8 5,1.8 6.5,1.8 8,1.8 " +
                "9.1,2.5 | 9.3,4.5 9.2,5.7 8.6,6.2 7.6,6.3 6.5,6.3 5,6.3 3.5,6.3 2.6,6.1 2.1,5.4"));

            // 9. Round turn and two half hitches on a rail: the standing part comes up from the load, two turns round the
            //    rail take the strain, and two half hitches round the standing part (a clove hitch on it) lock the end.
            Add(KnotDef.Parse(8, "Two turns take the load; two hitches lock it.",
                KnotObject.Rail, "0,9: R7",
                new[] { (0, "2,0: U8 ^ U2 R1 D2 | R1 U2 R1 D7 | L4 D2 R2 U6 | L2 D2 R3") },
                "OUOUOUOOUU",
                new[]
                {
                    "Up over the rail and round behind it.",
                    "Round once more, then down: that's the round turn.",
                    "Over the standing part, round behind it and up over itself: one half hitch.",
                    "The same way again, tucked under: two half hitches.",
                }).Draw("0.2,9 7,9",
                "2.4,0.2 2.4,2.5 2.4,4.5 2.4,6.4 2.4,7.6 ^ 2.4,9 2.5,10.1 3,10.6 3.6,10.2 3.75,9 3.85,8.2 | 4.3,7.9 4.8,8.2 " +
                "4.95,9 5.1,10.1 5.6,10.6 6.2,10.2 6.35,9 6.4,7 6.3,4.6 5.9,3.7 | 5,3.45 3.8,3.45 2.6,3.45 1.2,3.3 0.8,2.5 " +
                "1.2,1.7 2.6,1.6 3.4,1.7 3.85,2.4 3.85,3.6 3.85,5.4 3.8,6.4 | 3.3,7 2.6,7.05 1.3,7 0.9,6.3 1.2,5.6 2.6,5.5 " +
                "3.85,5.5 5,5.5"));

            // 10. Rolling hitch on a rail: two turns that each cross the standing part, then finished like a clove hitch,
            //     tucked under the last crossing. It grips along the rail.
            Add(KnotDef.Parse(9, "Two turns across, then tuck it like a clove hitch. It grips and won't slide.",
                KnotObject.Rail, "-1,4: R9",
                new[] { (0, "4,10: D1 ^ D8 R2 U6 | L3 D7 | R4 U8 L7 | D6 R2 U7") },
                "OUOOUOOUU",
                new[]
                {
                    "Down over the rail and round behind it.",
                    "Across the standing part and down over the rail.",
                    "Round behind and across the standing part again.",
                    "Down the far side, round, and up under that crossing.",
                }).Draw("-0.8,4 8.8,4",
                "4,10.6 4,9.6 ^ 4,7.8 4,5.5 4,2.5 4.4,1.4 5.2,1.2 6,1.6 6.2,2.6 6.2,5.5 6.1,6.8 | 5.4,7.4 4,7.4 3.2,7.1 3,6 " +
                "3,4 3,1.5 | 3.4,0.5 4.6,0.3 6.5,0.4 7.4,0.9 7.6,2.2 7.6,5.5 7.4,7.8 6.4,8.4 4,8.4 2,8.4 0.6,8 | 0.2,6.6 " +
                "0.2,4 0.3,2.4 1,1.6 1.8,2 2,3.2 2,5.5 2,7.4 2,8.6 2,9.6"));

            // 11. Figure-eight loop, tied by following through: a loose figure-eight, the end round to make the loop, then
            //     back along the eight beside itself, every crossing doubled. Its lesson curve is the eight drawn by hand
            //     and the retrace as a parallel offset of it (Tools: scratch generator), so the two lanes never cut.
            Add(KnotDef.Parse(10, "Tie an eight, then let the end follow it home, side by side.",
                KnotObject.None, null,
                new[] { (0, "3,0: U5 R3 D1 L6 D3 R5 U6 ^ R1 U2 L4 D1 R2 | D6 L3 U1 R6 | U3 L5 | D6") },
                "OUOUUOUOUUOOUUOO",
                new[]
                {
                    "With a loose eight tied, bring the end up and round: that's the loop.",
                    "Back into the eight beside the rope, following every over and under.",
                    "Up the far side and back across the top, still alongside.",
                    "Down beside the standing part. Every part is now doubled.",
                }).Draw(null,
                "3.30,-1.80 3.30,1.50 3.30,4.50 3.38,7.50 3.45,9.90 4.05,12.15 5.70,13.35 7.50,13.50 9.30,12.90 " +
                "10.05,11.10 9.30,9.45 7.05,8.62 3.30,8.10 1.35,7.50 0.30,5.85 0.75,3.90 2.40,3.00 4.65,3.30 6.30,4.65 " +
                "6.75,6.90 6.75,9.90 6.75,12.60 6.82,14.40 6.90,15.90 ^ 7.00,17.00 7.80,18.40 7.40,19.70 6.10,20.10 " +
                "4.90,19.40 4.60,18.10 5.20,17.10 6.00,16.50 6.28,15.93 | 6.24,15.17 6.20,14.31 6.16,13.48 6.13,12.61 " +
                "6.12,11.71 6.13,10.92 6.13,10.10 6.14,9.25 6.16,8.36 6.16,7.51 6.10,6.58 6.02,5.77 5.76,4.96 5.20,4.34 " +
                "4.53,3.92 3.74,3.67 3.00,3.59 2.17,3.69 1.50,4.02 1.03,4.73 0.89,5.56 1.13,6.32 1.64,6.94 2.31,7.27 " +
                "3.22,7.45 4.09,7.60 4.93,7.70 5.82,7.80 6.68,7.92 7.61,8.12 8.38,8.32 9.24,8.67 9.96,9.23 | 10.43,9.97 " +
                "10.65,10.77 10.62,11.62 10.34,12.47 9.85,13.22 9.12,13.75 8.31,14.00 7.44,14.13 6.55,14.16 5.78,14.03 " +
                "5.04,13.74 4.31,13.29 3.64,12.65 | 3.27,11.97 3.05,11.24 2.89,10.33 2.78,9.45 2.76,8.58 2.76,7.70 " +
                "2.74,6.92 2.71,6.05 2.69,5.17 2.68,4.29 2.67,3.44 2.68,2.59 2.68,1.72 2.68,0.75 2.68,-0.07 2.68,-0.85 " +
                "2.68,-1.80"));

            // 12. Slipped reef knot: the reef knot with its last tuck made as a loop, so one pull on the tail undoes it.
            Add(KnotDef.Parse(11, "Tie a reef, but finish with a loop: one tug on the tail and it falls apart.",
                KnotObject.None, null,
                new[] { (3, "0,8: R6 D5 L6"), (0, "8,4: L1 ^ L4 D2 | L2 U7 | R2 D3 R4 | U1 L3 U3") },
                "OUOOUOOU",
                new[]
                {
                    "Over the blue bend, then under its lower leg.",
                    "Round and up, over both blue legs.",
                    "Back down under the top leg and out over the bend.",
                    "Fold it back as a loop: over the bend and up under the top leg. Pull the tail to release.",
                }).Draw(null,
                "0.2,8 3,8.1 5.3,8 6.4,7.3 6.8,5.5 6.4,3.7 5.3,3 3,2.9 0.2,3",
                "9.4,4.4 8.4,4.4 ^ 7,4.4 5,4.4 3.6,4.2 3.1,3.3 2.9,2.2 | 2.3,1.5 1.4,1.7 1,3 1,5.5 1,8 1.2,9.3 | 2.2,9.7 " +
                "3,9.1 3.2,8 3.3,6.6 4,5.9 5.5,5.8 7,5.8 8.2,6.1 | 8.4,6.8 7.6,7.2 6,7.15 4.9,7.15 4.4,7.7 4.3,8.6 4.3,9.8"));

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
