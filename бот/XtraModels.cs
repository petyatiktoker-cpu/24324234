using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace StalcraftAuctionHelper
{
    public enum XtraBotWorkMode
    {
        Observation,
        AutoBuy
    }

    public enum XtraBidWorkMode
    {
        ObserveWithoutClicks,
        AutoOutbid
    }

    public sealed class XtraBuyItem
    {
        public string CatalogItemId { get; set; }
        public string Name { get; set; }
        public bool Enabled { get; set; }
        public long SinglePriceLimit { get; set; }
        public long BulkPriceLimit { get; set; }
        public int MinStack { get; set; }
        public int MaxStack { get; set; }
        public string IconKind { get; set; } // "gear", "wrench", "cube", "box"

        // Cached market analysis from EXBO API
        public long MarketMinSinglePrice { get; set; }
        public long MarketMinBulkUnitPrice { get; set; }
        public long MarketAvgSalePrice { get; set; }
        public string MarketUpdatedAt { get; set; }
    }

    public sealed class XtraCalibration
    {
        // Normalized 0..1 coordinates for multi-resolution compatibility (1920x1080, 2560x1440, etc.)
        public double TableX { get; set; }
        public double TableY { get; set; }
        public double TableW { get; set; }
        public double TableH { get; set; }

        public double SearchInputX { get; set; }
        public double SearchInputY { get; set; }
        public double SearchBtnX { get; set; }
        public double SearchBtnY { get; set; }
        public double BuyoutFilterX { get; set; }
        public double BuyoutFilterY { get; set; }
        public double BuyoutSortHeaderX { get; set; }
        public double BuyoutSortHeaderY { get; set; }

        public double BuyoutBtnX { get; set; }
        public double BuyoutBtnY { get; set; }
        public double MakeBidBtnX { get; set; }
        public double MakeBidBtnY { get; set; }
        public double BidInputX { get; set; }
        public double BidInputY { get; set; }
        public double ConfirmOkX { get; set; }
        public double ConfirmOkY { get; set; }
        public double NextPageBtnX { get; set; }
        public double NextPageBtnY { get; set; }
        public double DrawerOffsetY { get; set; }

        public XtraCalibration()
        {
            ResetDefaults();
        }

        public void ResetDefaults()
        {
            // Calibrated for full-screen 16:9 STALCRAFT PDA auction interface (e.g. 1920x1080 / 2000x1120)
            TableX = 0.440;
            TableY = 0.340;
            TableW = 0.285;
            TableH = 0.398;

            SearchInputX = 0.638;
            SearchInputY = 0.315;
            SearchBtnX = 0.696;
            SearchBtnY = 0.315;
            BuyoutFilterX = 0.670;
            BuyoutFilterY = 0.284;
            BuyoutSortHeaderX = 0.680;
            BuyoutSortHeaderY = 0.352;

            BuyoutBtnX = 0.696;
            BuyoutBtnY = 0.439;
            MakeBidBtnX = 0.624;
            MakeBidBtnY = 0.439;
            BidInputX = 0.558;
            BidInputY = 0.439;
            ConfirmOkX = 0.500;
            ConfirmOkY = 0.534;
            NextPageBtnX = 0.675;
            NextPageBtnY = 0.720;
            DrawerOffsetY = 0.036;
        }
    }

    public sealed class XtraBotSettings
    {
        // Work mode
        public XtraBotWorkMode WorkMode { get; set; }

        // Lot search filters
        public bool SingleLots { get; set; }
        public bool BulkLots { get; set; }
        public bool PageSampling { get; set; }
        public bool SortByBuyout { get; set; }
        public bool EnableWithBuyout { get; set; }
        public int PageLimit { get; set; }
        public int ScrollPositions { get; set; }
        public int ScrollTicksPerStep { get; set; }
        public bool ClickConfirmDialog { get; set; }
        public bool SearchUseUnicode { get; set; }
        public bool SortDescendingSingleClick { get; set; }
        public bool AutoApplyCommissionCheck { get; set; }
        public bool IncludeBidsInAuctionCheck { get; set; }

        // External hints
        public bool UseExternalMonitor { get; set; }
        public string ExternalMonitorPath { get; set; }

        // Session
        public long SessionBudget { get; set; }
        public int StartDelaySec { get; set; }
        public decimal CycleDelaySec { get; set; }

        // Delays (sec)
        public decimal MouseClickDelaySec { get; set; }
        public decimal ActionDelaySec { get; set; }
        public decimal ScrollDelaySec { get; set; }
        public decimal InputDelaySec { get; set; }
        public decimal SearchRefreshDelaySec { get; set; }

        // Calculator defaults
        public double CommissionPct { get; set; }
        public double TargetProfitPct { get; set; }
        public int CalcLotSize { get; set; }
        public bool CalcUseMarketPrice { get; set; }
        public long CalcCustomSalePrice { get; set; }

        // Frame Calibration
        public XtraCalibration Calibration { get; set; }

        public XtraBotSettings()
        {
            Calibration = new XtraCalibration();
            ResetDefaults();
        }

        public void ResetDefaults()
        {
            WorkMode = XtraBotWorkMode.AutoBuy;
            SingleLots = true;
            BulkLots = true;
            PageSampling = false;
            SortByBuyout = true;
            EnableWithBuyout = true;
            PageLimit = 20;
            ScrollPositions = 6;
            ScrollTicksPerStep = 12;
            ClickConfirmDialog = true;
            SearchUseUnicode = false;
            SortDescendingSingleClick = false;
            AutoApplyCommissionCheck = true;
            IncludeBidsInAuctionCheck = true;

            UseExternalMonitor = false;
            ExternalMonitorPath = "data/legacy/live_targets.json";

            SessionBudget = 1500000;
            StartDelaySec = 5;
            CycleDelaySec = 3.00m;

            MouseClickDelaySec = 0.15m;
            ActionDelaySec = 0.20m;
            ScrollDelaySec = 0.05m;
            InputDelaySec = 0.15m;
            SearchRefreshDelaySec = 0.20m;

            CommissionPct = 5.0;
            TargetProfitPct = 15.0;
            CalcLotSize = 1;
            CalcUseMarketPrice = true;
            CalcCustomSalePrice = 65650;

            if (Calibration == null) Calibration = new XtraCalibration();
            Calibration.ResetDefaults();
        }
    }

    public sealed class XtraJournalEntry
    {
        public DateTime Timestamp { get; set; }
        public string Kind { get; set; } // "Покупка", "Совпадение", "Ставка", "Бот", "Скан"
        public string ItemName { get; set; }
        public int Quantity { get; set; }
        public long TotalPrice { get; set; }
        public long UnitPrice { get; set; }
        public string Message { get; set; }
    }

    public sealed class XtraBidSession
    {
        public string LotName { get; set; }
        public string CatalogItemId { get; set; }
        public int SelectedLotIndex { get; set; }
        public int Quantity { get; set; }
        public string TimeLeft { get; set; }
        public long CurrentBid { get; set; }
        public long NextBid { get; set; }
        public long BuyoutPrice { get; set; }
        public long MyLastBid { get; set; }
        public long MaxBidLimit { get; set; }
        public string SourceLabel { get; set; }
        public XtraBidWorkMode Mode { get; set; }
        public bool IsFromScreenshot { get; set; }

        public bool IsLeading
        {
            get { return MyLastBid > 0 && CurrentBid > 0 && MyLastBid >= CurrentBid; }
        }

        public string PositionText
        {
            get
            {
                if (MyLastBid <= 0) return "Ставка не задана";
                return IsLeading ? "Лидируете" : "Перебили";
            }
        }
    }

    public sealed class RecognizedLot
    {
        public int Number { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public long BidPrice { get; set; }
        public long BuyoutPrice { get; set; }
        public double UnitPrice { get { return Quantity > 0 ? (double)BuyoutPrice / Quantity : BuyoutPrice; } }
        public string TimeLeft { get; set; }
        public int RowLeft { get; set; }
        public int RowTop { get; set; }
        public int RowWidth { get; set; }
        public int RowHeight { get; set; }
        public bool IsMatch { get; set; }
        public string MatchReason { get; set; }
    }

    public sealed class RecognizedFrameResult
    {
        public List<RecognizedLot> Lots { get; private set; }
        public Dictionary<int, System.Drawing.Point> PageButtonCoords { get; private set; }
        public bool HasNextArrow { get; set; }
        public int ImageWidth { get; set; }
        public int ImageHeight { get; set; }
        public int CurrentPage { get; set; }
        public int VisiblePages { get; set; }
        public string SortingLabel { get; set; }
        public int MatchCount { get; set; }
        public string RawDebugText { get; set; }

        public RecognizedFrameResult()
        {
            Lots = new List<RecognizedLot>();
            PageButtonCoords = new Dictionary<int, System.Drawing.Point>();
            CurrentPage = 1;
            VisiblePages = 1;
            SortingLabel = "Сортировка не определена";
        }
    }

    public sealed class ExternalMonitorTarget
    {
        public string name { get; set; }
        public long? single_limit { get; set; }
        public long? bulk_limit { get; set; }
        public int? priority { get; set; }
        public bool? enabled { get; set; }
    }

    public static class XtraStorage
    {
        public static string SettingsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "xtra_settings.json"); }
        }

        public static string ItemsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "xtra_items.json"); }
        }

        public static string JournalPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "xtra_journal.json"); }
        }

        public static XtraBotSettings LoadSettings(string path = null)
        {
            string target = path ?? SettingsPath;
            var def = new XtraBotSettings();
            if (!File.Exists(target))
            {
                SaveSettings(def, target);
                return def;
            }

            try
            {
                string json = File.ReadAllText(target, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                var loaded = ser.Deserialize<XtraBotSettings>(json);
                if (loaded != null)
                {
                    if (loaded.Calibration == null) loaded.Calibration = new XtraCalibration();
                    if (loaded.Calibration.DrawerOffsetY <= 0.005 || loaded.Calibration.DrawerOffsetY > 0.25)
                        loaded.Calibration.DrawerOffsetY = 0.044;
                    if (loaded.PageLimit <= 0) loaded.PageLimit = 20;
                    if (loaded.ScrollPositions <= 0) loaded.ScrollPositions = 6;
                    if (loaded.ScrollTicksPerStep <= 0) loaded.ScrollTicksPerStep = 12;
                    if (json.IndexOf("\"ClickConfirmDialog\"", StringComparison.OrdinalIgnoreCase) < 0)
                        loaded.ClickConfirmDialog = true;
                    if (string.IsNullOrWhiteSpace(loaded.ExternalMonitorPath))
                        loaded.ExternalMonitorPath = "data/legacy/live_targets.json";
                    return loaded;
                }
            }
            catch
            {
            }
            return def;
        }

        public static void SaveSettings(XtraBotSettings settings, string path = null)
        {
            string target = path ?? SettingsPath;
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(target, ser.Serialize(settings ?? new XtraBotSettings()), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static List<XtraBuyItem> LoadItems(ItemDatabaseService db, string path = null)
        {
            string target = path ?? ItemsPath;
            if (File.Exists(target))
            {
                try
                {
                    string json = File.ReadAllText(target, Encoding.UTF8);
                    var ser = new JavaScriptSerializer();
                    var list = ser.Deserialize<List<XtraBuyItem>>(json);
                    if (list != null && list.Count > 0) return list;
                }
                catch
                {
                }
            }

            // Starter list matching Screenshot 1
            var defaults = new List<XtraBuyItem>
            {
                MakeDefault(db, "Продвинутые запчасти", true, 54500, 52000, 5, 50, "gear"),
                MakeDefault(db, "Стандартные запчасти", true, 12500, 11900, 10, 100, "gear"),
                MakeDefault(db, "Продвинутые инструменты", true, 42500, 40800, 5, 30, "wrench"),
                MakeDefault(db, "Стандартные инструменты", true, 14800, 13500, 10, 50, "wrench"),
                MakeDefault(db, "Аномальная пыль", true, 680, 620, 50, 500, "cube"),
                MakeDefault(db, "Алюминиевый кабель", false, 8500, 7900, 10, 100, "box")
            };
            SaveItems(defaults, target);
            return defaults;
        }

        private static XtraBuyItem MakeDefault(ItemDatabaseService db, string name, bool en, long singleLim, long bulkLim, int minS, int maxS, string iconKind)
        {
            CatalogItem ci = db != null ? db.FindByName(name) : null;
            return new XtraBuyItem
            {
                CatalogItemId = ci != null ? ci.Id : "",
                Name = name,
                Enabled = en,
                SinglePriceLimit = singleLim,
                BulkPriceLimit = bulkLim,
                MinStack = minS,
                MaxStack = maxS,
                IconKind = iconKind
            };
        }

        public static void SaveItems(IList<XtraBuyItem> items, string path = null)
        {
            string target = path ?? ItemsPath;
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(target, ser.Serialize(items ?? new List<XtraBuyItem>()), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static List<XtraJournalEntry> LoadJournal(string path = null)
        {
            string target = path ?? JournalPath;
            if (!File.Exists(target)) return new List<XtraJournalEntry>();
            try
            {
                string json = File.ReadAllText(target, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                var list = ser.Deserialize<List<XtraJournalEntry>>(json);
                if (list != null) return list;
            }
            catch
            {
            }
            return new List<XtraJournalEntry>();
        }

        public static void SaveJournal(IList<XtraJournalEntry> entries, string path = null)
        {
            string target = path ?? JournalPath;
            try
            {
                var ser = new JavaScriptSerializer();
                var trimmed = new List<XtraJournalEntry>();
                if (entries != null)
                {
                    int lim = Math.Min(300, entries.Count);
                    for (int i = 0; i < lim; i++) trimmed.Add(entries[i]);
                }
                File.WriteAllText(target, ser.Serialize(trimmed), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static List<ExternalMonitorTarget> LoadExternalMonitor(string relOrAbsPath)
        {
            var result = new List<ExternalMonitorTarget>();
            if (string.IsNullOrWhiteSpace(relOrAbsPath)) return result;
            string full = Path.IsPathRooted(relOrAbsPath)
                ? relOrAbsPath
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relOrAbsPath);
            if (!File.Exists(full)) return result;
            try
            {
                string json = File.ReadAllText(full, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                var list = ser.Deserialize<List<ExternalMonitorTarget>>(json);
                if (list != null) return list;
            }
            catch
            {
            }
            return result;
        }
    }
}
