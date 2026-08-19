using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Calculates system-generated trade prices.
    ///
    /// Prototype formula:
    /// unit price =
    /// base value
    /// × seller scarcity
    /// × buyer demand
    /// × route distance
    /// × trade-tech adjustment
    ///
    /// All coefficients are prototype defaults and should later be loaded
    /// from configuration rather than hard-coded.
    /// </summary>
    public class PriceCalculator : MonoBehaviour
    {
        public static PriceCalculator Instance { get; private set; }

        [Header("Prototype Pricing")]
        [SerializeField] private float baseUnitPrice = 1f;

        [SerializeField] private float lowStockThreshold = 50f;
        [SerializeField] private float highStockThreshold = 200f;

        [SerializeField] private float lowStockMultiplier = 1.50f;
        [SerializeField] private float normalStockMultiplier = 1.00f;
        [SerializeField] private float highStockMultiplier = 0.80f;

        [SerializeField] private float highDemandThreshold = 50f;
        [SerializeField] private float highDemandMultiplier = 1.35f;
        [SerializeField] private float normalDemandMultiplier = 1.00f;

        [SerializeField] private float earthMoonDistanceMultiplier = 1.00f;
        [SerializeField] private float moonMarsDistanceMultiplier = 1.40f;

        [SerializeField] private float minUnitPrice = 0.10f;
        [SerializeField] private float maxUnitPrice = 100f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Returns how many units of paymentResource are required for
        /// one unit of requestedResource.
        /// </summary>
        public float CalculateUnitPrice(
            FactionType seller,
            FactionType buyer,
            ResourceType requestedResource,
            ResourceType paymentResource)
        {
            if (!CanCalculate())
            {
                return baseUnitPrice;
            }

            if (seller == buyer)
            {
                return baseUnitPrice;
            }

            float sellerStock = ResourceManager.Instance.Get(
                seller,
                requestedResource);

            float buyerStock = ResourceManager.Instance.Get(
                buyer,
                requestedResource);

            float scarcityMultiplier = CalculateSellerScarcityMultiplier(
                sellerStock);

            float demandMultiplier = CalculateBuyerDemandMultiplier(
                buyerStock);

            float distanceMultiplier = CalculateDistanceMultiplier(
                seller,
                buyer);

            float tradeTechMultiplier = CalculateTradeTechMultiplier(
                seller,
                buyer);

            float rawPrice =
                baseUnitPrice
                * scarcityMultiplier
                * demandMultiplier
                * distanceMultiplier
                * tradeTechMultiplier;

            return Mathf.Clamp(rawPrice, minUnitPrice, maxUnitPrice);
        }

        private float CalculateSellerScarcityMultiplier(float sellerStock)
        {
            if (sellerStock <= lowStockThreshold)
            {
                return lowStockMultiplier;
            }

            if (sellerStock >= highStockThreshold)
            {
                return highStockMultiplier;
            }

            return normalStockMultiplier;
        }

        private float CalculateBuyerDemandMultiplier(float buyerStock)
        {
            if (buyerStock <= highDemandThreshold)
            {
                return highDemandMultiplier;
            }

            return normalDemandMultiplier;
        }

        private float CalculateDistanceMultiplier(
            FactionType seller,
            FactionType buyer)
        {
            bool earthMoon =
                (seller == FactionType.Earth && buyer == FactionType.Moon) ||
                (seller == FactionType.Moon && buyer == FactionType.Earth);

            if (earthMoon)
            {
                return earthMoonDistanceMultiplier;
            }

            bool moonMars =
                (seller == FactionType.Moon && buyer == FactionType.Mars) ||
                (seller == FactionType.Mars && buyer == FactionType.Moon);

            if (moonMars)
            {
                return moonMarsDistanceMultiplier;
            }

            // Unsupported direct routes should normally be blocked by TradeManager.
            return maxUnitPrice;
        }

        private float CalculateTradeTechMultiplier(
            FactionType seller,
            FactionType buyer)
        {
            if (TechManager.Instance == null)
            {
                return 1f;
            }

            int sellerTradeLevel =
                TechManager.Instance.GetLevel(seller, TechBranch.Trade);

            int buyerTradeLevel =
                TechManager.Instance.GetLevel(buyer, TechBranch.Trade);

            float sellerEfficiency = GetTradeEfficiency(sellerTradeLevel);
            float buyerEfficiency = GetTradeEfficiency(buyerTradeLevel);

            // Better trade technology makes the quote less punitive.
            float combinedEfficiency =
                (sellerEfficiency + buyerEfficiency) * 0.5f;

            return 1f / combinedEfficiency;
        }

        private float GetTradeEfficiency(int level)
        {
            switch (level)
            {
                case 1:
                    return 1.00f;

                case 2:
                    return 1.10f;

                case 3:
                    return 1.20f;

                default:
                    return 1.00f;
            }
        }

        private bool CanCalculate()
        {
            if (ResourceManager.Instance == null)
            {
                Debug.LogError(
                    "PriceCalculator requires an active ResourceManager.");
                return false;
            }

            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                Debug.LogWarning(
                    "PriceCalculator cannot run before a game is initialized.");
                return false;
            }

            return true;
        }
    }
}
