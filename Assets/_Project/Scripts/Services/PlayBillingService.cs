using System;
using System.Collections.Generic;
using MonkeyKing.Core;
using MonkeyKing.Progression;
using UnityEngine;

namespace MonkeyKing.Services
{
    /// <summary>
    /// Ethical Google Play Billing service boundary.
    /// Ships ready-to-run with a safe Editor/sandbox mock catalog so gameplay and UI
    /// compile immediately without errors.
    ///
    /// To connect live Google Play Billing Library 8.x:
    /// 1) Ensure `com.unity.purchasing` 5.x (or 4.14+/4.15+) is installed in Package Manager.
    /// 2) Configure matching non-consumable product IDs in Google Play Console.
    /// 3) Wire the package's Coded IAP 5.x callbacks (verify exact method signatures in
    ///    the Unity IAP 5.x sample) into `HandleStorePending`, `HandleStorePurchased`,
    ///    and `HandleStoreFailed`, sending purchaseToken to your HTTPS backend verifier
    ///    BEFORE acknowledging (within Google Play's 3-day auto-refund window).
    /// </summary>
    public sealed class PlayBillingService : IBillingService
    {
        public bool IsInitialized { get; private set; }
        public IReadOnlyList<StoreProductSnapshot> Products => _products;
        public event Action<StoreOrderStatus, string, string> OnOrderStatus;
        public event Action OnCatalogUpdated;

        private readonly SaveManager _saveManager;
        private readonly List<StoreProductSnapshot> _products = new List<StoreProductSnapshot>();
        private readonly HashSet<string> _ownedIds = new HashSet<string>();

        public PlayBillingService(SaveManager saveManager)
        {
            _saveManager = saveManager;
            SeedCachedEntitlements();
        }

        private void SeedCachedEntitlements()
        {
            if (_saveManager?.Data?.cachedEntitlementKeys == null) return;
            foreach (var key in _saveManager.Data.cachedEntitlementKeys)
            {
                _ownedIds.Add(key);
            }
        }

        public void Initialize()
        {
            // Localized price strings MUST come from Google Play Billing at runtime on device.
            // Placeholder labels below are strictly for Editor/offline preview before connecting live store.
            _products.Clear();
            _products.Add(new StoreProductSnapshot
            {
                productId = GameConfig.ProductUnlockFullStory,
                title = "Full Pilgrimage (Ch. 2-5)",
                localizedPriceString = "Store Price",
                isOwned = _ownedIds.Contains(GameConfig.ProductUnlockFullStory)
            });
            _products.Add(new StoreProductSnapshot
            {
                productId = GameConfig.ProductCosmeticAutumnInk,
                title = "Autumn Ink Mantle (Cosmetic)",
                localizedPriceString = "Store Price",
                isOwned = _ownedIds.Contains(GameConfig.ProductCosmeticAutumnInk)
            });
            _products.Add(new StoreProductSnapshot
            {
                productId = GameConfig.ProductCosmeticGoldenLotus,
                title = "Golden Lotus Staff Trail (Cosmetic)",
                localizedPriceString = "Store Price",
                isOwned = _ownedIds.Contains(GameConfig.ProductCosmeticGoldenLotus)
            });

            IsInitialized = true;
            OnCatalogUpdated?.Invoke();
        }

        public void PurchaseProduct(string productId)
        {
            if (!IsInitialized)
            {
                OnOrderStatus?.Invoke(StoreOrderStatus.Failed, productId, "Store is not ready yet.");
                return;
            }

            if (_ownedIds.Contains(productId))
            {
                OnOrderStatus?.Invoke(StoreOrderStatus.Restored, productId, "Already owned.");
                return;
            }

#if UNITY_EDITOR
            // Safe Editor simulation for testing UI confirmation & unlock flow without real charges.
            string mockToken = $"editor_mock_{productId}_{Guid.NewGuid():N}";
            HandleStorePurchased(productId, mockToken);
#else
            // Live Android build: trigger Unity IAP 5.x purchase flow here and route callbacks
            // to HandleStorePending / HandleStorePurchased / HandleStoreFailed.
            OnOrderStatus?.Invoke(
                StoreOrderStatus.Failed,
                productId,
                "Connect Unity IAP 5.x live callbacks & Play Console SKUs before shipping."
            );
#endif
        }

        public void RestorePurchases()
        {
            // On live Android: invoke Unity IAP fetch/restore (backed by Play Billing Library 8 queryPurchasesAsync)
            // and call HandleStorePurchased for every active non-consumable returned.
            RefreshCatalogFlags();
            OnCatalogUpdated?.Invoke();
            OnOrderStatus?.Invoke(
                StoreOrderStatus.Restored,
                string.Empty,
                "Owned items checked. Connect live Unity IAP restore for cross-device Play sync."
            );
        }

        public bool IsEntitled(string productId) => _ownedIds.Contains(productId);

        public void HandleStorePending(string productId)
        {
            // Never grant while PENDING. Wait until Google Play transitions state to PURCHASED.
            OnOrderStatus?.Invoke(
                StoreOrderStatus.Pending,
                productId,
                "Payment pending — your item will unlock automatically once Google Play confirms it."
            );
        }

        public void HandleStorePurchased(string productId, string purchaseToken)
        {
            if (string.IsNullOrEmpty(purchaseToken))
            {
                OnOrderStatus?.Invoke(StoreOrderStatus.Failed, productId, "Missing purchase token.");
                return;
            }

            // Idempotency guard so retries/restores do not double-grant.
            if (_saveManager != null && _saveManager.Data.processedPurchaseTokens.Contains(purchaseToken))
            {
                GrantEntitlementLocal(productId);
                OnOrderStatus?.Invoke(StoreOrderStatus.Restored, productId, "Purchase already verified.");
                return;
            }

            // PRODUCTION SECURITY NOTE:
            // Send (productId, purchaseToken) to your HTTPS backend to verify against the
            // Google Play Developer API and call acknowledgePurchase on the server before granting.
            if (_saveManager != null)
            {
                _saveManager.Data.processedPurchaseTokens.Add(purchaseToken);
            }
            GrantEntitlementLocal(productId);
            OnOrderStatus?.Invoke(StoreOrderStatus.Purchased, productId, "Unlocked! Thank you for supporting the journey.");
        }

        public void HandleStoreFailed(string productId, bool userCancelled, string reason)
        {
            if (userCancelled)
            {
                OnOrderStatus?.Invoke(StoreOrderStatus.Cancelled, productId, string.Empty);
                return;
            }
            OnOrderStatus?.Invoke(
                StoreOrderStatus.Failed,
                productId,
                string.IsNullOrEmpty(reason)
                    ? "Google Play could not complete the purchase right now. Please try again later."
                    : reason
            );
        }

        private void GrantEntitlementLocal(string productId)
        {
            _ownedIds.Add(productId);
            if (_saveManager != null)
            {
                if (!_saveManager.Data.cachedEntitlementKeys.Contains(productId))
                {
                    _saveManager.Data.cachedEntitlementKeys.Add(productId);
                }
                if (productId == GameConfig.ProductUnlockFullStory && _saveManager.Data.highestUnlockedChapter < 5)
                {
                    _saveManager.Data.highestUnlockedChapter = 5;
                }
                _saveManager.SaveLocal();
            }
            RefreshCatalogFlags();
            OnCatalogUpdated?.Invoke();
        }

        private void RefreshCatalogFlags()
        {
            for (int i = 0; i < _products.Count; i++)
            {
                var snap = _products[i];
                snap.isOwned = _ownedIds.Contains(snap.productId);
                _products[i] = snap;
            }
        }
    }
}
