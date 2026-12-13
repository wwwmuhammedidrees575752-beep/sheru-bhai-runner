#pragma warning disable CS0414, CS0067, CS1998 // some members are only used when the plugin is installed
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if SHERU_IAP
using UnityEngine.Purchasing;
using Unity.Services.Core;
#endif

namespace Sheru
{
    public class ShopItem
    {
        public string id, title, desc, fallbackPrice;
        public bool consumable;
        public ShopItem(string id, string title, string desc, string fallbackPrice, bool consumable)
        { this.id = id; this.title = title; this.desc = desc; this.fallbackPrice = fallbackPrice; this.consumable = consumable; }
    }

    /// <summary>
    /// Google Play Billing through Unity IAP 5 (PurchasingController API).
    ///   Starter pack (non-consumable): 5,000 coins + Gold kurta
    ///   Coin packs (consumable): 1,000 / 6,000 / 15,000
    ///   Remove Ads (non-consumable): no banner, no interstitials. Optional rewarded ads stay available.
    ///   VIP pass (non-consumable): 2x coins from every run
    /// Non-consumables are restored automatically on every launch (FetchPurchases), so reinstalls keep them.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager I { get; private set; }

        public static readonly ShopItem[] Items =
        {
            new ShopItem(GameConfig.IapStarterPack, "Starter Pack", "5,000 coins + Gold Kurta", "$1.99", false),
            new ShopItem(GameConfig.IapCoinsSmall,  "Bag of Coins", "1,000 coins", "$0.99", true),
            new ShopItem(GameConfig.IapCoinsMedium, "Box of Coins", "6,000 coins", "$4.99", true),
            new ShopItem(GameConfig.IapCoinsLarge,  "Truck of Coins", "15,000 coins", "$9.99", true),
            new ShopItem(GameConfig.IapRemoveAds,   "Remove Ads", "No banners or pop-up ads (reward ads stay optional)", "$2.99", false),
            new ShopItem(GameConfig.IapVipPass,     "VIP Pass", "2x coins from every run, forever", "$4.99", false),
        };

        public event Action<string> PurchaseSucceeded;
        public event Action<string> PurchaseFailedEvent;
        public event Action ProductsUpdated;
        public bool Ready { get; private set; }

#if SHERU_IAP
        PurchasingController _controller;
        string _store;
#endif

        public async void Init()
        {
            I = this;
#if SHERU_IAP
            try
            {
                try { await UnityServices.InitializeAsync(); }
                catch (Exception e) { Debug.LogWarning("[IAP] Unity Services init skipped: " + e.Message); }

                _store = UnityIAPServices.GetDefaultStore();
                _controller = new PurchasingController(_store);
                _controller.OnStoreConnected += _ => FetchProducts();
                _controller.OnStoreDisconnected += (_, desc) => Debug.LogWarning("[IAP] Store disconnected: " + desc.message);
                _controller.OnProductsFetched += (_, products) => { Ready = true; ProductsUpdated?.Invoke(); _controller.FetchPurchases(_store); };
                _controller.OnProductsFetchFailed += (_, f) => Debug.LogWarning("[IAP] Product fetch failed: " + f.FailureReason);
                _controller.OnPurchasePending += OnPending;
                _controller.OnPurchaseConfirmed += OnConfirmed;
                _controller.OnPurchaseFailed += (_, order) =>
                {
                    var id = FirstId(order);
                    Debug.LogWarning($"[IAP] Purchase failed {id}: {order.FailureReason} {order.Details}");
                    PurchaseFailedEvent?.Invoke(id);
                };
                _controller.OnPurchasesFetched += (_, orders) =>
                {
                    // Restore entitlements for non-consumables already owned (reinstall / new device).
                    foreach (var o in orders.ConfirmedOrders) ApplyEntitlement(FirstId(o));
                };
                _controller.OnPurchasesFetchFailed += (_, f) => Debug.LogWarning("[IAP] Purchases fetch failed: " + f.message);
                await _controller.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IAP] Init failed: " + e.Message);
            }
#else
            Ready = true;
            Debug.Log("[IAP] Unity IAP not installed – purchases are simulated in the Editor only.");
#endif
        }

