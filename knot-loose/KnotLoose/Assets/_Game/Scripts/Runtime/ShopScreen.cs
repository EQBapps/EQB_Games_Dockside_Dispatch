using System;
using System.Collections.Generic;
using KnotLoose.Core;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnotLoose
{
    /// <summary>
    /// The shop (GDD: "Shop"), in four tabs:
    /// <list type="bullet">
    /// <item>Deals: No ads (Premium; on TV it unlocks every level), the starter bundle, three coin packs, Restore purchases.</item>
    /// <item>Boosters: Peek, Mend and Snip for coins.</item>
    /// <item>Ropes: rope styles, chosen, bought with coins, or unlocked by learning a port's knots.</item>
    /// <item>Kamo: his outfits, the same way.</item>
    /// </list>
    /// Prices for real money come from the store, in the player's currency.
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        private enum Tab { Deals, Boosters, Ropes, Kamo }

        private KnotStage _stage;
        private Action _onBack;
        private Tab _tab;
        private RectTransform _header, _back, _coins;
        private TMP_Text _coinsText;
        private readonly RectTransform[] _tabs = new RectTransform[4];
        private readonly List<RectTransform> _cards = new List<RectTransform>();

        public static ShopScreen Open(Camera cam, Action onBack)
        {
            var stage = KnotStage.Create("Shop", cam);
            var screen = stage.gameObject.AddComponent<ShopScreen>();
            screen._stage = stage;
            screen._onBack = onBack;
            screen.Build();
            return screen;
        }

        private void Build()
        {
            var safe = _stage.Safe;
            var head = Ui.InkPanel("Header", safe, Art.Panel);
            _header = Ui.RootOf(head);
            Ui.Text("Title", head.transform, "SHOP", 60, Art.Red);

            var back = Ui.InkButton("Back", safe, Art.Panel, () => { Close(); _onBack?.Invoke(); });
            _back = (RectTransform)back.transform;
            Ui.Text("Label", _back.Find("Fill"), "Back", 40, Art.Ink);

            var coins = Ui.InkPanel("Coins", safe, Art.Panel);
            _coins = Ui.RootOf(coins);
            var ci = Ui.Icon("icon_coin", coins.transform, Art.Gold, 60);
            ((RectTransform)ci.transform).anchorMin = ((RectTransform)ci.transform).anchorMax = new Vector2(0, 0.5f);
            ((RectTransform)ci.transform).anchoredPosition = new Vector2(48, 0);
            _coinsText = Ui.Text("Count", coins.transform, "", 42, Art.Ink, TextAnchor.MiddleRight);
            var ct = (RectTransform)_coinsText.transform;
            ct.anchorMin = Vector2.zero; ct.anchorMax = Vector2.one; ct.offsetMin = new Vector2(84, 0); ct.offsetMax = new Vector2(-22, 0);

            string[] names = { "Deals", "Boosters", "Ropes", "Kamo" };
            for (int i = 0; i < 4; i++)
            {
                var t = (Tab)i;
                var b = Ui.InkButton("Tab" + i, safe, Art.Panel, () => Show(t));
                _tabs[i] = (RectTransform)b.transform;
                Ui.Text("Label", _tabs[i].Find("Fill"), names[i], 34, Art.Ink);
            }
            Premium.Changed += Refresh;
            _stage.LayoutChanged += Layout;
            Show(Tab.Deals);
            // A remote starts on the first tab, and its focus never gets lost (the cards are rebuilt per tab).
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_tabs[0].gameObject);
            FocusKeeper.Add(gameObject, safe, () => _tabs[(int)_tab] ? _tabs[(int)_tab].gameObject : null, () => CardView.Current != null);
            Analytics.Event("shop_open");
        }

        private void OnDestroy() => Premium.Changed -= Refresh;

        private void Refresh() { if (this) Show(_tab); }

        private void Show(Tab tab)
        {
            _tab = tab;
            for (int i = 0; i < 4; i++)
            {
                var fill = _tabs[i].Find("Fill");
                fill.GetComponent<Image>().color = i == (int)tab ? Art.Blue : Art.Panel;
                fill.Find("Label").GetComponent<TMP_Text>().color = i == (int)tab ? Color.white : Art.Ink;
            }
            foreach (var c in _cards) if (c) Destroy(c.gameObject);
            _cards.Clear();
            _coinsText.text = SaveData.Coins.ToString("N0");
            switch (tab)
            {
                case Tab.Deals: BuildDeals(); break;
                case Tab.Boosters: BuildBoosters(); break;
                case Tab.Ropes: foreach (var r in Cosmetics.RopeStyles) CosmeticCard(r, true); break;
                case Tab.Kamo: foreach (var o in Cosmetics.Outfits) CosmeticCard(o, false); break;
            }
            Layout();
        }

        // ----- cards -----

        /// <summary>A card: title, a line of text, an optional picture area, and one action button at the bottom.</summary>
        private RectTransform Card(string title, string text, string button, Color buttonColor, Action onClick, bool enabled = true)
        {
            var fill = Ui.InkPanel("Card", _stage.Safe, Art.Panel);
            var root = Ui.RootOf(fill);
            // Left-aligned like the rest of the game's cards: a heading, then the description in body text.
            var t = Ui.Text("Title", fill.transform, title, TypeScale.Heading, Art.Ink, TextAnchor.UpperLeft);
            Stretch(t, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -76), new Vector2(-20, -20));
            var d = Ui.Text("Text", fill.transform, text, TypeScale.Caption, Art.SubText, TextAnchor.UpperLeft, false);
            d.fontSizeMin = 22;
            d.lineSpacing = 6;
            Stretch(d, new Vector2(0, 0), new Vector2(1, 1), new Vector2(26, 112), new Vector2(-20, -80));
            var b = Ui.InkButton("Action", fill.transform, enabled ? buttonColor : Art.Track, () => { if (enabled) onClick?.Invoke(); else Sfx.Play("blocked", 0.4f); });
            var br = (RectTransform)b.transform;
            br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 0); br.pivot = new Vector2(0.5f, 0);
            br.offsetMin = new Vector2(22, 18); br.offsetMax = new Vector2(-22, 100);
            bool light = buttonColor == Art.Panel || buttonColor == Art.Gold || !enabled;
            Ui.Text("Label", br.Find("Fill"), button, TypeScale.Body, light ? Art.Ink : Color.white);
            _cards.Add(root);
            return root;
        }

        private static void Stretch(Component c, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private void BuildDeals()
        {
            bool tv = ScreenInfo.IsTv;
            string what = tv ? "Unlocks every level on your TV, and removes the ads between levels on your phone too."
                             : "Removes the ads between levels, for good. Videos for rewards stay optional.";
            Card("No ads", what, Premium.Owned ? "Owned" : Premium.Price ?? "Buy", Art.Red, () =>
                Premium.Buy((ok, msg) => { if (msg != null) Ui.Toast(_stage.Safe, msg); if (ok) Ui.Toast(_stage.Safe, "Thank you! No more ads between levels."); Refresh(); }),
                !Premium.Owned);
            Card("Starter bundle", $"{Premium.StarterCoins} coins, {Premium.StarterBoosters} of each booster and the Captain's Brass rope style. Once per account.",
                Premium.StarterOwned ? "Owned" : Premium.StarterPrice ?? "Buy", Art.Blue, () =>
                    Premium.BuyStarter((ok, msg) => { if (msg != null) Ui.Toast(_stage.Safe, msg); if (ok) Ui.Toast(_stage.Safe, "Bundle added: enjoy!"); Refresh(); }),
                !Premium.StarterOwned);
            foreach (var pack in Premium.CoinPacks)
            {
                var id = pack.Id;
                int coins = pack.Coins;
                Card(pack.Name, pack.Blurb, Premium.PackPrice(id) ?? "Buy", Art.Gold, () =>
                    Premium.BuyCoins(id, (ok, msg) =>
                    {
                        if (msg != null) Ui.Toast(_stage.Safe, msg);
                        if (ok) { Sfx.Play("win", 0.6f); Ui.Toast(_stage.Safe, $"+{coins:N0} coins!"); }
                        Refresh();
                    }));
            }
            Card("Restore purchases", "Bought on another device? Get your purchases back on this one.", "Restore", Art.Panel, () =>
                Premium.Restore((ok, msg) => { Ui.Toast(_stage.Safe, msg ?? "Purchases restored."); Refresh(); }));
        }

        private void BuildBoosters()
        {
            foreach (var (t, what) in new[]
                     {
                         (BoosterType.Peek, "Shows a rope that is safe to pull."),
                         (BoosterType.Mend, "Gives back a lost heart."),
                         (BoosterType.Snip, "Cuts any one rope away."),
                     })
            {
                int price = Monetization.BoosterPrice(t);
                var type = t;
                var card = Card($"{t}  ·  you have {SaveData.Boosters(t)}", what, $"+1 for {price} coins", Art.Blue, () =>
                {
                    if (SaveData.Coins < price) { Ui.Toast(_stage.Safe, "Not enough coins yet."); return; }
                    SaveData.Coins -= price;
                    SaveData.SetBoosters(type, SaveData.Boosters(type) + 1);
                    Analytics.Coins(false, price, "booster", type.ToString());
                    Sfx.Play("pop");
                    Refresh();
                }, SaveData.Coins >= price);
                var icon = Ui.Icon(t == BoosterType.Peek ? "icon_peek" : t == BoosterType.Mend ? "icon_mend" : "icon_snip", card.Find("Fill"), Art.Ink, 90);
                var ir = (RectTransform)icon.transform;
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = new Vector2(0, 10);
            }
        }

        private void CosmeticCard(Cosmetics.Item item, bool rope)
        {
            bool owned = Cosmetics.Owned(item);
            bool inUse = rope ? Cosmetics.Rope.Id == item.Id : Cosmetics.Outfit.Id == item.Id;
            string how = owned ? (inUse ? "In use" : "Ready to use")
                : item.StarterOnly ? "In the starter bundle"
                : item.PortReward >= 0 ? $"Free when you learn all 6 knots of {Curriculum.Ports[item.PortReward]}"
                : "";
            string button = inUse ? "In use" : owned ? "Use" : item.Price > 0 ? $"{item.Price} coins" : "Locked";
            bool enabled = !inUse && (owned || (item.Price > 0 && SaveData.Coins >= item.Price));
            var card = Card(item.Name, how, button, owned ? Art.Blue : Art.Red, () =>
            {
                if (!owned)
                {
                    SaveData.Coins -= item.Price;
                    Cosmetics.Give(item);
                    Analytics.Coins(false, item.Price, rope ? "rope_style" : "outfit", item.Id);
                    Sfx.Play("win", 0.6f);
                }
                if (rope) Cosmetics.Rope = item; else Cosmetics.Outfit = item;
                Analytics.Event(rope ? "rope_style_use" : "outfit_use", ("id", item.Id));
                Refresh();
            }, enabled);
            var fill = card.Find("Fill");
            if (rope)
            {
                // Six swatches of the style's colours.
                for (int i = 0; i < item.Colors.Length; i++)
                {
                    var dot = UiFactory.Rect("Swatch" + i, fill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2((i - 2.5f) * 50, -14), new Vector2(46, 46));
                    var ink = dot.gameObject.AddComponent<Image>();
                    ink.sprite = UiFactory.Disc; ink.color = Art.Ink; ink.raycastTarget = false;
                    var inner = UiFactory.Rect("Fill", dot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    UiFactory.Stretch(inner, 5);
                    var c = inner.gameObject.AddComponent<Image>();
                    c.sprite = UiFactory.Disc; c.color = item.Colors[i]; c.raycastTarget = false;
                }
            }
            else
            {
                var pic = Ui.Icon(item.Id == "sailor" ? "kamo_happy" : "kamo_happy_" + item.Id, fill, Color.white, 150);
                if (item.Id == "sailor")   // the plain picture, whatever he is wearing now
                {
                    var tex = Resources.Load<Texture2D>("UI/kamo_happy");
                    if (tex) pic.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
                var pr = (RectTransform)pic.transform;
                pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
                pr.anchoredPosition = new Vector2(0, -4);
            }
        }

        // ----- layout -----

        private void Layout()
        {
            Canvas.ForceUpdateCanvases();
            var safe = _stage.Safe.rect;
            float W = safe.width, H = safe.height;
            const float m = 28, gap = 22;
            bool land = _stage.Landscape;
            float cw = land ? W - 2 * m : Mathf.Min(W - 2 * m, 1000);
            float backW = 190, coinsW = 250;
            Ui.Place(_back, new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(-cw * 0.5f, -m), new Vector2(backW, 120));
            Ui.Place(_coins, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(cw * 0.5f, -m), new Vector2(coinsW, 120));
            Ui.Place(_header, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((backW - coinsW) * 0.5f, -m), new Vector2(cw - backW - coinsW - 2 * gap, 120));
            float tabsY = m + 120 + 24, tabH = 90;
            float tabW = (cw - gap * 3) / 4;
            for (int i = 0; i < 4; i++)
                Ui.Place(_tabs[i], new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(-cw * 0.5f + i * (tabW + gap), -tabsY), new Vector2(tabW, tabH));
            int n = _cards.Count;
            int cols = land ? Mathf.Min(4, n) : 2;
            int rows = Mathf.Max(1, (n + cols - 1) / cols);
            float top = tabsY + tabH + 30, avail = H - top - m;
            float cardW = (cw - gap * (cols - 1)) / cols;
            float cardH = Mathf.Min(420, (avail - gap * (rows - 1)) / rows);
            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                Ui.Place(_cards[i], new Vector2(0.5f, 1), new Vector2(0, 1),
                    new Vector2(-cw * 0.5f + c * (cardW + gap), -(top + r * (cardH + gap))), new Vector2(cardW, cardH));
            }
            _stage.FitCover(Vector2.zero, 20f);
        }

        private void Update()
        {
            if (NavInput.Back) { Close(); _onBack?.Invoke(); }
        }

        private bool _closed;

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            Destroy(gameObject);
        }
    }
}
