using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Rope styles and Kamo's outfits (GDD: "Economy", "Kamo"). A rope style is a palette for the six rope colours (each
    /// colour keeps its own twist pattern, so colour is never the only cue). Each port's 6 knots, once all learned, unlock
    /// that port's rope style and an outfit; most can also be bought with coins in the shop, and the Captain's rope style
    /// comes only in the starter bundle.
    /// </summary>
    public static class Cosmetics
    {
        public class Item
        {
            public string Id, Name;
            /// <summary>Coins to buy it in the shop (0: not for sale).</summary>
            public int Price;
            /// <summary>The port whose 6 knots unlock it (-1: none).</summary>
            public int PortReward = -1;
            public bool StarterOnly;
            public Color[] Colors;   // rope styles only
        }

        private static Color[] P(params string[] hex)
        {
            var c = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++) c[i] = Art.Hex(hex[i]);
            return c;
        }

        // Palettes in the colour order the game uses: red, yellow, cream, blue, green, indigo.
        public static readonly Item[] RopeStyles =
        {
            new Item { Id = "classic", Name = "Harbour Classic", Colors = P("F0504A", "FFC93C", "FFF3D6", "2F9BE0", "2DB37A", "4B4FC9") },
            new Item { Id = "sunset", Name = "Seto Sunset", PortReward = 0, Price = 300, Colors = P("F26B5B", "FFB238", "FFE2C2", "2AA7B8", "7DB343", "8A4FB0") },
            new Item { Id = "lantern", Name = "Lantern Night", PortReward = 1, Price = 450, Colors = P("E2384D", "FF9A2E", "FFF0C9", "3A6FD8", "1FA88A", "6B4BC9") },
            new Item { Id = "kujira", Name = "Kujira Blue", PortReward = 2, Price = 600, Colors = P("FF6F61", "F5C26B", "EAF6F6", "1E88E5", "43A047", "3949AB") },
            new Item { Id = "hoshi", Name = "Hoshi Stars", PortReward = 3, Price = 800, Colors = P("FF5C8A", "FFD23F", "F3F0FF", "4FC3F7", "3DDC97", "7E57C2") },
            new Item { Id = "pastel", Name = "Sea Glass", Price = 400, Colors = P("F28B82", "FDD663", "FFF8E1", "81C7F5", "81D4A8", "9FA8F0") },
            new Item { Id = "captain", Name = "Captain's Brass", StarterOnly = true, Colors = P("C8102E", "E0B33A", "F4E9D0", "1F4E9C", "2E8B57", "4B5A8C") },
        };

        public static readonly Item[] Outfits =
        {
            new Item { Id = "sailor", Name = "Deckhand" },
            new Item { Id = "raincoat", Name = "Raincoat", PortReward = 0, Price = 500 },
            new Item { Id = "yukata", Name = "Festival yukata", PortReward = 1, Price = 750 },
            new Item { Id = "captain", Name = "Captain's coat", PortReward = 2, Price = 1000 },
        };

        private const string OwnedKey = "kl.cos.owned.", RopeKey = "kl.cos.rope", OutfitKey = "kl.cos.outfit", PortDoneKey = "kl.cos.port.";

        public static bool Owned(Item item) => item.Id == "classic" || item.Id == "sailor" || PlayerPrefs.GetInt(OwnedKey + item.Id, 0) == 1;

        public static void Give(Item item)
        {
            PlayerPrefs.SetInt(OwnedKey + item.Id, 1);
            PlayerPrefs.Save();
        }

        public static Item Rope
        {
            get
            {
                string id = PlayerPrefs.GetString(RopeKey, "classic");
                foreach (var r in RopeStyles) if (r.Id == id && Owned(r)) return r;
                return RopeStyles[0];
            }
            set { PlayerPrefs.SetString(RopeKey, value.Id); PlayerPrefs.Save(); }
        }

        public static Item Outfit
        {
            get
            {
                string id = PlayerPrefs.GetString(OutfitKey, "sailor");
                foreach (var o in Outfits) if (o.Id == id && Owned(o)) return o;
                return Outfits[0];
            }
            set { PlayerPrefs.SetString(OutfitKey, value.Id); PlayerPrefs.Save(); }
        }

        /// <summary>The rope colours in use (the chosen style's palette).</summary>
        public static Color[] RopeColors => Rope.Colors;

        /// <summary>
        /// The resource to load for a UI image: Kamo's pictures ("kamo_happy", "kamo_thinking") in the outfit he is wearing,
        /// when that picture exists; anything else as named.
        /// </summary>
        public static string Resolve(string kind)
        {
            if (!kind.StartsWith("kamo_")) return kind;
            var outfit = Outfit;
            if (outfit.Id == "sailor") return kind;
            string dressed = kind + "_" + outfit.Id;
            return Resources.Load<Texture2D>("UI/" + dressed) != null ? dressed : kind;
        }

        /// <summary>
        /// Checks whether all 6 knots of a port are learned, and if this is the first time, gives that port's rewards.
        /// Returns what was given (empty if nothing new).
        /// </summary>
        public static List<Item> GrantPortRewards(int port)
        {
            var given = new List<Item>();
            if (PlayerPrefs.GetInt(PortDoneKey + port, 0) == 1) return given;
            for (int i = 0; i < 6; i++) if (!SaveData.KnotLearned(port * 6 + i)) return given;
            PlayerPrefs.SetInt(PortDoneKey + port, 1);
            foreach (var r in RopeStyles) if (r.PortReward == port && !Owned(r)) { Give(r); given.Add(r); }
            foreach (var o in Outfits) if (o.PortReward == port && !Owned(o)) { Give(o); given.Add(o); }
            PlayerPrefs.Save();
            Analytics.Event("port_complete", ("port", Curriculum.Ports[port]));
            return given;
        }
    }
}