#if SHERU_IAP
        void FetchProducts()
        {
            var defs = Items.Select(i => new ProductDefinition(i.id, i.consumable ? ProductType.Consumable : ProductType.NonConsumable)).ToList();
            _controller.FetchProducts(defs, _store);
        }

        static string FirstId(Order order)
        {
            try { return order.CartOrdered.Items().First().Product.definition.id; }
            catch { return ""; }
        }

        void OnPending(string store, PendingOrder order)
        {
            // Production tip: validate the purchase token on your server here before granting.
            string id = FirstId(order);
            Grant(id);
            _controller.ConfirmPurchase(order);
            PurchaseSucceeded?.Invoke(id);
        }

        void OnConfirmed(string store, Order order)
        {
            if (order is FailedOrder failed)
                Debug.LogWarning($"[IAP] Confirmation failed {FirstId(failed)}: {failed.FailureReason}");
        }
#endif

        public string PriceOf(ShopItem item)
        {
#if SHERU_IAP
            var p = _controller?.GetProductById(item.id, _store);
            if (p != null && p.metadata != null && !string.IsNullOrEmpty(p.metadata.localizedPriceString))
                return p.metadata.localizedPriceString;
#endif
            return item.fallbackPrice;
        }

        public static bool Owned(string id)
        {
            var d = SaveSystem.Data;
            if (id == GameConfig.IapRemoveAds) return d.removeAds;
            if (id == GameConfig.IapVipPass) return d.vip;
            if (id == GameConfig.IapStarterPack) return d.starterBought;
            return false;
        }

        public void Buy(string id)
        {
            if (Owned(id)) return;
#if SHERU_IAP
            var product = _controller?.GetProductById(id, _store);
            if (product == null || !product.availableToPurchase)
            {
                PurchaseFailedEvent?.Invoke(id);
                return;
            }
            _controller.PurchaseProduct(product);
#else
            if (Application.isEditor) { Grant(id); PurchaseSucceeded?.Invoke(id); }
            else PurchaseFailedEvent?.Invoke(id);
#endif
        }

        public void Restore()
        {
#if SHERU_IAP
            _controller?.RestoreTransactions((store, ok, err) => Debug.Log("[IAP] Restore: " + ok + " " + err), _store);
            _controller?.FetchPurchases(_store);
#endif
        }

        /// <summary>First-time grant (pays out consumables).</summary>
        void Grant(string id)
        {
            var d = SaveSystem.Data;
            switch (id)
            {
                case GameConfig.IapCoinsSmall: d.coins += GameConfig.CoinsSmall; break;
                case GameConfig.IapCoinsMedium: d.coins += GameConfig.CoinsMedium; break;
                case GameConfig.IapCoinsLarge: d.coins += GameConfig.CoinsLarge; break;
                case GameConfig.IapStarterPack:
                    if (!d.starterBought) d.coins += GameConfig.StarterPackCoins;
                    break;
            }
            SaveSystem.Save();
            ApplyEntitlement(id);
        }

        /// <summary>Idempotent: turns on what a non-consumable unlocks.</summary>
        void ApplyEntitlement(string id)
        {
            var d = SaveSystem.Data;
            switch (id)
            {
                case GameConfig.IapRemoveAds:
                    if (!d.removeAds) { d.removeAds = true; AdsManager.I?.OnRemoveAdsPurchased(); }
                    break;
                case GameConfig.IapVipPass: d.vip = true; break;
                case GameConfig.IapStarterPack:
                    d.starterBought = true;
                    if (!d.ownedSkins.Contains("gold")) d.ownedSkins.Add("gold");
                    break;
                default: return;
            }
            SaveSystem.Save();
        }
    }
}
