namespace KnotLoose.Core
{
    /// <summary>
    /// The 24 launch knots (GDD: "Knot curriculum"). Japanese names are still to be checked by a native speaker with
    /// knot knowledge before release (PLAN.md, M7).
    /// </summary>
    public static class KnotCatalog
    {
        public readonly struct Knot
        {
            public readonly string Name, Japanese, Use;
            public Knot(string name, string japanese, string use) { Name = name; Japanese = japanese; Use = use; }
        }

        public static readonly Knot[] All =
        {
            new Knot("Overhand knot", "止め結び", "The simplest stopper; the base of many knots"),
            new Knot("Figure-eight knot", "8の字結び", "Stops a line running out of a block"),
            new Knot("Clove hitch", "巻き結び", "A quick hitch to a post or rail"),
            new Knot("Bowline", "もやい結び", "A fixed loop for mooring lines"),
            new Knot("Reef knot", "本結び", "Ties reef points on a sail"),
            new Knot("Cleat hitch", "クリート結び", "Makes a line fast to a cleat"),
            new Knot("Sheet bend", "一重つなぎ", "Joins two lines of different thickness"),
            new Knot("Double sheet bend", "二重つなぎ", "A more secure join for slippery line"),
            new Knot("Round turn and two half hitches", "ひと回し二結び", "Moors to a ring or post under load"),
            new Knot("Rolling hitch", "ローリングヒッチ", "Takes the strain off another line"),
            new Knot("Figure-eight loop", "8の字結び（ループ）", "A strong fixed loop at a line's end"),
            new Knot("Slipped reef knot", "引き解け本結び", "A reef knot that releases with one pull"),
            new Knot("Trucker's hitch", "南京結び", "Tensions a line to lash down cargo"),
            new Knot("Halyard hitch", "ハリヤードヒッチ", "Attaches a halyard to a sail"),
            new Knot("Constrictor knot", "コンストリクターノット", "A binding that grips hard"),
            new Knot("Alpine butterfly", "バタフライノット", "A loop in the middle of a line"),
            new Knot("Timber hitch", "ねじり結び", "Tows or hoists a spar"),
            new Knot("Bowline on a bight", "二重もやい結び", "Two fixed loops; a makeshift seat"),
            new Knot("Anchor bend", "いかり結び", "Makes a line fast to an anchor ring"),
            new Knot("Buntline hitch", "バントラインヒッチ", "A hitch that won't shake loose"),
            new Knot("Carrick bend", "キャリックベンド", "Joins heavy hawsers"),
            new Knot("Sheepshank", "縮め結び", "Shortens a line without cutting it"),
            new Knot("Ashley stopper knot", "アシュレイストッパーノット", "A bulky stopper for a large hole"),
            new Knot("Agemaki knot", "総角結び", "A traditional Japanese decorative knot"),
        };

        public static Knot Get(int index) => All[((index % All.Length) + All.Length) % All.Length];
    }
}
