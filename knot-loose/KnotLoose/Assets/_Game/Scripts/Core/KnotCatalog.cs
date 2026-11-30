namespace KnotLoose.Core
{
    /// <summary>
    /// The 24 launch knots (GDD: "Knot curriculum"): English names and their use aboard. No Japanese script in the game
    /// (team decision, 30 Nov 2026): Japan is in the look only (ports, boats, the hanko stamp in the logo).
    /// </summary>
    public static class KnotCatalog
    {
        public readonly struct Knot
        {
            public readonly string Name, Use;
            public Knot(string name, string use) { Name = name; Use = use; }
        }

        public static readonly Knot[] All =
        {
            new Knot("Overhand knot", "The simplest stopper; the base of many knots"),
            new Knot("Figure-eight knot", "Stops a line running out of a block"),
            new Knot("Clove hitch", "A quick hitch to a post or rail"),
            new Knot("Bowline", "A fixed loop for mooring lines"),
            new Knot("Reef knot", "Ties reef points on a sail"),
            new Knot("Cleat hitch", "Makes a line fast to a cleat"),
            new Knot("Sheet bend", "Joins two lines of different thickness"),
            new Knot("Double sheet bend", "A more secure join for slippery line"),
            new Knot("Round turn and two half hitches", "Moors to a ring or post under load"),
            new Knot("Rolling hitch", "Takes the strain off another line"),
            new Knot("Figure-eight loop", "A strong fixed loop at a line's end"),
            new Knot("Slipped reef knot", "A reef knot that releases with one pull"),
            new Knot("Trucker's hitch", "Tensions a line to lash down cargo"),
            new Knot("Halyard hitch", "Attaches a halyard to a sail"),
            new Knot("Constrictor knot", "A binding that grips hard"),
            new Knot("Alpine butterfly", "A loop in the middle of a line"),
            new Knot("Timber hitch", "Tows or hoists a spar"),
            new Knot("Bowline on a bight", "Two fixed loops; a makeshift seat"),
            new Knot("Anchor bend", "Makes a line fast to an anchor ring"),
            new Knot("Buntline hitch", "A hitch that won't shake loose"),
            new Knot("Carrick bend", "Joins heavy hawsers"),
            new Knot("Sheepshank", "Shortens a line without cutting it"),
            new Knot("Ashley stopper knot", "A bulky stopper for a large hole"),
            new Knot("Agemaki knot", "A traditional Japanese decorative knot"),
        };

        public static Knot Get(int index) => All[((index % All.Length) + All.Length) % All.Length];
    }
}
