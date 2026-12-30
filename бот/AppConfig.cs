using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace StalcraftAuctionHelper
{
    public sealed class AppConfig
    {
        // Auto-clicker settings
        public int SendX { get; set; }
        public int SendY { get; set; }
        public int OkX { get; set; }
        public int OkY { get; set; }
        public decimal OkDelaySec { get; set; }
        public decimal CycleDelaySec { get; set; }
        public int MaxCycles { get; set; }
        public bool TopMost { get; set; }
        public bool HotkeysEnabled { get; set; }
        public bool UseJitter { get; set; }

        // Scanner & Profit settings
        public string ScanItemId { get; set; }
        public string ScanItemName { get; set; }
        public int ScanQualityFilter { get; set; }
        public int ScanMinAmount { get; set; }
        public decimal ScanMinUnitPrice { get; set; }
        public decimal ScanRetailPrice { get; set; }
        public decimal ScanCommissionPct { get; set; }
        public decimal ScanMinProfit { get; set; }
        public bool ScanAutoRetail { get; set; }
        public bool ScanOnlyBuyout { get; set; }
        public int ScanIntervalSec { get; set; }
        public bool ScanSoundAlert { get; set; }

        // Overlay settings
        public int OverlayOpacityPct { get; set; }
        public int OverlayX { get; set; }
        public int OverlayY { get; set; }

        // Chat advertiser settings
        public decimal ChatCooldownSec { get; set; }
        public int ChatOpenDelayMs { get; set; }
        public int ChatPasteDelayMs { get; set; }
        public int ChatMaxMessages { get; set; }
        public bool ChatUseClipboard { get; set; }
        public bool ChatRotateLines { get; set; }
        public bool ChatJitter { get; set; }
        public bool ChatAttachSquad { get; set; }
        public int ChatSquadSpaces { get; set; }
        public int ChatTabDelayMs { get; set; }
        public int SquadBtnX { get; set; }
        public int SquadBtnY { get; set; }
        public string ChatMessageText { get; set; }

        // Trade auto-pricer settings
        public int TradeAmountX { get; set; }
        public int TradeAmountY { get; set; }
        public int TradeConfirmX { get; set; }
        public int TradeConfirmY { get; set; }
        public int TradeStepDelayMs { get; set; }
        public bool TradeAutoApplySum { get; set; }
        public bool TradeScrollLongList { get; set; }

        // API settings
        public bool ApiUseProduction { get; set; }
        public string ApiRegion { get; set; }
        public string ApiBearerToken { get; set; }
        public string ApiClientId { get; set; }
        public string ApiClientSecret { get; set; }

        public static string DefaultPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini"); }
        }

        public static string ChatMessagePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "chat_ad.txt"); }
        }

        public AppConfig()
        {
            OkDelaySec = 0.7m;
            CycleDelaySec = 6.0m;
            MaxCycles = 0;
            TopMost = false;
            HotkeysEnabled = true;
            UseJitter = false;

            ScanItemId = "dm6l2";
            ScanItemName = "Протоартефакт";
            ScanQualityFilter = -1; // Любая редкость по умолчанию
            ScanMinAmount = 50;
            ScanMinUnitPrice = 20000m;
            ScanRetailPrice = 37000m;
            ScanCommissionPct = 5.0m;
            ScanMinProfit = 0m;
            ScanAutoRetail = false;
            ScanOnlyBuyout = true;
            ScanIntervalSec = 15;
            ScanSoundAlert = true;

            OverlayOpacityPct = 88;
            OverlayX = 24;
            OverlayY = 24;

            ApiUseProduction = true;
            ApiRegion = "RU";
            ApiBearerToken = "";
            ApiClientId = "";
            ApiClientSecret = "";

            ChatCooldownSec = 32.0m;
            ChatOpenDelayMs = 180;
            ChatPasteDelayMs = 120;
            ChatMaxMessages = 0;
            ChatUseClipboard = true;
            ChatRotateLines = false;
            ChatJitter = false;
            ChatAttachSquad = true;
            ChatSquadSpaces = 5;
            ChatTabDelayMs = 220;
            ChatMessageText = "Скупаю синие протоартефакты оптом от 50 шт, предложения в ЛС!";

            TradeStepDelayMs = 120;
            TradeAutoApplySum = true;
            TradeScrollLongList = false;

            ResetCoordsToPrimaryScreen();
        }

        public void ResetCoordsToPrimaryScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            SendX = (int)Math.Round(bounds.Width * 0.413);
            SendY = (int)Math.Round(bounds.Height * 0.828);
            OkX = (int)Math.Round(bounds.Width * 0.500);
            OkY = (int)Math.Round(bounds.Height * 0.534);
            ResetSquadCoordsToPrimaryScreen();
            ResetTradeCoordsToPrimaryScreen();
        }

        public void ResetSquadCoordsToPrimaryScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            SquadBtnX = (int)Math.Round(bounds.Width * 0.312);
            SquadBtnY = (int)Math.Round(bounds.Height * 0.852);
        }

        public void ResetTradeCoordsToPrimaryScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            TradeAmountX = (int)Math.Round(bounds.Width * 0.394);
            TradeAmountY = (int)Math.Round(bounds.Height * 0.149);
            TradeConfirmX = (int)Math.Round(bounds.Width * 0.4695);
            TradeConfirmY = (int)Math.Round(bounds.Height * 0.149);
        }

        public void Save(string path = null)
        {
            string target = path ?? DefaultPath;
            try
            {
                var lines = new[]
                {
                    "SendX=" + SendX.ToString(CultureInfo.InvariantCulture),
                    "SendY=" + SendY.ToString(CultureInfo.InvariantCulture),
                    "OkX=" + OkX.ToString(CultureInfo.InvariantCulture),
                    "OkY=" + OkY.ToString(CultureInfo.InvariantCulture),
                    "OkDelaySec=" + OkDelaySec.ToString(CultureInfo.InvariantCulture),
                    "CycleDelaySec=" + CycleDelaySec.ToString(CultureInfo.InvariantCulture),
                    "MaxCycles=" + MaxCycles.ToString(CultureInfo.InvariantCulture),
                    "TopMost=" + TopMost,
                    "Hotkeys=" + HotkeysEnabled,
                    "Jitter=" + UseJitter,

                    "ScanItemId=" + (ScanItemId ?? ""),
                    "ScanItemName=" + (ScanItemName ?? ""),
                    "ScanQualityFilter=" + ScanQualityFilter.ToString(CultureInfo.InvariantCulture),
                    "ScanMinAmount=" + ScanMinAmount.ToString(CultureInfo.InvariantCulture),
                    "ScanMinUnitPrice=" + ScanMinUnitPrice.ToString(CultureInfo.InvariantCulture),
                    "ScanRetailPrice=" + ScanRetailPrice.ToString(CultureInfo.InvariantCulture),
                    "ScanCommissionPct=" + ScanCommissionPct.ToString(CultureInfo.InvariantCulture),
                    "ScanMinProfit=" + ScanMinProfit.ToString(CultureInfo.InvariantCulture),
                    "ScanAutoRetail=" + ScanAutoRetail,
                    "ScanOnlyBuyout=" + ScanOnlyBuyout,
                    "ScanIntervalSec=" + ScanIntervalSec.ToString(CultureInfo.InvariantCulture),
                    "ScanSoundAlert=" + ScanSoundAlert,

                    "OverlayOpacityPct=" + OverlayOpacityPct.ToString(CultureInfo.InvariantCulture),
                    "OverlayX=" + OverlayX.ToString(CultureInfo.InvariantCulture),
                    "OverlayY=" + OverlayY.ToString(CultureInfo.InvariantCulture),

                    "ApiUseProduction=" + ApiUseProduction,
                    "ApiRegion=" + (ApiRegion ?? "RU"),
                    "ApiBearerToken=" + (ApiBearerToken ?? ""),
                    "ApiClientId=" + (ApiClientId ?? ""),
                    "ApiClientSecret=" + (ApiClientSecret ?? ""),

                    "ChatCooldownSec=" + ChatCooldownSec.ToString(CultureInfo.InvariantCulture),
                    "ChatOpenDelayMs=" + ChatOpenDelayMs.ToString(CultureInfo.InvariantCulture),
                    "ChatPasteDelayMs=" + ChatPasteDelayMs.ToString(CultureInfo.InvariantCulture),
                    "ChatMaxMessages=" + ChatMaxMessages.ToString(CultureInfo.InvariantCulture),
                    "ChatUseClipboard=" + ChatUseClipboard,
                    "ChatRotateLines=" + ChatRotateLines,
                    "ChatJitter=" + ChatJitter,
                    "ChatAttachSquad=" + ChatAttachSquad,
                    "ChatSquadSpaces=" + ChatSquadSpaces.ToString(CultureInfo.InvariantCulture),
                    "ChatTabDelayMs=" + ChatTabDelayMs.ToString(CultureInfo.InvariantCulture),
                    "SquadBtnX=" + SquadBtnX.ToString(CultureInfo.InvariantCulture),
                    "SquadBtnY=" + SquadBtnY.ToString(CultureInfo.InvariantCulture),

                    "TradeAmountX=" + TradeAmountX.ToString(CultureInfo.InvariantCulture),
                    "TradeAmountY=" + TradeAmountY.ToString(CultureInfo.InvariantCulture),
                    "TradeConfirmX=" + TradeConfirmX.ToString(CultureInfo.InvariantCulture),
                    "TradeConfirmY=" + TradeConfirmY.ToString(CultureInfo.InvariantCulture),
                    "TradeStepDelayMs=" + TradeStepDelayMs.ToString(CultureInfo.InvariantCulture),
                    "TradeAutoApplySum=" + TradeAutoApplySum,
                    "TradeScrollLongList=" + TradeScrollLongList
                };
                File.WriteAllLines(target, lines, Encoding.UTF8);
                if (path == null) File.WriteAllText(ChatMessagePath, ChatMessageText ?? "", Encoding.UTF8);
            }
            catch
            {
                // Ignore non-fatal config write errors
            }
        }

        public static AppConfig Load(string path = null)
        {
            var cfg = new AppConfig();
            string target = path ?? DefaultPath;
            if (!File.Exists(target)) return cfg;

            try
            {
                foreach (string raw in File.ReadAllLines(target, Encoding.UTF8))
                {
                    int idx = raw.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = raw.Substring(0, idx).Trim();
                    string val = raw.Substring(idx + 1).Trim();

                    int i;
                    decimal d;
                    bool b;

                    switch (key)
                    {
                        case "SendX": if (int.TryParse(val, out i)) cfg.SendX = Clamp(i, 0, 10000); break;
                        case "SendY": if (int.TryParse(val, out i)) cfg.SendY = Clamp(i, 0, 10000); break;
                        case "OkX": if (int.TryParse(val, out i)) cfg.OkX = Clamp(i, 0, 10000); break;
                        case "OkY": if (int.TryParse(val, out i)) cfg.OkY = Clamp(i, 0, 10000); break;
                        case "OkDelaySec": if (TryDec(val, out d)) cfg.OkDelaySec = ClampDec(d, 0.1m, 15.0m); break;
                        case "CycleDelaySec": if (TryDec(val, out d)) cfg.CycleDelaySec = ClampDec(d, 0.5m, 300.0m); break;
                        case "MaxCycles": if (int.TryParse(val, out i)) cfg.MaxCycles = Clamp(i, 0, 10000); break;
                        case "TopMost": if (bool.TryParse(val, out b)) cfg.TopMost = b; break;
                        case "Hotkeys": if (bool.TryParse(val, out b)) cfg.HotkeysEnabled = b; break;
                        case "Jitter": if (bool.TryParse(val, out b)) cfg.UseJitter = b; break;

                        case "ScanItemId":
                        case "ApiItemId":
                            cfg.ScanItemId = val;
                            break;
                        case "ScanItemName": cfg.ScanItemName = val; break;
                        case "ScanQualityFilter": if (int.TryParse(val, out i)) cfg.ScanQualityFilter = Clamp(i, -1, 10); break;
                        case "ScanMinAmount": if (int.TryParse(val, out i)) cfg.ScanMinAmount = Clamp(i, 1, 100000); break;
                        case "ScanMinUnitPrice": if (TryDec(val, out d)) cfg.ScanMinUnitPrice = ClampDec(d, 0m, 1000000000m); break;
                        case "ScanRetailPrice": if (TryDec(val, out d)) cfg.ScanRetailPrice = ClampDec(d, 0m, 1000000000m); break;
                        case "ScanCommissionPct": if (TryDec(val, out d)) cfg.ScanCommissionPct = ClampDec(d, 0m, 50m); break;
                        case "ScanMinProfit": if (TryDec(val, out d)) cfg.ScanMinProfit = ClampDec(d, -1000000000m, 1000000000m); break;
                        case "ScanAutoRetail": if (bool.TryParse(val, out b)) cfg.ScanAutoRetail = b; break;
                        case "ScanOnlyBuyout": if (bool.TryParse(val, out b)) cfg.ScanOnlyBuyout = b; break;
                        case "ScanIntervalSec": if (int.TryParse(val, out i)) cfg.ScanIntervalSec = Clamp(i, 5, 600); break;
                        case "ScanSoundAlert": if (bool.TryParse(val, out b)) cfg.ScanSoundAlert = b; break;

                        case "OverlayOpacityPct": if (int.TryParse(val, out i)) cfg.OverlayOpacityPct = Clamp(i, 45, 100); break;
                        case "OverlayX": if (int.TryParse(val, out i)) cfg.OverlayX = Clamp(i, -2000, 10000); break;
                        case "OverlayY": if (int.TryParse(val, out i)) cfg.OverlayY = Clamp(i, -2000, 10000); break;

                        case "ApiUseProduction": if (bool.TryParse(val, out b)) cfg.ApiUseProduction = b; break;
                        case "ApiRegion": if (!string.IsNullOrEmpty(val)) cfg.ApiRegion = val; break;
                        case "ApiBearerToken": cfg.ApiBearerToken = val; break;
                        case "ApiClientId": cfg.ApiClientId = val; break;
                        case "ApiClientSecret": cfg.ApiClientSecret = val; break;

                        case "ChatCooldownSec": if (TryDec(val, out d)) cfg.ChatCooldownSec = ClampDec(d, 1.0m, 600.0m); break;
                        case "ChatOpenDelayMs": if (int.TryParse(val, out i)) cfg.ChatOpenDelayMs = Clamp(i, 30, 3000); break;
                        case "ChatPasteDelayMs": if (int.TryParse(val, out i)) cfg.ChatPasteDelayMs = Clamp(i, 30, 3000); break;
                        case "ChatMaxMessages": if (int.TryParse(val, out i)) cfg.ChatMaxMessages = Clamp(i, 0, 10000); break;
                        case "ChatUseClipboard": if (bool.TryParse(val, out b)) cfg.ChatUseClipboard = b; break;
                        case "ChatRotateLines": if (bool.TryParse(val, out b)) cfg.ChatRotateLines = b; break;
                        case "ChatJitter": if (bool.TryParse(val, out b)) cfg.ChatJitter = b; break;
                        case "ChatAttachSquad": if (bool.TryParse(val, out b)) cfg.ChatAttachSquad = b; break;
                        case "ChatSquadSpaces": if (int.TryParse(val, out i)) cfg.ChatSquadSpaces = Clamp(i, 0, 50); break;
                        case "ChatTabDelayMs": if (int.TryParse(val, out i)) cfg.ChatTabDelayMs = Clamp(i, 50, 3000); break;
                        case "SquadBtnX": if (int.TryParse(val, out i)) cfg.SquadBtnX = Clamp(i, 0, 10000); break;
                        case "SquadBtnY": if (int.TryParse(val, out i)) cfg.SquadBtnY = Clamp(i, 0, 10000); break;

                        case "TradeAmountX": if (int.TryParse(val, out i)) cfg.TradeAmountX = Clamp(i, 0, 10000); break;
                        case "TradeAmountY": if (int.TryParse(val, out i)) cfg.TradeAmountY = Clamp(i, 0, 10000); break;
                        case "TradeConfirmX": if (int.TryParse(val, out i)) cfg.TradeConfirmX = Clamp(i, 0, 10000); break;
                        case "TradeConfirmY": if (int.TryParse(val, out i)) cfg.TradeConfirmY = Clamp(i, 0, 10000); break;
                        case "TradeStepDelayMs": if (int.TryParse(val, out i)) cfg.TradeStepDelayMs = Clamp(i, 40, 2000); break;
                        case "TradeAutoApplySum": if (bool.TryParse(val, out b)) cfg.TradeAutoApplySum = b; break;
                        case "TradeScrollLongList": if (bool.TryParse(val, out b)) cfg.TradeScrollLongList = b; break;
                    }
                }
            }
            catch
            {
                // Keep defaults on malformed settings file
            }

            try
            {
                if (File.Exists(ChatMessagePath))
                    cfg.ChatMessageText = File.ReadAllText(ChatMessagePath, Encoding.UTF8);
            }
            catch
            {
            }

            return cfg;
        }

        private static bool TryDec(string s, out decimal val)
        {
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out val);
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static decimal ClampDec(decimal value, decimal min, decimal max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
