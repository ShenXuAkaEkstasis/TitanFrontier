using System;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Handles prototype trade quotes and immediate transfers.
    ///
    /// Rules:
    /// - Earth and Mars cannot trade directly.
    /// - Earth <-> Moon is allowed.
    /// - Moon <-> Mars is allowed.
    /// - Requested and payment resources must be different.
    /// </summary>
    public class TradeManager : MonoBehaviour
    {
        public static TradeManager Instance { get; private set; }

        public event Action<TradeOffer> OnTradeOfferCreated;
        public event Action<TradeOffer> OnTradeAccepted;
        public event Action<TradeOffer> OnTradeRejected;
        public event Action<TradeOffer> OnTradeFailed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public bool CanTradeDirectly(
            FactionType seller,
            FactionType buyer)
        {
            if (seller == buyer)
            {
                return false;
            }

            bool earthMoon =
                (seller == FactionType.Earth &&
                 buyer == FactionType.Moon) ||
                (seller == FactionType.Moon &&
                 buyer == FactionType.Earth);

            bool moonMars =
                (seller == FactionType.Moon &&
                 buyer == FactionType.Mars) ||
                (seller == FactionType.Mars &&
                 buyer == FactionType.Moon);

            return earthMoon || moonMars;
        }

        public TradeOffer CreateOffer(
            FactionType seller,
            FactionType buyer,
            ResourceType requestedResource,
            float requestedAmount,
            ResourceType paymentResource)
        {
            if (!CanUseSystem())
            {
                return null;
            }

            if (!CanTradeDirectly(seller, buyer))
            {
                return null;
            }

            if (requestedAmount <= 0f)
            {
                return null;
            }

            if (requestedResource == paymentResource)
            {
                Debug.LogWarning(
                    "Trade requested resource and payment resource must differ.");

                return null;
            }

            if (PriceCalculator.Instance == null)
            {
                Debug.LogError(
                    "TradeManager requires PriceCalculator.");

                return null;
            }

            float unitPrice =
                PriceCalculator.Instance.CalculateUnitPrice(
                    seller,
                    buyer,
                    requestedResource,
                    paymentResource);

            if (unitPrice <= 0f)
            {
                return null;
            }

            TradeOffer offer =
                new TradeOffer
                {
                    Seller = seller,
                    Buyer = buyer,
                    RequestedResource = requestedResource,
                    RequestedAmount = requestedAmount,
                    PaymentResource = paymentResource,
                    PaymentAmount =
                        requestedAmount * unitPrice,
                    UnitPrice = unitPrice,
                    Status = TradeOfferStatus.Pending
                };

            OnTradeOfferCreated?.Invoke(offer);
            return offer;
        }

        public bool AcceptOffer(TradeOffer offer)
        {
            if (!CanUseSystem() ||
                offer == null ||
                offer.Status != TradeOfferStatus.Pending)
            {
                return false;
            }

            if (!CanTradeDirectly(
                    offer.Seller,
                    offer.Buyer) ||
                offer.RequestedResource ==
                    offer.PaymentResource)
            {
                return FailOffer(offer);
            }

            if (!ResourceManager.Instance.HasEnough(
                    offer.Seller,
                    offer.RequestedResource,
                    offer.RequestedAmount) ||
                !ResourceManager.Instance.HasEnough(
                    offer.Buyer,
                    offer.PaymentResource,
                    offer.PaymentAmount))
            {
                return FailOffer(offer);
            }

            bool goodsConsumed =
                ResourceManager.Instance.Consume(
                    offer.Seller,
                    offer.RequestedResource,
                    offer.RequestedAmount);

            if (!goodsConsumed)
            {
                return FailOffer(offer);
            }

            bool paymentConsumed =
                ResourceManager.Instance.Consume(
                    offer.Buyer,
                    offer.PaymentResource,
                    offer.PaymentAmount);

            if (!paymentConsumed)
            {
                ResourceManager.Instance.Add(
                    offer.Seller,
                    offer.RequestedResource,
                    offer.RequestedAmount);

                return FailOffer(offer);
            }

            ResourceManager.Instance.Add(
                offer.Buyer,
                offer.RequestedResource,
                offer.RequestedAmount);

            ResourceManager.Instance.Add(
                offer.Seller,
                offer.PaymentResource,
                offer.PaymentAmount);

            offer.Status =
                TradeOfferStatus.Accepted;

            OnTradeAccepted?.Invoke(offer);
            return true;
        }

        public bool RejectOffer(TradeOffer offer)
        {
            if (offer == null ||
                offer.Status != TradeOfferStatus.Pending)
            {
                return false;
            }

            offer.Status =
                TradeOfferStatus.Rejected;

            OnTradeRejected?.Invoke(offer);
            return true;
        }

        private bool FailOffer(TradeOffer offer)
        {
            offer.Status =
                TradeOfferStatus.Failed;

            OnTradeFailed?.Invoke(offer);
            return false;
        }

        private bool CanUseSystem()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == null ||
                !GameManager.Instance.CurrentState.IsInitialized)
            {
                return false;
            }

            if (ResourceManager.Instance == null)
            {
                Debug.LogError(
                    "TradeManager requires ResourceManager.");

                return false;
            }

            return true;
        }
    }

    public enum TradeOfferStatus
    {
        Pending = 0,
        Accepted = 1,
        Rejected = 2,
        Failed = 3
    }

    [Serializable]
    public class TradeOffer
    {
        public FactionType Seller;
        public FactionType Buyer;

        public ResourceType RequestedResource;
        public float RequestedAmount;

        public ResourceType PaymentResource;
        public float PaymentAmount;

        public float UnitPrice;

        public TradeOfferStatus Status =
            TradeOfferStatus.Pending;
    }
}
