using System;
using System.Collections.Generic;

namespace MonkeyKing.Services
{
    public enum StoreOrderStatus
    {
        Pending = 0,
        Purchased = 1,
        Cancelled = 2,
        Failed = 3,
        Restored = 4
    }

    public struct StoreProductSnapshot
    {
        public string productId;
        public string title;
        public string localizedPriceString; // Always populated from Google Play Billing
        public bool isOwned;
    }

    public interface IBillingService
    {
        bool IsInitialized { get; }
        IReadOnlyList<StoreProductSnapshot> Products { get; }
        event Action<StoreOrderStatus, string, string> OnOrderStatus; // status, productId, message
        event Action OnCatalogUpdated;

        void Initialize();
        void PurchaseProduct(string productId);
        void RestorePurchases();
        bool IsEntitled(string productId);
    }
}
