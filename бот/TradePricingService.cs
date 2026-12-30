using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace StalcraftAuctionHelper
{
    public sealed class TradePriceRule
    {
        public string ItemName { get; set; }
        public long PricePerUnit { get; set; }
        public bool Enabled { get; set; }
    }

    public sealed class TradeLineResult
    {
        public string RawText { get; set; }
        public string ItemName { get; set; }
        public int Quantity { get; set; }
        public TradePriceRule MatchedRule { get; set; }
        public long UnitPrice { get { return MatchedRule != null ? MatchedRule.PricePerUnit : 0; } }
        public long LineTotal { get { return MatchedRule != null ? MatchedRule.PricePerUnit * Quantity : 0; } }
        public bool IsMatched { get { return MatchedRule != null; } }
    }

    public sealed class TradeScanResult
    {
        public List<TradeLineResult> Lines { get; private set; }
        public bool SectionFound { get; set; }
        public bool HasScrollbar { get; set; }
        public long TotalSum { get; set; }
        public int MatchedCount { get; set; }
        public int UnmatchedCount { get; set; }
        public List<string> RawOcrLines { get; private set; }

        public TradeScanResult()
        {
            Lines = new List<TradeLineResult>();
            RawOcrLines = new List<string>();
        }
    }

    public sealed class TradeHistoryEntry
    {
        public DateTime Timestamp { get; set; }
        public long TotalSum { get; set; }
        public int MatchedCount { get; set; }
        public int UnmatchedCount { get; set; }
        public bool AppliedToGame { get; set; }
        public string ItemsSummary { get; set; }
    }

    public static class TradeHistoryStorage
    {
        public static string DefaultPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "trade_history.ini"); }
        }

        public static List<TradeHistoryEntry> Load(string path = null)
        {
            string target = path ?? DefaultPath;
            var list = new List<TradeHistoryEntry>();
            if (!File.Exists(target)) return list;

            try
            {
                foreach (string raw in File.ReadAllLines(target, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                    string[] parts = raw.Split(new[] { '|' }, 6);
                    if (parts.Length < 6) continue;
                    long ticks;
                    long total;
                    int mCnt;
                    int uCnt;
                    bool applied;
                    if (!long.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) continue;
                    if (!long.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out total)) continue;
                    if (!int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mCnt)) mCnt = 0;
                    if (!int.TryParse(parts[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out uCnt)) uCnt = 0;
                    if (!bool.TryParse(parts[4].Trim(), out applied)) applied = false;
                    list.Add(new TradeHistoryEntry
                    {
                        Timestamp = new DateTime(ticks),
                        TotalSum = Math.Max(0, total),
                        MatchedCount = Math.Max(0, mCnt),
                        UnmatchedCount = Math.Max(0, uCnt),
                        AppliedToGame = applied,
                        ItemsSummary = parts[5].Trim()
                    });
                }
            }
            catch
            {
            }

            return list;
        }

        public static void Save(IList<TradeHistoryEntry> entries, string path = null)
        {
            string target = path ?? DefaultPath;
            try
            {
                var lines = new List<string>();
                lines.Add("# Ticks|TotalSum|MatchedCount|UnmatchedCount|AppliedToGame|ItemsSummary");
                if (entries != null)
                {
                    int limit = Math.Min(250, entries.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        TradeHistoryEntry e = entries[i];
                        if (e == null) continue;
                        lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}",
                            e.Timestamp.Ticks,
                            Math.Max(0, e.TotalSum),
                            Math.Max(0, e.MatchedCount),
                            Math.Max(0, e.UnmatchedCount),
                            e.AppliedToGame,
                            (e.ItemsSummary ?? "").Replace("|", " ").Replace("\r", " ").Replace("\n", " ").Trim()));
                    }
                }
                File.WriteAllLines(target, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static string BuildItemsSummary(TradeScanResult scan)
        {
            if (scan == null || scan.Lines.Count == 0) return "";
            var parts = new List<string>();
            foreach (TradeLineResult l in scan.Lines)
            {
                if (!l.IsMatched) continue;
                parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} × {1}", l.ItemName, l.Quantity));
            }
            if (parts.Count == 0)
            {
                foreach (TradeLineResult l in scan.Lines)
                    parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} × {1}", l.ItemName, l.Quantity));
            }
            return string.Join(", ", parts.ToArray());
        }

        public static void RecordScan(IList<TradeHistoryEntry> entries, TradeScanResult scan, bool appliedToGame, string path = null)
        {
            if (entries == null || scan == null || !scan.SectionFound || scan.TotalSum <= 0) return;
            string summary = BuildItemsSummary(scan);
            if (string.IsNullOrEmpty(summary)) return;

            DateTime now = DateTime.Now;
            // Deduplicate rapid repeated F3 scans of the exact same trade
            if (entries.Count > 0)
            {
                TradeHistoryEntry latest = entries[0];
                if (latest.TotalSum == scan.TotalSum &&
                    string.Equals(latest.ItemsSummary, summary, StringComparison.Ordinal) &&
                    (now - latest.Timestamp).TotalSeconds <= 20.0)
                {
                    latest.Timestamp = now;
                    if (appliedToGame) latest.AppliedToGame = true;
                    Save(entries, path);
                    return;
                }
            }

            entries.Insert(0, new TradeHistoryEntry
            {
                Timestamp = now,
                TotalSum = scan.TotalSum,
                MatchedCount = scan.MatchedCount,
                UnmatchedCount = scan.UnmatchedCount,
                AppliedToGame = appliedToGame,
                ItemsSummary = summary
            });
            while (entries.Count > 250) entries.RemoveAt(entries.Count - 1);
            Save(entries, path);
        }
    }

    public static class TradePriceBook
    {
        public static string DefaultPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "trade_prices.ini"); }
        }

        public static List<TradePriceRule> Load(string path = null)
        {
            string target = path ?? DefaultPath;
            var list = new List<TradePriceRule>();
            if (!File.Exists(target))
            {
                AddDefaultGiftRules(list);
                Save(list, target);
                return list;
            }

            try
            {
                foreach (string raw in File.ReadAllLines(target, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                    string[] parts = raw.Split(new[] { '|' }, 3);
                    if (parts.Length < 3) continue;
                    bool en;
                    long price;
                    if (!bool.TryParse(parts[0].Trim(), out en)) en = true;
                    if (!long.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out price)) price = 0;
                    string name = parts[2].Trim();
                    if (!string.IsNullOrEmpty(name))
                    {
                        list.Add(new TradePriceRule { Enabled = en, PricePerUnit = Math.Max(0, price), ItemName = name });
                    }
                }
            }
            catch
            {
            }

            return list;
        }

        public static void Save(IList<TradePriceRule> rules, string path = null)
        {
            string target = path ?? DefaultPath;
            try
            {
                var lines = new List<string>();
                lines.Add("# Enabled|PricePerUnit|ItemName");
                if (rules != null)
                {
                    foreach (TradePriceRule r in rules)
                    {
                        if (r == null || string.IsNullOrWhiteSpace(r.ItemName)) continue;
                        lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}",
                            r.Enabled, Math.Max(0, r.PricePerUnit), r.ItemName.Replace("|", " ").Trim()));
                    }
                }
                File.WriteAllLines(target, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static int AddDefaultGiftRules(IList<TradePriceRule> rules)
        {
            string[] gifts =
            {
                "Огромный подарок",
                "Большой подарок",
                "Обычный подарок",
                "Маленький подарок",
                "Скромный подарок"
            };
            int added = 0;
            foreach (string g in gifts)
            {
                bool exists = false;
                foreach (TradePriceRule r in rules)
                {
                    if (string.Equals(NormalizeText(r.ItemName), NormalizeText(g), StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    rules.Add(new TradePriceRule { ItemName = g, PricePerUnit = 0, Enabled = true });
                    added++;
                }
            }
            return added;
        }

        public static string NormalizeText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string clean = s.ToLowerInvariant().Replace('ё', 'е');
            clean = clean.Replace('[', '(').Replace(']', ')').Replace('{', '(').Replace('}', ')');
            clean = Regex.Replace(clean, @"[^\p{L}\p{Nd}\(\)\.\s-]", " ");
            clean = Regex.Replace(clean, @"\s+", " ").Trim();
            return clean;
        }
    }

    public static class TradeOcrEngine
    {
        private sealed class OcrLineBox
        {
            public string Text;
            public double YCenter;
            public double XStart;
        }

        public static TradeScanResult ScanPrimaryScreen(IList<TradePriceRule> rules, bool scrollLongList)
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            var allLines = new List<OcrLineBox>();
            bool hasScrollbar = false;

            using (Bitmap shot = CaptureLeftStrip(bounds))
            {
                allLines = ExtractLinesFromBitmap(shot, out hasScrollbar, true);
            }

            if (scrollLongList && hasScrollbar)
            {
                int wheelX = (int)Math.Round(bounds.Left + bounds.Width * 0.075);
                int wheelY = (int)Math.Round(bounds.Top + bounds.Height * 0.72);
                NativeMethods.SetCursorPos(wheelX, wheelY);
                Thread.Sleep(50);
                SendMouseWheel(-600);
                Thread.Sleep(160);

                bool dummySb;
                List<OcrLineBox> page2;
                using (Bitmap shot2 = CaptureLeftStrip(bounds))
                {
                    page2 = ExtractLinesFromBitmap(shot2, out dummySb, true);
                }
                // Restore scroll position back to top
                SendMouseWheel(600);

                MergeScrolledLines(allLines, page2);
            }

            return ParseAndPrice(allLines, hasScrollbar, rules);
        }

        public static TradeScanResult ScanBitmapFile(string imagePath, IList<TradePriceRule> rules)
        {
            using (var bmp = (Bitmap)Image.FromFile(imagePath))
            {
                bool hasSb;
                List<OcrLineBox> lines = ExtractLinesFromBitmap(bmp, out hasSb, false);
                return ParseAndPrice(lines, hasSb, rules);
            }
        }

        private static Bitmap CaptureLeftStrip(Rectangle bounds)
        {
            int y0 = Math.Max(0, (int)Math.Round(bounds.Height * 0.14));
            int w = Math.Max(1, Math.Min(bounds.Width, (int)Math.Round(bounds.Width * 0.144)));
            int h = Math.Max(1, Math.Min(bounds.Height - y0, (int)Math.Round(bounds.Height * 0.78)));
            var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(new System.Drawing.Point(bounds.Left, bounds.Top + y0), System.Drawing.Point.Empty, new System.Drawing.Size(w, h));
            }
            return bmp;
        }

        private static T AwaitWinRt<T>(IAsyncOperation<T> op)
        {
            if (op.Status == AsyncStatus.Completed) return op.GetResults();
            using (var mre = new ManualResetEventSlim(false))
            {
                op.Completed = (info, status) => mre.Set();
                mre.Wait();
                return op.GetResults();
            }
        }

        private static List<OcrLineBox> ExtractLinesFromBitmap(Bitmap src, out bool hasScrollbar, bool alreadyCropped)
        {
            var combined = new List<OcrLineBox>();
            hasScrollbar = false;

            using (Bitmap crop = PrepareOcrCrop(src, alreadyCropped, 2, out hasScrollbar))
            using (var ms = new MemoryStream())
            {
                crop.Save(ms, ImageFormat.Png);
                byte[] bytes = ms.ToArray();

                using (var ras = new InMemoryRandomAccessStream())
                {
                    using (var dw = new DataWriter(ras.GetOutputStreamAt(0)))
                    {
                        dw.WriteBytes(bytes);
                        AwaitWinRt(dw.StoreAsync());
                        AwaitWinRt(dw.FlushAsync());
                        dw.DetachStream();
                    }
                    ras.Seek(0);

                    BitmapDecoder dec = AwaitWinRt(BitmapDecoder.CreateAsync(ras));
                    SoftwareBitmap sbmp = AwaitWinRt(dec.GetSoftwareBitmapAsync());

                    OcrEngine engRu = OcrEngine.TryCreateFromLanguage(new Language("ru"));
                    if (engRu == null) engRu = OcrEngine.TryCreateFromUserProfileLanguages();
                    OcrEngine engEn = OcrEngine.TryCreateFromLanguage(new Language("en-US"));

                    OcrResult resRu = engRu != null ? AwaitWinRt(engRu.RecognizeAsync(sbmp)) : null;
                    OcrResult resEn = engEn != null ? AwaitWinRt(engEn.RecognizeAsync(sbmp)) : null;

                    var ruLines = MergeSameRowBoxes(ToLineBoxes(resRu));
                    var enLines = MergeSameRowBoxes(ToLineBoxes(resEn));

                    foreach (OcrLineBox ru in ruLines)
                    {
                        OcrLineBox bestEn = FindClosestLine(enLines, ru.YCenter, 14.0);
                        string merged = MergeRuAndEnLine(ru.Text, bestEn != null ? bestEn.Text : null);
                        combined.Add(new OcrLineBox { Text = merged, YCenter = ru.YCenter, XStart = ru.XStart });
                    }
                }
            }

            return combined;
        }

        private static List<OcrLineBox> ToLineBoxes(OcrResult res)
        {
            var list = new List<OcrLineBox>();
            if (res == null || res.Lines == null) return list;
            foreach (OcrLine line in res.Lines)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.Text)) continue;
                double ySum = 0;
                double xMin = double.MaxValue;
                int cnt = 0;
                if (line.Words != null)
                {
                    foreach (OcrWord w in line.Words)
                    {
                        ySum += w.BoundingRect.Y + w.BoundingRect.Height * 0.5;
                        if (w.BoundingRect.X < xMin) xMin = w.BoundingRect.X;
                        cnt++;
                    }
                }
                list.Add(new OcrLineBox
                {
                    Text = line.Text.Trim(),
                    YCenter = cnt > 0 ? (ySum / cnt) : 0,
                    XStart = cnt > 0 ? xMin : 0
                });
            }
            return list;
        }

        private static List<OcrLineBox> MergeSameRowBoxes(List<OcrLineBox> boxes)
        {
            if (boxes.Count <= 1) return boxes;
            boxes.Sort((a, b) =>
            {
                int cmp = a.YCenter.CompareTo(b.YCenter);
                return cmp != 0 ? cmp : a.XStart.CompareTo(b.XStart);
            });

            var merged = new List<OcrLineBox>();
            foreach (OcrLineBox b in boxes)
            {
                if (merged.Count > 0)
                {
                    OcrLineBox prev = merged[merged.Count - 1];
                    if (Math.Abs(prev.YCenter - b.YCenter) <= 8.5)
                    {
                        if (b.XStart >= prev.XStart)
                            prev.Text = prev.Text + " " + b.Text;
                        else
                            prev.Text = b.Text + " " + prev.Text;
                        prev.YCenter = (prev.YCenter + b.YCenter) * 0.5;
                        continue;
                    }
                }
                merged.Add(b);
            }
            return merged;
        }

        private static OcrLineBox FindClosestLine(List<OcrLineBox> candidates, double yCenter, double maxDist)
        {
            OcrLineBox best = null;
            double bestDist = maxDist;
            foreach (OcrLineBox c in candidates)
            {
                double d = Math.Abs(c.YCenter - yCenter);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        private static string MergeRuAndEnLine(string ruText, string enText)
        {
            if (string.IsNullOrEmpty(enText)) return ruText;

            Match mEn = Regex.Match(enText, @"[xXхХ×]\s*([0-9gGqGSsZzBbOoIl•·.,\s]{1,8})\s*$");
            if (mEn.Success)
            {
                string qtyEn = NormalizeQtyDigits(mEn.Groups[1].Value);
                int val;
                if (int.TryParse(qtyEn, out val) && val > 0)
                {
                    string ruBase = Regex.Replace(ruText, @"(?:^|\s+)[xхXХ×].*$", "").Trim();
                    if (string.IsNullOrEmpty(ruBase)) return "x " + val;
                    return ruBase + " x " + val;
                }
            }
            return ruText;
        }

        private static Bitmap PrepareOcrCrop(Bitmap src, bool alreadyCropped, int scale, out bool hasScrollbar)
        {
            hasScrollbar = false;
            int y0 = alreadyCropped ? 0 : Math.Max(0, (int)Math.Round(src.Height * 0.14));
            int w = alreadyCropped ? src.Width : Math.Min(src.Width, (int)Math.Round(src.Width * 0.144));
            int h = alreadyCropped ? src.Height : Math.Min(src.Height - y0, (int)Math.Round(src.Height * 0.78));

            var raw = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(raw))
            {
                g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(0, y0, w, h), GraphicsUnit.Pixel);
            }

            BitmapData bd = raw.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            byte[] buf = new byte[bd.Stride * h];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            raw.UnlockBits(bd);
            raw.Dispose();

            byte[,] lum = new byte[h, w];
            for (int y = 0; y < h; y++)
            {
                int row = y * bd.Stride;
                for (int x = 0; x < w; x++)
                {
                    byte b = buf[row + x * 3];
                    byte g = buf[row + x * 3 + 1];
                    byte r = buf[row + x * 3 + 2];
                    lum[y, x] = (byte)Math.Min(255, (int)(0.299 * r + 0.587 * g + 0.114 * b));
                }
            }

            int[,] pref = new int[h + 1, w + 1];
            for (int y = 0; y < h; y++)
            {
                int rs = 0;
                for (int x = 0; x < w; x++)
                {
                    rs += lum[y, x];
                    pref[y + 1, x + 1] = pref[y, x + 1] + rs;
                }
            }

            // Adaptive local background subtraction -> bright walls have diff ~ 0!
            int[,] diffMap = new int[h, w];
            int rad = 9;
            for (int y = 0; y < h; y++)
            {
                int y1 = Math.Max(0, y - rad), y2 = Math.Min(h - 1, y + rad);
                for (int x = 0; x < w; x++)
                {
                    int x1 = Math.Max(0, x - rad), x2 = Math.Min(w - 1, x + rad);
                    int area = (y2 - y1 + 1) * (x2 - x1 + 1);
                    int bg = (pref[y2 + 1, x2 + 1] - pref[y1, x2 + 1] - pref[y2 + 1, x1] + pref[y1, x1]) / area;
                    int baseline = Math.Max(34, bg);
                    diffMap[y, x] = lum[y, x] - baseline;
                }
            }

            // Scrollbar detection strictly in the scrollbar band (0.135..0.141*W), before the trade window border (~0.1455)
            int sbCut = w;
            int fullW = alreadyCropped ? (int)Math.Round(w / 0.144) : src.Width;
            int scanStart = Math.Min(w - 1, (int)Math.Round(fullW * 0.135));
            int scanEnd = Math.Min(w, (int)Math.Round(fullW * 0.141));
            for (int x = scanStart; x < scanEnd; x++)
            {
                int run = 0, maxRun = 0;
                for (int y = 0; y < h; y++)
                {
                    bool sharpPixel = diffMap[y, x] >= 16 && (x < 3 || diffMap[y, x - 3] < 16);
                    if (sharpPixel) { run++; if (run > maxRun) maxRun = run; }
                    else run = 0;
                }
                if (maxRun >= 40)
                {
                    hasScrollbar = true;
                    sbCut = Math.Max(1, x - 2);
                    break;
                }
            }

            var pre = new Bitmap(sbCut, h, PixelFormat.Format24bppRgb);
            BitmapData pbd = pre.LockBits(new Rectangle(0, 0, sbCut, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] obuf = new byte[pbd.Stride * h];
            for (int y = 0; y < h; y++)
            {
                int row = y * pbd.Stride;
                for (int x = 0; x < sbCut; x++)
                {
                    int v = 255 - Math.Max(0, Math.Min(255, (int)((diffMap[y, x] - 4.0) * 4.2)));
                    obuf[row + x * 3] = (byte)v;
                    obuf[row + x * 3 + 1] = (byte)v;
                    obuf[row + x * 3 + 2] = (byte)v;
                }
            }
            Marshal.Copy(obuf, 0, pbd.Scan0, obuf.Length);
            pre.UnlockBits(pbd);

            int pad = 24;
            var finalBmp = new Bitmap(sbCut * scale + pad * 2, h * scale + pad * 2);
            using (Graphics g = Graphics.FromImage(finalBmp))
            {
                g.Clear(Color.White);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(pre, new Rectangle(pad, pad, sbCut * scale, h * scale), new Rectangle(0, 0, sbCut, h), GraphicsUnit.Pixel);
            }
            pre.Dispose();
            return finalBmp;
        }

        private static void MergeScrolledLines(List<OcrLineBox> page1, List<OcrLineBox> page2)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (OcrLineBox b in page1)
            {
                string key = TradePriceBook.NormalizeText(Regex.Replace(b.Text, @"\s*[xхXХ×].*$", ""));
                if (!string.IsNullOrEmpty(key)) seen.Add(key);
            }
            bool pastHeader = false;
            foreach (OcrLineBox b in page2)
            {
                if (!pastHeader)
                {
                    if (b.Text.ToLowerInvariant().Contains("получ")) pastHeader = true;
                    continue;
                }
                string key = TradePriceBook.NormalizeText(Regex.Replace(b.Text, @"\s*[xхXХ×].*$", ""));
                if (string.IsNullOrEmpty(key) || !seen.Contains(key))
                {
                    page1.Add(b);
                    if (!string.IsNullOrEmpty(key)) seen.Add(key);
                }
            }
        }

        private static TradeScanResult ParseAndPrice(List<OcrLineBox> rawLines, bool hasScrollbar, IList<TradePriceRule> rules)
        {
            var result = new TradeScanResult { HasScrollbar = hasScrollbar };
            bool inReceive = false;

            var sectionLines = new List<string>();
            foreach (OcrLineBox box in rawLines)
            {
                string line = (box.Text ?? "").Trim();
                if (string.IsNullOrEmpty(line)) continue;
                result.RawOcrLines.Add(line);

                string low = line.ToLowerInvariant();
                if (low.Contains("группировать")) continue;
                if (low.Contains("отдадит")) { inReceive = false; continue; }
                if (IsReceiveHeader(low)) { inReceive = true; result.SectionFound = true; continue; }

                if (inReceive) sectionLines.Add(line);
            }

            if (!result.SectionFound) return result;

            // Join standalone wrapped quantity lines like "х 11" onto the preceding item line
            var mergedItems = new List<string>();
            for (int i = 0; i < sectionLines.Count; i++)
            {
                string cur = sectionLines[i];
                if (IsStandaloneQtyLine(cur) && mergedItems.Count > 0)
                {
                    mergedItems[mergedItems.Count - 1] = mergedItems[mergedItems.Count - 1] + " " + cur;
                }
                else
                {
                    mergedItems.Add(cur);
                }
            }

            foreach (string entry in mergedItems)
            {
                string itemName;
                int qty;
                ParseItemAndQty(entry, out itemName, out qty);
                if (string.IsNullOrWhiteSpace(itemName)) continue;

                TradePriceRule matched = FindMatchingRule(itemName, rules);
                var lineRes = new TradeLineResult
                {
                    RawText = entry,
                    ItemName = matched != null ? matched.ItemName : itemName,
                    Quantity = qty,
                    MatchedRule = matched
                };
                result.Lines.Add(lineRes);
                if (matched != null)
                {
                    result.MatchedCount++;
                    result.TotalSum += lineRes.LineTotal;
                }
                else
                {
                    result.UnmatchedCount++;
                }
            }

            return result;
        }

        private static bool IsReceiveHeader(string low)
        {
            if (low.Contains("получ") || low.Contains("лопуч") || low.Contains("попуч") || low.Contains("попун"))
                return true;
            if (low.StartsWith("вы ") && !low.Contains("отда") && (low.Contains("кг") || low.Contains("кr") || low.Contains(":")))
                return true;
            return false;
        }

        private static string NormalizeQtyDigits(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = Regex.Replace(raw, @"[\s•·.,]+", "");
            return s
                .Replace('З', '3').Replace('з', '3')
                .Replace('О', '0').Replace('о', '0').Replace('O', '0').Replace('o', '0')
                .Replace('І', '1').Replace('і', '1').Replace('I', '1').Replace('l', '1').Replace('Л', '1')
                .Replace('б', '6').Replace('Б', '6').Replace('G', '6')
                .Replace('д', '9').Replace('Д', '9').Replace('g', '9').Replace('q', '9')
                .Replace('в', '8').Replace('В', '8').Replace('B', '8')
                .Replace('S', '5').Replace('s', '5')
                .Replace('ч', '4').Replace('Ч', '4')
                .Replace('Т', '7').Replace('т', '7');
        }

        private static bool IsStandaloneQtyLine(string line)
        {
            return Regex.IsMatch(line, @"^\s*[xхXХ×]\s*[0-9ЗзОоOoІіIlЛбБдДgqGвВBSsчЧТт\s]{1,8}[-–—.,]*\s*$");
        }

        private static void ParseItemAndQty(string line, out string itemName, out int qty)
        {
            qty = 1;
            string cleaned = Regex.Replace(line, @"\s*[-–—]+\s*$", "").Trim();

            // Primary pattern: space before AND space after x/х (safe against words like "хаки", "хрюши", "хлеба")
            Match m = Regex.Match(cleaned, @"^(.*?)\s+[xхXХ×]\s+([0-9ЗзОоOoІіIlЛбБдДgqGвВBSsчЧТт\s]{1,8})\s*$");
            if (!m.Success)
            {
                // Compact OCR fallback like "хз" / "хб" / "хд" (strictly 1-3 digit-lookalike chars, no 'р'/'а'/'л')
                m = Regex.Match(cleaned, @"^(.*?)\s+[xхXХ×]([0-9ЗзбБдД]{1,4})\s*$");
            }

            if (m.Success)
            {
                string numRaw = NormalizeQtyDigits(m.Groups[2].Value);
                int parsed;
                if (int.TryParse(numRaw, out parsed) && parsed > 0)
                {
                    qty = parsed;
                    itemName = Regex.Replace(m.Groups[1].Value, @"\s*[-–—]+\s*$", "").Trim();
                    return;
                }
            }

            // Also strip dangling trailing "x" with no readable number -> qty=1 fallback
            itemName = Regex.Replace(cleaned, @"\s+[xхXХ×]\s*$", "").Trim();
        }

        private static TradePriceRule FindMatchingRule(string parsedName, IList<TradePriceRule> rules)
        {
            if (rules == null || rules.Count == 0) return null;
            string target = TradePriceBook.NormalizeText(parsedName);
            if (string.IsNullOrEmpty(target)) return null;

            string targetCyr = Regex.Replace(target, @"(?<=[а-я])0|0(?=[а-я])", "о");
            targetCyr = Regex.Replace(targetCyr, @"(?<=[а-я])3|3(?=[а-я])", "з");

            foreach (TradePriceRule r in rules)
            {
                if (!r.Enabled) continue;
                string normRule = TradePriceBook.NormalizeText(r.ItemName);
                if (string.Equals(target, normRule, StringComparison.Ordinal) ||
                    string.Equals(targetCyr, normRule, StringComparison.Ordinal))
                    return r;
            }

            TradePriceRule best = null;
            double bestScore = 0.78;
            foreach (TradePriceRule r in rules)
            {
                if (!r.Enabled) continue;
                string cand = TradePriceBook.NormalizeText(r.ItemName);
                if (string.IsNullOrEmpty(cand)) continue;
                int dist = Levenshtein(targetCyr, cand);
                int maxLen = Math.Max(targetCyr.Length, cand.Length);
                double sim = maxLen > 0 ? 1.0 - ((double)dist / maxLen) : 0;
                if (sim >= bestScore)
                {
                    bestScore = sim;
                    best = r;
                }
            }
            return best;
        }

        private static int Levenshtein(string a, string b)
        {
            int n = a.Length, m = b.Length;
            int[,] d = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;
            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    int del = d[i - 1, j] + 1;
                    int ins = d[i, j - 1] + 1;
                    int sub = d[i - 1, j - 1] + cost;
                    d[i, j] = Math.Min(del, Math.Min(ins, sub));
                }
            }
            return d[n, m];
        }

        private static void SendMouseWheel(int delta)
        {
            var inp = new[]
            {
                new NativeMethods.INPUT
                {
                    type = NativeMethods.INPUT_MOUSE,
                    U = new NativeMethods.InputUnion
                    {
                        mi = new NativeMethods.MOUSEINPUT { dwFlags = 0x0800, mouseData = unchecked((uint)delta) }
                    }
                }
            };
            NativeMethods.SendInput(1, inp, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }
    }

    public static class TradeAutomator
    {
        public static void ApplyTradeAmount(long amount, AppConfig config)
        {
            if (amount <= 0 || config == null) return;
            int delay = Math.Max(40, config.TradeStepDelayMs);

            // 1. Click the amount box (activates input mode)
            NativeMethods.SetCursorPos(config.TradeAmountX, config.TradeAmountY);
            Thread.Sleep(45);
            LeftClick();
            Thread.Sleep(delay);

            // 2. Clear existing value (Ctrl+A -> BackSpace)
            SendCtrlA();
            Thread.Sleep(35);
            SendVirtualKey(NativeMethods.VK_BACK);
            Thread.Sleep(45);

            // 3. Type integer amount digit-by-digit
            string digits = amount.ToString(CultureInfo.InvariantCulture);
            foreach (char ch in digits)
            {
                if (ch >= '0' && ch <= '9')
                {
                    SendVirtualKey((ushort)(0x30 + (ch - '0')));
                    Thread.Sleep(16);
                }
            }
            Thread.Sleep(delay);

            // 4. Click the checkmark icon to lock in the sum
            NativeMethods.SetCursorPos(config.TradeConfirmX, config.TradeConfirmY);
            Thread.Sleep(55);
            LeftClick();
        }

        private static void LeftClick()
        {
            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            var down = new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE, U = new NativeMethods.InputUnion { mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN } } } };
            var up = new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE, U = new NativeMethods.InputUnion { mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP } } } };
            NativeMethods.SendInput(1, down, cbSize);
            Thread.Sleep(50);
            NativeMethods.SendInput(1, up, cbSize);
        }

        private static void SendCtrlA()
        {
            int cbSize = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            ushort sCtrl = (ushort)NativeMethods.MapVirtualKey(NativeMethods.VK_LCONTROL, 0);
            ushort sA = (ushort)NativeMethods.MapVirtualKey(NativeMethods.VK_A, 0);
            var inputs = new[]
            {
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_LCONTROL, wScan = sCtrl } } },
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_A, wScan = sA } } },
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_A, wScan = sA, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } },
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = NativeMethods.VK_LCONTROL, wScan = sCtrl, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } }
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, cbSize);
        }

        private static void SendVirtualKey(ushort vk)
        {
            ushort scan = (ushort)NativeMethods.MapVirtualKey(vk, 0);
            var inputs = new[]
            {
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = scan } } },
                new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } }
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }
    }
}
