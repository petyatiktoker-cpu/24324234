using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace StalcraftAuctionHelper
{
    public sealed class ProfitAnalysis
    {
        public string ItemId { get; set; }
        public string ItemName { get; set; }
        public int? Quality { get; set; }
        public string QualityName { get; set; }
        public long Amount { get; set; }
        public long LotBuyoutPrice { get; set; }
        public long CurrentPrice { get; set; }
        public decimal BuyPricePerUnit { get; set; }
        public decimal RetailPricePerUnit { get; set; }
        public decimal CommissionPercent { get; set; }
        public decimal GrossRevenue { get; set; }
        public decimal CommissionFee { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal NetRevenuePerUnit { get; set; }
        public decimal NetProfit { get; set; }
        public decimal ProfitPerUnit { get; set; }
        public decimal RoiPercent { get; set; }
        public decimal BreakEvenPricePerUnit { get; set; }
        public string EndTime { get; set; }
    }

    public static class ProfitCalculator
    {
        public static string FormatQuality(int? qlt)
        {
            if (!qlt.HasValue) return "—";
            switch (qlt.Value)
            {
                case 0: return "Обычный";
                case 1: return "Зелёный";
                case 2: return "Синий";
                case 3: return "Фиолет.";
                case 4: return "Красный";
                case 5: return "Золотой";
                default: return "Q" + qlt.Value;
            }
        }

        public static ProfitAnalysis Analyze(
            string itemId,
            string itemName,
            long amount,
            long lotBuyoutPrice,
            long currentPrice,
            decimal retailPricePerUnit,
            decimal commissionPercent,
            string endTime,
            int? quality = null)
        {
            long safeAmount = amount > 0 ? amount : 1;
            decimal feeRate = Math.Max(0m, Math.Min(99m, commissionPercent)) / 100m;
            decimal keepRate = 1m - feeRate;

            decimal buyPerUnit = (decimal)lotBuyoutPrice / safeAmount;
            decimal grossRevenue = retailPricePerUnit * safeAmount;
            decimal commissionFee = grossRevenue * feeRate;
            decimal netRevenue = grossRevenue - commissionFee;
            decimal netRevPerUnit = retailPricePerUnit * keepRate;
            decimal netProfit = netRevenue - lotBuyoutPrice;
            decimal profitPerUnit = netProfit / safeAmount;
            decimal roi = lotBuyoutPrice > 0 ? (netProfit / lotBuyoutPrice) * 100m : 0m;
            decimal breakEven = keepRate > 0 ? (buyPerUnit / keepRate) : 0m;

            return new ProfitAnalysis
            {
                ItemId = itemId ?? "",
                ItemName = itemName ?? "",
                Quality = quality,
                QualityName = FormatQuality(quality),
                Amount = safeAmount,
                LotBuyoutPrice = lotBuyoutPrice,
                CurrentPrice = currentPrice,
                BuyPricePerUnit = buyPerUnit,
                RetailPricePerUnit = retailPricePerUnit,
                CommissionPercent = commissionPercent,
                GrossRevenue = grossRevenue,
                CommissionFee = commissionFee,
                NetRevenue = netRevenue,
                NetRevenuePerUnit = netRevPerUnit,
                NetProfit = netProfit,
                ProfitPerUnit = profitPerUnit,
                RoiPercent = roi,
                BreakEvenPricePerUnit = breakEven,
                EndTime = endTime ?? ""
            };
        }

        public static string FormatRub(decimal value)
        {
            return string.Format(CultureInfo.GetCultureInfo("ru-RU"), "{0:N0} ₽", Math.Round(value));
        }

        public static string FormatSignedRub(decimal value)
        {
            decimal rounded = Math.Round(value);
            string prefix = rounded > 0 ? "+" : "";
            return prefix + string.Format(CultureInfo.GetCultureInfo("ru-RU"), "{0:N0} ₽", rounded);
        }
    }

    public sealed class WatchlistEntry
    {
        public string ItemId { get; set; }
        public string ItemName { get; set; }
        public int MinAmount { get; set; }
        public decimal MinUnitPrice { get; set; }
        public decimal RetailPrice { get; set; }
        public decimal CommissionPercent { get; set; }
        public bool AutoRetailFrom1x { get; set; }
        public int QualityFilter { get; set; } // -1 = any, 0..5 = specific qlt

        public WatchlistEntry()
        {
            QualityFilter = -1;
        }

        public string DisplayText
        {
            get
            {
                string retail = AutoRetailFrom1x ? "Авто 1x" : ProfitCalculator.FormatRub(RetailPrice);
                string qlt = QualityFilter >= 0 ? (" [" + ProfitCalculator.FormatQuality(QualityFilter) + "]") : "";
                return string.Format("{0}{1} ({2}) | от {3} шт | {4}", ItemName, qlt, ItemId, MinAmount, retail);
            }
        }
    }

    public static class WatchlistStorage
    {
        public static string DefaultPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "watchlist.ini"); }
        }

        public static List<WatchlistEntry> Load(string path = null)
        {
            var list = new List<WatchlistEntry>();
            string target = path ?? DefaultPath;
            if (!File.Exists(target)) return list;

            try
            {
                foreach (string line in File.ReadAllLines(target, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] parts = line.Split('|');
                    if (parts.Length < 5) continue;

                    int minAmt;
                    decimal retail;
                    decimal comm;
                    bool auto1x = false;
                    int qltFilter = -1;
                    decimal minUnit = 0m;

                    if (!int.TryParse(parts[2], out minAmt)) minAmt = 1;
                    if (!decimal.TryParse(parts[3], NumberStyles.Any, CultureInfo.InvariantCulture, out retail)) retail = 0;
                    if (!decimal.TryParse(parts[4], NumberStyles.Any, CultureInfo.InvariantCulture, out comm)) comm = 5.0m;
                    if (parts.Length >= 6) bool.TryParse(parts[5], out auto1x);
                    if (parts.Length >= 7) int.TryParse(parts[6], out qltFilter);
                    if (parts.Length >= 8) decimal.TryParse(parts[7], NumberStyles.Any, CultureInfo.InvariantCulture, out minUnit);

                    list.Add(new WatchlistEntry
                    {
                        ItemId = parts[0].Trim(),
                        ItemName = parts[1].Trim(),
                        MinAmount = Math.Max(1, minAmt),
                        MinUnitPrice = Math.Max(0, minUnit),
                        RetailPrice = Math.Max(0, retail),
                        CommissionPercent = Math.Max(0, Math.Min(99m, comm)),
                        AutoRetailFrom1x = auto1x,
                        QualityFilter = qltFilter
                    });
                }
            }
            catch
            {
            }

            return list;
        }

        public static void Save(IEnumerable<WatchlistEntry> items, string path = null)
        {
            string target = path ?? DefaultPath;
            try
            {
                var lines = new List<string>();
                foreach (WatchlistEntry item in items)
                {
                    string safeName = (item.ItemName ?? item.ItemId ?? "").Replace("|", "/");
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
                        item.ItemId, safeName, item.MinAmount, item.RetailPrice, item.CommissionPercent, item.AutoRetailFrom1x, item.QualityFilter, item.MinUnitPrice));
                }
                File.WriteAllLines(target, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }
        }
    }
}
