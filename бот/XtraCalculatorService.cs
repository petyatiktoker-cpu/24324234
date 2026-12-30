using System;
using System.Collections.Generic;
using System.Globalization;

namespace StalcraftAuctionHelper
{
    public sealed class XtraCalcResult
    {
        public int LotSize { get; set; }
        public long SaleUnitPrice { get; set; }
        public double CommissionPct { get; set; }
        public double TargetProfitPct { get; set; }

        public long SaleRevenueTotal { get; set; }
        public long AuctionCommission { get; set; }
        public long NetRevenue { get; set; }
        public long MaxPurchaseTotal { get; set; }
        public long LimitPerUnit { get; set; }
        public long NetProfit { get; set; }
    }

    public sealed class XtraMarketSnapshot
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public int OffersCount { get; set; }
        public int SingleOffersCount { get; set; }
        public int BulkOffersCount { get; set; }
        public long MinOfferUnitPrice { get; set; }
        public long MinSingleUnitPrice { get; set; }
        public long MinBulkUnitPrice { get; set; }
        public int SalesCount { get; set; }
        public long AverageSaleUnitPrice { get; set; }
        public long MedianSaleUnitPrice { get; set; }
        public long EffectiveMarketPrice { get; set; }
        public string OffersUpdatedText { get; set; }
        public string LastSaleTimeText { get; set; }
    }

    public static class XtraCalculatorService
    {
        public static XtraCalcResult Calculate(int lotSize, long saleUnitPrice, double commissionPct, double targetProfitPct)
        {
            int qty = Math.Max(1, lotSize);
            long unitSale = Math.Max(0, saleUnitPrice);
            double comm = Math.Max(0.0, Math.Min(50.0, commissionPct));
            double profit = Math.Max(0.0, Math.Min(500.0, targetProfitPct));

            long saleTotal = unitSale * qty;
            long fee = (long)Math.Round(saleTotal * (comm / 100.0), MidpointRounding.AwayFromZero);
            long netRev = Math.Max(0, saleTotal - fee);

            // Profit is % of purchase sum, with commission already accounted for
            double divisor = 1.0 + (profit / 100.0);
            long maxPurchase = divisor > 0 ? (long)Math.Round(netRev / divisor, MidpointRounding.AwayFromZero) : netRev;
            long limitPerUnit = (long)Math.Round((double)maxPurchase / qty, MidpointRounding.AwayFromZero);
            long netProfit = netRev - maxPurchase;

            return new XtraCalcResult
            {
                LotSize = qty,
                SaleUnitPrice = unitSale,
                CommissionPct = comm,
                TargetProfitPct = profit,
                SaleRevenueTotal = saleTotal,
                AuctionCommission = fee,
                NetRevenue = netRev,
                MaxPurchaseTotal = maxPurchase,
                LimitPerUnit = limitPerUnit,
                NetProfit = netProfit
            };
        }

        public static long ComputeNextBid(long currentBid)
        {
            if (currentBid <= 0) return 1;
            long step = (long)Math.Round(currentBid * 0.02, MidpointRounding.AwayFromZero);
            return currentBid + Math.Max(1, step);
        }

        public static XtraMarketSnapshot BuildMarketSnapshot(LotsFetchResult lotsRes, HistoryFetchResult histRes)
        {
            var snap = new XtraMarketSnapshot();
            if (lotsRes != null && !lotsRes.Success && (histRes == null || !histRes.Success))
            {
                snap.Success = false;
                snap.ErrorMessage = lotsRes.ErrorMessage ?? "Ошибка запроса к EXBO API";
                return snap;
            }

            snap.Success = true;
            long minOffer = long.MaxValue;
            long minSingle = long.MaxValue;
            long minBulk = long.MaxValue;
            if (lotsRes != null && lotsRes.Success && lotsRes.Lots != null)
            {
                foreach (AuctionLot l in lotsRes.Lots)
                {
                    if (l.BuyoutPrice > 0 && l.Amount > 0)
                    {
                        snap.OffersCount++;
                        long unit = (long)Math.Round((double)l.BuyoutPrice / l.Amount, MidpointRounding.AwayFromZero);
                        if (unit > 0)
                        {
                            if (unit < minOffer) minOffer = unit;
                            if (l.Amount == 1)
                            {
                                snap.SingleOffersCount++;
                                if (unit < minSingle) minSingle = unit;
                            }
                            else
                            {
                                snap.BulkOffersCount++;
                                if (unit < minBulk) minBulk = unit;
                            }
                        }
                    }
                }
            }
            snap.MinOfferUnitPrice = minOffer == long.MaxValue ? 0 : minOffer;
            snap.MinSingleUnitPrice = minSingle == long.MaxValue ? 0 : minSingle;
            snap.MinBulkUnitPrice = minBulk == long.MaxValue ? 0 : minBulk;
            snap.OffersUpdatedText = DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture);

            var saleUnits = new List<long>();
            long saleSum = 0;
            string latestSaleIso = "";
            if (histRes != null && histRes.Success && histRes.Sales != null)
            {
                foreach (AuctionSaleEntry s in histRes.Sales)
                {
                    if (s.Price > 0 && s.Amount > 0)
                    {
                        long u = (long)Math.Round((double)s.Price / s.Amount, MidpointRounding.AwayFromZero);
                        saleUnits.Add(u);
                        saleSum += u;
                        if (string.IsNullOrEmpty(latestSaleIso) && !string.IsNullOrEmpty(s.Time))
                            latestSaleIso = s.Time;
                    }
                }
            }
            snap.SalesCount = saleUnits.Count;
            if (saleUnits.Count > 0)
            {
                snap.AverageSaleUnitPrice = (long)Math.Round((double)saleSum / saleUnits.Count, MidpointRounding.AwayFromZero);
                saleUnits.Sort();
                snap.MedianSaleUnitPrice = saleUnits[saleUnits.Count / 2];
            }
            snap.LastSaleTimeText = FormatLocalTime(latestSaleIso);

            // Conservative reference: lowest of (single offer min, avg sale, median sale)
            long refSale = snap.AverageSaleUnitPrice > 0 && snap.MedianSaleUnitPrice > 0
                ? Math.Min(snap.AverageSaleUnitPrice, snap.MedianSaleUnitPrice)
                : (snap.AverageSaleUnitPrice > 0 ? snap.AverageSaleUnitPrice : snap.MedianSaleUnitPrice);

            if (snap.MinSingleUnitPrice > 0 && refSale > 0)
                snap.EffectiveMarketPrice = Math.Min(snap.MinSingleUnitPrice, refSale);
            else if (snap.MinOfferUnitPrice > 0 && refSale > 0)
                snap.EffectiveMarketPrice = Math.Min(snap.MinOfferUnitPrice, refSale);
            else
                snap.EffectiveMarketPrice = refSale > 0 ? refSale : snap.MinOfferUnitPrice;

            return snap;
        }

        public static double CalculateExpectedProfitPct(long buyUnitPrice, long saleRefUnitPrice, double commissionPct)
        {
            if (buyUnitPrice <= 0 || saleRefUnitPrice <= 0) return 0.0;
            double net = saleRefUnitPrice * (1.0 - commissionPct / 100.0);
            return ((net - buyUnitPrice) / buyUnitPrice) * 100.0;
        }

        private static string FormatLocalTime(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return "—";
            DateTime dt;
            if (DateTime.TryParse(iso, null, DateTimeStyles.AdjustToUniversal, out dt))
                return dt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
            return "—";
        }

        public static string FormatRub(long amount)
        {
            var nfi = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
            nfi.NumberGroupSeparator = " ";
            return amount.ToString("#,0", nfi) + " ₽";
        }
    }
}
