using UnityEngine;

namespace MonkeyKing.Data
{
    public enum ProductKind
    {
        NonConsumable = 0,
        Consumable = 1
    }

    /// <summary>
    /// Ethical shop item definition. Intentionally contains NO combat stat bonus fields
    /// to prevent pay-to-win regression by design.
    /// </summary>
    [CreateAssetMenu(fileName = "Product_", menuName = "MonkeyKing/Shop Product Data")]
    public class ShopProductData : ScriptableObject
    {
        public string playProductId;
        public string displayName;
        [TextArea] public string description;
        public ProductKind kind = ProductKind.NonConsumable;
        public string entitlementKey;
        public bool isCosmeticOrStoryOnly = true;
    }
}
