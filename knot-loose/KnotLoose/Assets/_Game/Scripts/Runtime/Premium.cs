using System;
using System.Collections.Generic;
using System.Linq;
using KnotLoose.Core;
using UnityEngine;
#if KNOTLOOSE_IAP
using UnityEngine.Purchasing;
#endif

namespace KnotLoose
{
    /// <summary>
    /// Knot Loose Premium: one purchase, kept forever on the player's store account (Google Play / App Store).
    /// <list type="bullet">
    /// <item>TV: unlocks the game after the free levels (<see cref="Monetization.TvFreeLevels"/>).</item>
    /// <item>Phones, tablets, Chromebooks and PC: optional. It removes the ads between levels; the game is never locked
    /// there, and the optional videos for rewards stay available for players who choose them.</item>
    /// </list>
    /// The purchase is remembered on the device and checked against the store at each launch, so it carries over to a new
    /// device (or the TV) signed in to the same account, and a refunded purchase is taken back.
    /// Built on Unity IAP (KNOTLOOSE_IAP is defined while the com.unity.purchasing package is installed; without it the
    /// store is simply unavailable).
    /// <para>The same store connection sells the starter bundle (<see cref="StarterId"/>): a one-time purchase of coins,
    /// 3 of each booster and the Captain's Brass rope style, given once on each device it is restored to.</para>
    /// <para>And the coin packs (<see cref="CoinPacks"/>): consumables, bought as often as the player likes. Each order's
    /// coins are given once: its transaction ID is remembered, so an order the store reports again (the app closed
    /// before the store heard it was delivered) doesn't pay twice.</para>
    /// </summary>
    public static class Premium
    {
        /// <summary>The one-time product in Play Console (Monetise > In-app products) and App Store Connect.</summary>
        public const string ProductId = "premium_unlock";
        private const string OwnedKey = "premium_owned";

        /// <summary>The starter bundle: a one-time (non-consumable) product in Play Console and App Store Connect.</summary>
        public const string StarterId = "starter_bundle";
        private const string StarterKey = "kl.starter.granted";
        public const int StarterCoins = 500, StarterBoosters = 3;

        /// <summary>A coin pack: a consumable product in Play Console and App Store Connect.</summary>
        public readonly struct CoinPack
        {
            public readonly string Id, Name, Blurb;
            public readonly int Coins;
            public CoinPack(string id, int coins, string name, string blurb) { Id = id; Coins = coins; Name = name; Blurb = blurb; }
        }

        /// <summary>The coin packs, smallest first (prices set in the stores: US$0.99, 4.99 and 9.99 at launch).</summary>
        public static readonly CoinPack[] CoinPacks =
        {
            new CoinPack("coins_small", 500, "Pouch of coins", "500 coins: a few boosters or second chances."),
            new CoinPack("coins_medium", 3000, "Bag of coins", "3,000 coins, 20% extra."),
            new CoinPack("coins_large", 7000, "Chest of coins", "7,000 coins, 40% extra. Enough for a rope style or two."),
        };

        private const string GrantedOrdersKey = "kl.coins.orders";

        private static int PackIndex(string id)
        {
            for (int i = 0; i < CoinPacks.Length; i++) if (CoinPacks[i].Id == id) return i;
            return -1;
        }

        /// <summary>A coin pack's store price, or null until the store has answered.</summary>
        public static string PackPrice(string id) =>
#if KNOTLOOSE_IAP
            _packs.TryGetValue(id, out var p) ? p?.metadata?.localizedPriceString : null;
#else
            null;
#endif

        /// <summary>Gives an order's coins once (by its transaction ID). False if this order was already paid out.</summary>
        private static bool GrantPack(string id, string transaction)
        {
            int i = PackIndex(id);
            if (i < 0) return false;
            var seen = new List<string>(PlayerPrefs.GetString(GrantedOrdersKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            if (!string.IsNullOrEmpty(transaction))
            {
                if (seen.Contains(transaction)) return false;
                seen.Add(transaction);
                while (seen.Count > 40) seen.RemoveAt(0);
                PlayerPrefs.SetString(GrantedOrdersKey, string.Join("|", seen));
            }
            SaveData.Coins += CoinPacks[i].Coins;
            PlayerPrefs.Save();
            Analytics.Coins(true, CoinPacks[i].Coins, "purchase", id);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The starter bundle has been bought on this account (and its contents given on this device).</summary>
        public static bool StarterOwned => PlayerPrefs.GetInt(StarterKey, 0) == 1;

        /// <summary>The starter bundle's store price, or null until the store has answered.</summary>
        public static string StarterPrice { get; private set; }

        public static bool StarterReady =>
#if KNOTLOOSE_IAP
            _store != null && _starter != null;
#else
            false;
#endif

        private static void GrantStarter()
        {
            if (StarterOwned) return;
            PlayerPrefs.SetInt(StarterKey, 1);
            SaveData.Coins += StarterCoins;
            foreach (BoosterType t in Enum.GetValues(typeof(BoosterType))) SaveData.SetBoosters(t, SaveData.Boosters(t) + StarterBoosters);
            foreach (var r in Cosmetics.RopeStyles) if (r.StarterOnly) Cosmetics.Give(r);
            PlayerPrefs.Save();
            Analytics.Coins(true, StarterCoins, "purchase", StarterId);
            Changed?.Invoke();
        }

        public static bool Owned => PlayerPrefs.GetInt(OwnedKey, 0) == 1;

        /// <summary>The store's price in the player's currency ("₹299.00", "$3.99"), or null until the store has answered.</summary>
        public static string Price { get; private set; }

        /// <summary>The store is connected and has returned the product: Buy can start a purchase.</summary>
#if KNOTLOOSE_IAP
        public static bool Ready => _store != null && _product != null;
#else
        public static bool Ready => false;
#endif

        /// <summary>Owned changed (bought, restored, or refunded).</summary>
        public static event Action Changed;

#if KNOTLOOSE_IAP
        private static StoreController _store;
        private static Product _product, _starter;
        private static readonly Dictionary<string, Product> _packs = new Dictionary<string, Product>();
        private static Action<bool, string> _pending;   // the Buy / Restore call waiting for its answer
#endif

        private static void SetOwned(bool owned)
        {
            if (owned == Owned) return;
            PlayerPrefs.SetInt(OwnedKey, owned ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

#if KNOTLOOSE_IAP
        /// <summary>Connects to the store; called once at startup.</summary>
        public static async void Init()
        {
            if (_store != null) return;
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnStoreConnected += OnConnected;
                _store.OnStoreDisconnected += d => Debug.LogWarning($"[KnotLoose] Store disconnected: {d.Message}");
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += f =>
                {
                    Debug.LogWarning($"[KnotLoose] Store products failed: {f.FailureReason}");
                    Analytics.Error(false, "store", $"products fetch failed: {f.FailureReason}");
                };
                _store.OnPurchasesFetched += OnPurchasesFetched;
                _store.OnPurchasesFetchFailed += f => Debug.LogWarning($"[KnotLoose] Store purchases failed: {f.Message}");
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
                _store.OnPurchaseFailed += OnPurchaseFailed;
                _store.OnPurchaseDeferred += _ => Finish(false, "Your purchase is waiting for approval.");
                _store.OnAuthAccountChanged += OnConnected;   // another account: fetch everything again
                await _store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[KnotLoose] Store unavailable: {e.Message}");
                Analytics.Error(false, "store", $"unavailable: {e.Message}");
            }
        }

        private static void OnConnected()
        {
            _store.FetchProducts(new List<ProductDefinition>
            {
                new ProductDefinition(ProductId, ProductType.NonConsumable),
                new ProductDefinition(StarterId, ProductType.NonConsumable),
            }.Concat(CoinPacks.Select(c => new ProductDefinition(c.Id, ProductType.Consumable))).ToList());
        }

        private static void OnProductsFetched(List<Product> products)
        {
            _product = products.FirstOrDefault(p => p.definition.id == ProductId);
            _starter = products.FirstOrDefault(p => p.definition.id == StarterId);
            Price = _product?.metadata?.localizedPriceString;
            StarterPrice = _starter?.metadata?.localizedPriceString;
            foreach (var c in CoinPacks) _packs[c.Id] = products.FirstOrDefault(p => p.definition.id == c.Id);
            Changed?.Invoke();   // the price is known now
            _store.FetchPurchases();
        }

        private static bool Contains(Order order, string id = ProductId) =>
            order?.CartOrdered?.Items().Any(i => i?.Product?.definition?.id == id) == true;

        /// <summary>The coin pack an order is for, or null.</summary>
        private static string PackOf(Order order) => CoinPacks.Select(c => c.Id).FirstOrDefault(id => Contains(order, id));

        private static string TransactionOf(Order order)
        {
            try { return order?.Info?.TransactionID; }
            catch (Exception) { return null; }
        }

        private static bool Ours(Order order) => Contains(order) || Contains(order, StarterId) || PackOf(order) != null;

        private static void OnPurchasesFetched(Orders orders)
        {
            // What the store says this account owns is the truth: it restores the purchase on a new device, and takes
            // back one that was refunded.
            bool owned = orders.ConfirmedOrders.Any(o => Contains(o)) || orders.PendingOrders.Any(o => Contains(o));
            SetOwned(owned);
            // The starter bundle, bought before (or on another device): its contents once on this device.
            if (orders.ConfirmedOrders.Any(o => Contains(o, StarterId)) || orders.PendingOrders.Any(o => Contains(o, StarterId))) GrantStarter();
            // A coin pack paid for but never delivered (the app closed first): its coins now, once.
            foreach (var pending in orders.PendingOrders)
            {
                string pack = PackOf(pending);
                if (pack != null) GrantPack(pack, TransactionOf(pending));
            }
            foreach (var pending in orders.PendingOrders.Where(Ours)) _store.ConfirmPurchase(pending);
        }

        private static void OnPurchasePending(PendingOrder order)
        {
            string pack = PackOf(order);
            if (pack != null)
            {
                if (GrantPack(pack, TransactionOf(order))) ReportRevenue(order, _packs.TryGetValue(pack, out var p) ? p : null, pack, "coins");
                _store.ConfirmPurchase(order);   // consumes it, so it can be bought again
                return;
            }
            if (Contains(order, StarterId))
            {
                if (!StarterOwned) ReportRevenue(order, _starter, StarterId, "starter");
                GrantStarter();
                _store.ConfirmPurchase(order);
                return;
            }
            if (!Contains(order)) return;
            // A purchase made now (also one that was waiting for approval): count the money once. Purchases the store
            // restores at launch come through OnPurchasesFetched instead, so they aren't counted again.
            if (!Owned) ReportRevenue(order, _product, ProductId, ScreenInfo.IsTv ? "tv_unlock" : "remove_ads");
            SetOwned(true);
            _store.ConfirmPurchase(order);   // acknowledges it with the store (Play refunds unacknowledged purchases)
        }

        private static void OnPurchaseConfirmed(Order order)
        {
            string pack = PackOf(order);
            if (pack != null)
            {
                Analytics.Event("coins_purchase", ("pack", pack), ("price", PackPrice(pack) ?? ""));
                Finish(true, null);
                return;
            }
            if (Contains(order, StarterId))
            {
                Analytics.Event("starter_purchase", ("price", StarterPrice ?? ""));
                Finish(true, null);
                return;
            }
            if (!Contains(order)) return;
            if (order is FailedOrder failed)
            {
                Debug.LogWarning($"[KnotLoose] Premium confirmation failed: {failed.FailureReason} {failed.Details}");
                Analytics.Error(true, "premium", $"confirmation failed: {failed.FailureReason} {failed.Details}");
            }
            Analytics.Event("premium_purchase", ("tv", ScreenInfo.IsTv), ("price", Price ?? ""));
            Finish(true, null);
        }

        private static void OnPurchaseFailed(FailedOrder order)
        {
            if (!Ours(order)) return;
            bool cancelled = order.FailureReason == PurchaseFailureReason.UserCancelled;
            Analytics.Event("premium_failed", ("reason", order.FailureReason.ToString()));
            if (!cancelled) Analytics.Error(false, "premium", $"purchase failed: {order.FailureReason} {order.Details}");
            Finish(false, cancelled ? null : "The purchase didn't go through. You haven't been charged.");
        }

        /// <summary>A purchase as a GameAnalytics business event: the store price and currency, and the receipt.</summary>
        private static void ReportRevenue(Order order, Product product, string id, string cartType)
        {
            var meta = product?.metadata;
            if (meta == null) return;
            int amountMinor = (int)Math.Round(meta.localizedPrice * 100m);   // GameAnalytics takes the amount in cents
            string receipt = null, signature = null;
            try
            {
                // Unity's receipt wraps the store's own: {"Store":"GooglePlay","Payload":"{\"json\":...,\"signature\":...}"}
                var unity = JsonUtility.FromJson<UnityReceipt>(order.Info.Receipt ?? "");
                if (unity != null && unity.Store == "GooglePlay")
                {
                    var google = JsonUtility.FromJson<GooglePayload>(unity.Payload ?? "");
                    receipt = google?.json; signature = google?.signature;
                }
                else if (unity != null && (unity.Store == "AppleAppStore" || unity.Store == "MacAppStore")) receipt = unity.Payload;
            }
            catch (Exception e) { Debug.LogWarning($"[KnotLoose] Couldn't read the Premium receipt: {e.Message}"); }
            Analytics.Business(meta.isoCurrencyCode, amountMinor, id == ProductId ? "premium" : PackIndex(id) >= 0 ? "coins" : "bundle", id, cartType, receipt, signature);
        }

        [Serializable] private class UnityReceipt { public string Store; public string TransactionID; public string Payload; }
        [Serializable] private class GooglePayload { public string json; public string signature; }

        private static void Finish(bool ok, string message)
        {
            var done = _pending;
            _pending = null;
            done?.Invoke(ok, message);
        }

        /// <summary>
        /// Starts the store's purchase sheet. <paramref name="done"/> gets (bought, message for the player or null).
        /// </summary>
        public static void Buy(Action<bool, string> done)
        {
            if (Owned) { done?.Invoke(true, null); return; }
            if (!Ready) { done?.Invoke(false, "The store isn't available right now. Check your connection and try again."); return; }
            _pending = done;
            Analytics.Event("premium_start", ("tv", ScreenInfo.IsTv));
            _store.PurchaseProduct(_product);
        }

        /// <summary>Buys the starter bundle. <paramref name="done"/> gets (bought, message for the player or null).</summary>
        public static void BuyStarter(Action<bool, string> done)
        {
            if (StarterOwned) { done?.Invoke(true, null); return; }
            if (!StarterReady) { done?.Invoke(false, "The store isn't available right now. Check your connection and try again."); return; }
            _pending = done;
            Analytics.Event("starter_start");
            _store.PurchaseProduct(_starter);
        }

        /// <summary>Buys a coin pack. <paramref name="done"/> gets (bought, message for the player or null).</summary>
        public static void BuyCoins(string id, Action<bool, string> done)
        {
            if (!_packs.TryGetValue(id, out var product) || product == null || _store == null)
            {
                done?.Invoke(false, "The store isn't available right now. Check your connection and try again.");
                return;
            }
            _pending = done;
            Analytics.Event("coins_start", ("pack", id));
            _store.PurchaseProduct(product);
        }

        /// <summary>Asks the store again what this account owns (the App Store requires a Restore button).</summary>
        public static void Restore(Action<bool, string> done)
        {
            if (_store == null) { done?.Invoke(false, "The store isn't available right now."); return; }
            _store.RestoreTransactions((ok, error) =>
            {
                _store.FetchPurchases();
                done?.Invoke(ok, ok ? null : "Couldn't reach the store. Try again later.");
            });
        }
#else
        public static void Init() { }

        public static void Buy(Action<bool, string> done) =>
            done?.Invoke(Owned, Owned ? null : "The store isn't available in this build.");

        public static void Restore(Action<bool, string> done) => done?.Invoke(Owned, Owned ? null : "The store isn't available in this build.");

        public static void BuyStarter(Action<bool, string> done) => done?.Invoke(false, "The store isn't available in this build.");

        public static void BuyCoins(string id, Action<bool, string> done) => done?.Invoke(false, "The store isn't available in this build.");

#endif

        /// <summary>Test tools only: pretend Premium is owned or not.</summary>
        public static void DevSetOwned(bool owned) => SetOwned(owned);
    }
}
