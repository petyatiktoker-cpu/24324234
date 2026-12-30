using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace StalcraftAuctionHelper
{
    public static class XtraVisionEngine
    {
        private sealed class OcrRowToken
        {
            public string Text;
            public double XLeft;
            public double XRight;
            public double YCenter;
            public double Height;
        }

        public static Bitmap CapturePrimaryScreenBitmap()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.Location, System.Drawing.Point.Empty, bounds.Size);
            }
            return bmp;
        }

        public static RecognizedFrameResult RecognizeAuctionFrame(
            Bitmap src,
            XtraCalibration cal,
            XtraBuyItem targetRule,
            XtraBotSettings settings)
        {
            var result = new RecognizedFrameResult
            {
                ImageWidth = src != null ? src.Width : 0,
                ImageHeight = src != null ? src.Height : 0,
                VisiblePages = 0
            };
            if (src == null) return result;

            // If full-screen 16:9 game frame, focus tightly on calibrated table (excluding bottom wallet bar!)
            bool looksFullScreen = src.Width >= 1200 && src.Height >= 680 && Math.Abs(((double)src.Width / src.Height) - (16.0 / 9.0)) < 0.25;
            Rectangle roi = new Rectangle(0, 0, src.Width, src.Height);
            if (looksFullScreen && cal != null)
            {
                double rxNorm = Math.Max(0.0, cal.TableX - 0.012);
                double ryNorm = Math.Max(0.0, cal.TableY - 0.008);
                double maxBottomNorm = cal.TableY + cal.TableH + 0.006;
                if (cal.NextPageBtnY > 0.45) maxBottomNorm = Math.Min(maxBottomNorm, cal.NextPageBtnY - 0.008);
                int rx = Math.Max(0, (int)Math.Round(src.Width * rxNorm));
                int ry = Math.Max(0, (int)Math.Round(src.Height * ryNorm));
                int rw = Math.Min(src.Width - rx, (int)Math.Round(src.Width * (cal.TableW + 0.028)));
                int rh = Math.Min(src.Height - ry, (int)Math.Round(src.Height * Math.Max(0.10, maxBottomNorm - ryNorm)));
                if (rw > 120 && rh > 120) roi = new Rectangle(rx, ry, rw, rh);
            }

            int scale = roi.Width < 1100 ? 3 : 2;
            const int pad = 20;
            List<OcrRowToken> tokens = RunOcrTokens(src, roi, scale, pad);
            if (tokens.Count == 0 && looksFullScreen)
            {
                // Fallback to central PDA zone at high resolution
                roi = new Rectangle((int)(src.Width * 0.40), (int)(src.Height * 0.28), (int)(src.Width * 0.36), (int)(src.Height * 0.48));
                scale = roi.Width < 1100 ? 3 : 2;
                tokens = RunOcrTokens(src, roi, scale, pad);
            }

            var dbgLines = new List<string>();
            foreach (OcrRowToken t in tokens) dbgLines.Add(t.Text);
            result.RawDebugText = string.Join(Environment.NewLine, dbgLines.ToArray());

            // 1. Detect sorting header & pagination / wallet bottom cutoff
            double pagCutoffY = double.MaxValue;
            foreach (OcrRowToken t in tokens)
            {
                string low = t.Text.ToLowerInvariant();
                if (low.Contains("цена выкупа") || (low.Contains("выкупа") && ((t.YCenter - pad) / scale) < roi.Height * 0.22))
                {
                    if (t.Text.Contains("▲")) result.SortingLabel = "По цене выкупа ▲";
                    else if (t.Text.Contains("▼")) result.SortingLabel = "По цене выкупа ▼";
                    else result.SortingLabel = "По цене выкупа";
                }
                if (low.Contains("счет:") || low.StartsWith("счет ") || low.Contains("руб."))
                {
                    pagCutoffY = Math.Min(pagCutoffY, t.YCenter);
                }
                if (Regex.IsMatch(t.Text, @"(?:\b1\b.*\b2\b.*\b3\b)") || Regex.IsMatch(t.Text, @"^\s*(?:10\s+11\s+12|7\s+8\s+9)"))
                {
                    pagCutoffY = Math.Min(pagCutoffY, t.YCenter);
                    MatchCollection nums = Regex.Matches(t.Text, @"\b(\d{1,3})\b");
                    int maxPg = 1;
                    foreach (Match m in nums)
                    {
                        int p;
                        if (int.TryParse(m.Groups[1].Value, out p) && p > maxPg && p <= 999)
                            maxPg = p;
                    }
                    result.VisiblePages = Math.Max(result.VisiblePages, maxPg);
                }
            }

            // 2. Find buyout price tokens ("24 999 рублей" on the right half of ROI, above pagination)
            double roiMidX = roi.Width * 0.48;
            var buyoutAnchors = new List<OcrRowToken>();
            foreach (OcrRowToken t in tokens)
            {
                if (t.YCenter >= pagCutoffY - 6) continue;
                double xImg = (t.XLeft - pad) / scale;
                if (xImg < roiMidX) continue;
                string low = t.Text.ToLowerInvariant();
                if (low.Contains("выкупить") || low.Contains("нкупить") || low.Contains("сделать ставку") ||
                    low.Contains("счет") || low.Contains("цена") || low.Contains("поиск")) continue;
                if (Regex.IsMatch(t.Text.Trim(), @"^(?:\d{1,2}\s+)+\d{1,2}$")) continue; // pagination digits e.g. "10 11 12"

                long price = ParseRubNumber(t.Text);
                bool hasRub = low.Contains("руб");
                if (!hasRub && Regex.IsMatch(t.Text.Trim(), @"\d+\s+\d{1,2}\s+\d{1,2}")) continue;
                if (!hasRub && ((t.YCenter - pad) / scale) >= roi.Height * 0.88) continue;
                if (price > 0 && (hasRub || (price >= 100 && xImg >= roi.Width * 0.62)))
                    buyoutAnchors.Add(t);
            }
            buyoutAnchors.Sort((a, b) => a.YCenter.CompareTo(b.YCenter));

            // Compute exact median row pitch from neighboring rows (ignoring gaps where an expanded drawer sits)
            double rowPitch = Math.Max(26.0 * scale, src.Height * 0.035 * scale);
            if (buyoutAnchors.Count >= 2)
            {
                var diffs = new List<double>();
                for (int i = 0; i + 1 < buyoutAnchors.Count; i++)
                {
                    double dy = buyoutAnchors[i + 1].YCenter - buyoutAnchors[i].YCenter;
                    if (dy >= src.Height * 0.024 * scale && dy <= src.Height * 0.052 * scale)
                        diffs.Add(dy);
                }
                if (diffs.Count > 0)
                {
                    diffs.Sort();
                    rowPitch = diffs[diffs.Count / 2];
                }
            }

            // Fallback: if any visible lot row ("Осталось ...") lacks a buyout anchor on this pass (e.g. "50 000"/"344 900" misread near open drawer),
            // run one tight 4x pass on just the buyout price column and fill in missing row anchors.
            bool missingBuyoutCell = false;
            foreach (OcrRowToken lt in tokens)
            {
                if (lt.YCenter >= pagCutoffY - 6) continue;
                double lx = (lt.XLeft - pad) / scale;
                if (lx >= roi.Width * 0.48) continue;
                if (!lt.Text.ToLowerInvariant().Contains("осталось")) continue;
                double expectedRowY = lt.YCenter - rowPitch * 0.14;
                bool hasAnchor = false;
                foreach (OcrRowToken ba in buyoutAnchors)
                {
                    if (Math.Abs(ba.YCenter - expectedRowY) <= rowPitch * 0.46) { hasAnchor = true; break; }
                }
                if (!hasAnchor) { missingBuyoutCell = true; break; }
            }
            if (missingBuyoutCell && roi.Width > 160)
            {
                int colXOff = (int)Math.Round(roi.Width * 0.64);
                int colW = roi.Width - colXOff;
                if (colW > 60)
                {
                    var priceColRect = new Rectangle(roi.X + colXOff, roi.Y, colW, roi.Height);
                    int[] passScales = new[] { 3, 4 };
                    foreach (int pScale in passScales)
                    {
                        int pPad = 14;
                        List<OcrRowToken> pTokens = RunOcrTokens(src, priceColRect, pScale, pPad);
                        foreach (OcrRowToken pt in pTokens)
                        {
                            double mappedY = pad + ((pt.YCenter - pPad) / pScale) * scale;
                            if (mappedY >= pagCutoffY - 6) continue;
                            string plow = pt.Text.ToLowerInvariant();
                            if (plow.Contains("выкупить") || plow.Contains("ставок") || plow.Contains("ставку") ||
                                plow.Contains("счет") || plow.Contains("цена") || plow.Contains("поиск")) continue;
                            if (Regex.IsMatch(pt.Text.Trim(), @"^(?:\d{1,2}\s+)+\d{1,2}$")) continue;

                            long pPrice = ParseRubNumber(pt.Text);
                            bool pHasRub = plow.Contains("руб");
                            if (!pHasRub && Regex.IsMatch(pt.Text.Trim(), @"\d+\s+\d{1,2}\s+\d{1,2}")) continue;
                            if (!pHasRub && ((mappedY - pad) / scale) >= roi.Height * 0.88) continue;
                            if (pPrice <= 0 || (!pHasRub && pPrice < 100)) continue;

                            bool dup = false;
                            foreach (OcrRowToken ba in buyoutAnchors)
                            {
                                if (Math.Abs(ba.YCenter - mappedY) <= rowPitch * 0.44) { dup = true; break; }
                            }
                            if (!dup)
                            {
                                double mappedX = pad + (colXOff + (pt.XLeft - pPad) / pScale) * scale;
                                buyoutAnchors.Add(new OcrRowToken
                                {
                                    Text = pt.Text,
                                    XLeft = mappedX,
                                    YCenter = mappedY
                                });
                            }
                        }

                        // Stop before 4x pass if all left-side "Осталось" rows now have buyout prices
                        bool stillMissing = false;
                        foreach (OcrRowToken lt in tokens)
                        {
                            if (lt.YCenter >= pagCutoffY - 6) continue;
                            double lx = (lt.XLeft - pad) / scale;
                            if (lx >= roi.Width * 0.48 || !lt.Text.ToLowerInvariant().Contains("осталось")) continue;
                            double expectedRowY = lt.YCenter - rowPitch * 0.14;
                            bool hasA = false;
                            foreach (OcrRowToken ba in buyoutAnchors)
                            {
                                if (Math.Abs(ba.YCenter - expectedRowY) <= rowPitch * 0.46) { hasA = true; break; }
                            }
                            if (!hasA) { stillMissing = true; break; }
                        }
                        if (!stillMissing) break;
                    }
                    buyoutAnchors.Sort((a, b) => a.YCenter.CompareTo(b.YCenter));
                }
            }

            int num = 1;
            double halfBandUp = rowPitch * 0.46;
            double halfBandDn = rowPitch * 0.46;

            foreach (OcrRowToken bToken in buyoutAnchors)
            {
                double bY = bToken.YCenter;
                double bX = (bToken.XLeft - pad) / scale;
                long buyout = ParseRubNumber(bToken.Text);
                if (buyout <= 0) continue;

                long bidPrice = 0;
                string itemName = "";
                double bestNameDist = double.MaxValue;
                string timeLeft = "";
                int qty = 1;

                foreach (OcrRowToken t in tokens)
                {
                    if (object.ReferenceEquals(t, bToken)) continue;
                    double dy = t.YCenter - bY;
                    if (dy < -halfBandUp || dy > halfBandDn) continue;

                    double tx = (t.XLeft - pad) / scale;
                    string txt = t.Text.Trim();
                    string low = txt.ToLowerInvariant();

                    if (low.Contains("ник скрыт") || low.Contains("продавец") || low.Contains("сделать ставку") ||
                        low.Contains("выкупить") || low.Contains("нкупить") || low.Contains("счет") ||
                        low.Contains("с выкупом") || low.StartsWith("предмет") || low.StartsWith("редкость") ||
                        low.Contains("цена ставки") || low.Contains("цена выкупа"))
                        continue;

                    if (tx >= roi.Width * 0.40 && tx < bX - 18)
                    {
                        long p = ParseRubNumber(txt);
                        if (p > 0 && low.Contains("руб")) bidPrice = p;
                        continue;
                    }

                    if (tx < roi.Width * 0.48)
                    {
                        if (low.Contains("осталось") || Regex.IsMatch(low, @"\d+\s*ч\s*\d+\s*мин"))
                        {
                            timeLeft = txt;
                            Match mStack = Regex.Match(txt, @"^\s*(\d{1,4})\s+(?:осталось|\d+\s*ч)", RegexOptions.IgnoreCase);
                            if (mStack.Success)
                            {
                                int st;
                                if (int.TryParse(mStack.Groups[1].Value, out st) && st > 1 && st <= 5000) qty = st;
                            }
                            continue;
                        }

                        if (Regex.IsMatch(txt, @"^\d{1,4}$"))
                        {
                            int stOnly;
                            if (int.TryParse(txt, out stOnly) && stOnly > 1 && stOnly <= 5000) qty = stOnly;
                            continue;
                        }

                        if (txt.Length >= 3)
                        {
                            // Item names sit on upper half of row (or aligned closely above timeLeft)
                            double score = Math.Abs(dy + rowPitch * 0.14);
                            if (score < bestNameDist)
                            {
                                string cleaned = CleanRecognizedItemName(txt);
                                if (cleaned.Length >= 3)
                                {
                                    bestNameDist = score;
                                    itemName = cleaned;
                                }
                            }
                        }
                    }
                }

                if (string.IsNullOrEmpty(itemName))
                    itemName = "Лот #" + num;

                int rowTop = Math.Max(0, roi.Top + (int)Math.Round(((bY - pad) / scale) - (rowPitch * 0.48 / scale)));
                int rowH = Math.Max(22, (int)Math.Round(rowPitch / scale));
                int rowLeft = Math.Max(0, roi.Left + (int)Math.Round(roi.Width * 0.04));
                int rowW = Math.Max(80, (int)Math.Round(roi.Width * 0.88));

                var lot = new RecognizedLot
                {
                    Number = num++,
                    Name = itemName,
                    Quantity = qty,
                    BidPrice = bidPrice,
                    BuyoutPrice = buyout,
                    TimeLeft = timeLeft,
                    RowLeft = rowLeft,
                    RowTop = rowTop,
                    RowWidth = rowW,
                    RowHeight = rowH
                };

                EvaluateLotMatch(lot, targetRule, settings);
                if (lot.IsMatch) result.MatchCount++;
                result.Lots.Add(lot);
            }

            // Separately inspect the pagination strip ("1 2 3 ... 13") below the table so ROI clamping never breaks VisiblePages / CurrentPage
            if (looksFullScreen && cal != null && cal.NextPageBtnY > 0.45)
            {
                int px = Math.Max(0, (int)Math.Round(src.Width * Math.Max(0.0, cal.TableX)));
                int py = Math.Max(0, (int)Math.Round(src.Height * Math.Max(0.0, cal.NextPageBtnY - 0.011)));
                int pw = Math.Min(src.Width - px, (int)Math.Round(src.Width * Math.Max(0.15, cal.TableW)));
                int ph = Math.Min(src.Height - py, (int)Math.Round(src.Height * 0.025));
                if (pw > 80 && ph > 12)
                    DetectPaginationInfo(src, new Rectangle(px, py, pw, ph), result);
            }

            return result;
        }

        public static XtraBidSession ReadSingleBidLotFromFrame(Bitmap src, XtraCalibration cal)
        {
            var frame = RecognizeAuctionFrame(src, cal, null, null);
            var session = new XtraBidSession
            {
                Quantity = 1,
                Mode = XtraBidWorkMode.ObserveWithoutClicks,
                SourceLabel = "Снимок"
            };
            if (frame.Lots.Count == 0) return session;

            // Prefer the first lot that actually has an active CurrentBid, otherwise lot 0
            RecognizedLot chosen = frame.Lots[0];
            foreach (RecognizedLot l in frame.Lots)
            {
                if (l.BidPrice > 0) { chosen = l; break; }
            }

            session.LotName = chosen.Name;
            session.SelectedLotIndex = chosen.Number;
            session.Quantity = chosen.Quantity;
            session.TimeLeft = chosen.TimeLeft;
            session.CurrentBid = chosen.BidPrice > 0 ? chosen.BidPrice : chosen.BuyoutPrice;
            session.NextBid = XtraCalculatorService.ComputeNextBid(session.CurrentBid);
            session.BuyoutPrice = chosen.BuyoutPrice;
            return session;
        }

        public sealed class AutoCalibrateReport
        {
            public int DetectedPointsCount { get; set; }
            public string Summary { get; set; }
            public RecognizedFrameResult PreviewFrame { get; set; }
        }

        public static AutoCalibrateReport AutoCalibrateFromFrame(Bitmap src, XtraCalibration cal)
        {
            var rep = new AutoCalibrateReport();
            if (src == null || cal == null)
            {
                rep.Summary = "Нет кадра для авто-калибровки";
                return rep;
            }

            // On full-screen frames, scan central PDA zone at 3x so small headers ("Поиск", "С выкупом", pagination) never blur
            bool isFull = src.Width >= 1300 && src.Height >= 700;
            Rectangle scanRoi = isFull
                ? new Rectangle((int)(src.Width * 0.36), (int)(src.Height * 0.24), (int)(src.Width * 0.42), (int)(src.Height * 0.56))
                : new Rectangle(0, 0, src.Width, src.Height);
            int scale = scanRoi.Width < 1100 ? 3 : 2;
            const int pad = 20;
            List<OcrRowToken> tokens = RunOcrTokens(src, scanRoi, scale, pad);
            if (tokens.Count < 4 && isFull)
            {
                scanRoi = new Rectangle(0, 0, src.Width, src.Height);
                scale = 2;
                tokens = RunOcrTokens(src, scanRoi, scale, pad);
            }

            int hits = 0;
            double? hdrY = null, subjX = null, buyoutHdrX = null;
            double? searchBtnX = null, searchBtnY = null;
            double? filterX = null, filterY = null;
            double? pagY = null, pagRightX = null;
            double? drawerBuyX = null, drawerBuyY = null, drawerBidX = null, drawerBidY = null;
            double? drawerOkX = null, drawerOkY = null;

            foreach (OcrRowToken t in tokens)
            {
                string low = t.Text.ToLowerInvariant();
                double nxLeft = Math.Max(0.0, Math.Min(1.0, (scanRoi.Left + (t.XLeft - pad) / scale) / src.Width));
                double nxRight = Math.Max(0.0, Math.Min(1.0, (scanRoi.Left + (t.XRight - pad) / scale) / src.Width));
                double nxMid = (nxLeft + nxRight) * 0.5;
                double ny = Math.Max(0.0, Math.Min(1.0, (scanRoi.Top + (t.YCenter - pad) / scale) / src.Height));

                if (low.Contains("предмет") || low.Contains("время"))
                {
                    if (!subjX.HasValue) { subjX = nxLeft; hdrY = ny; hits++; }
                }
                if (low.Contains("цена выкупа") || (low.Contains("выкупа") && ny < 0.45))
                {
                    buyoutHdrX = nxMid;
                    if (!hdrY.HasValue) hdrY = ny;
                    hits++;
                }
                if ((low == "поиск" || low.EndsWith("поиск")) && ny < 0.45)
                {
                    searchBtnX = nxMid;
                    searchBtnY = ny;
                    hits++;
                }
                if (low.Contains("с выкупом") || low.Contains("выкупом"))
                {
                    filterX = nxLeft;
                    filterY = ny;
                    hits++;
                }
                if (low.Contains("выкупить") || low.Contains("нкупить"))
                {
                    drawerBuyX = nxMid;
                    drawerBuyY = ny;
                    hits++;
                }
                if (low.Contains("сделать ставку"))
                {
                    drawerBidX = nxMid;
                    drawerBidY = ny;
                    hits++;
                }
                if ((low == "ок" || low == "да" || low == "подтвердить") && ny > 0.30 && ny < 0.80)
                {
                    drawerOkX = nxMid;
                    drawerOkY = ny;
                    hits++;
                }
                if (Regex.IsMatch(t.Text, @"(?:\b1\b.*\b2\b.*\b3\b)") || Regex.IsMatch(t.Text, @"^\s*(?:10\s+11\s+12|7\s+8\s+9)"))
                {
                    pagY = ny;
                    pagRightX = Math.Min(0.97, nxRight + 0.015);
                    hits++;
                }
            }

            if (hdrY.HasValue)
            {
                double tX = subjX.HasValue ? Math.Max(0.0, subjX.Value - 0.032) : cal.TableX;
                double tY = Math.Max(0.0, hdrY.Value - 0.012);
                double tRight = buyoutHdrX.HasValue ? Math.Min(0.99, buyoutHdrX.Value + 0.055) : (searchBtnX.HasValue ? Math.Min(0.99, searchBtnX.Value + 0.028) : tX + cal.TableW);
                double tBot = pagY.HasValue ? Math.Max(tY + 0.22, pagY.Value - 0.016) : tY + cal.TableH;
                cal.TableX = Math.Round(tX, 3);
                cal.TableY = Math.Round(tY, 3);
                cal.TableW = Math.Round(Math.Max(0.22, tRight - tX), 3);
                cal.TableH = Math.Round(Math.Max(0.22, tBot - tY), 3);
            }

            if (buyoutHdrX.HasValue && hdrY.HasValue)
            {
                cal.BuyoutSortHeaderX = Math.Round(buyoutHdrX.Value, 3);
                cal.BuyoutSortHeaderY = Math.Round(hdrY.Value, 3);
            }
            if (searchBtnX.HasValue && searchBtnY.HasValue)
            {
                cal.SearchBtnX = Math.Round(searchBtnX.Value, 3);
                cal.SearchBtnY = Math.Round(searchBtnY.Value, 3);
                cal.SearchInputX = Math.Round(Math.Max(0.05, searchBtnX.Value - cal.TableW * 0.22), 3);
                cal.SearchInputY = cal.SearchBtnY;
            }
            if (filterX.HasValue && filterY.HasValue)
            {
                cal.BuyoutFilterX = Math.Round(filterX.Value, 3);
                cal.BuyoutFilterY = Math.Round(filterY.Value, 3);
            }
            if (pagRightX.HasValue && pagY.HasValue)
            {
                cal.NextPageBtnX = Math.Round(pagRightX.Value, 3);
                cal.NextPageBtnY = Math.Round(pagY.Value, 3);
            }
            if (drawerBuyX.HasValue && drawerBuyY.HasValue)
            {
                cal.BuyoutBtnX = Math.Round(drawerBuyX.Value, 3);
                cal.BuyoutBtnY = Math.Round(drawerBuyY.Value, 3);
            }
            else
            {
                cal.BuyoutBtnX = Math.Round(cal.TableX + cal.TableW * 0.85, 3);
            }
            if (drawerBidX.HasValue && drawerBidY.HasValue)
            {
                cal.MakeBidBtnX = Math.Round(drawerBidX.Value, 3);
                cal.MakeBidBtnY = Math.Round(drawerBidY.Value, 3);
                cal.BidInputX = Math.Round(Math.Max(cal.TableX + 0.05, drawerBidX.Value - cal.TableW * 0.22), 3);
                cal.BidInputY = cal.MakeBidBtnY;
            }
            else
            {
                cal.MakeBidBtnX = Math.Round(cal.TableX + cal.TableW * 0.62, 3);
                cal.BidInputX = Math.Round(cal.TableX + cal.TableW * 0.40, 3);
            }
            if (drawerOkX.HasValue && drawerOkY.HasValue)
            {
                cal.ConfirmOkX = Math.Round(drawerOkX.Value, 3);
                cal.ConfirmOkY = Math.Round(drawerOkY.Value, 3);
            }

            rep.DetectedPointsCount = hits;
            rep.PreviewFrame = RecognizeAuctionFrame(src, cal, null, null);
            rep.Summary = hits > 0
                ? string.Format("Авто-калибровка: найдено элементов {0}, лотов {1}", hits, rep.PreviewFrame.Lots.Count)
                : "Элементы аукциона не найдены на кадре — убедитесь, что открыт аукцион.";
            return rep;
        }

        public static bool FindPointByKeywordsInRegion(Bitmap src, Rectangle roi, string[] keywords, out int foundX, out int foundY)
        {
            foundX = 0;
            foundY = 0;
            if (src == null || keywords == null || keywords.Length == 0) return false;
            Rectangle clamped = Rectangle.Intersect(new Rectangle(0, 0, src.Width, src.Height), roi);
            if (clamped.Width < 20 || clamped.Height < 14) return false;

            int scale = clamped.Width < 900 ? 3 : 2;
            const int pad = 16;
            List<OcrRowToken> tokens = RunOcrTokens(src, clamped, scale, pad);
            foreach (OcrRowToken t in tokens)
            {
                string low = t.Text.ToLowerInvariant();
                for (int i = 0; i < keywords.Length; i++)
                {
                    if (low.Contains(keywords[i]))
                    {
                        double xMid = ((t.XLeft + t.XRight) * 0.5 - pad) / scale;
                        double yMid = (t.YCenter - pad) / scale;
                        foundX = clamped.Left + Math.Max(0, Math.Min(clamped.Width - 1, (int)Math.Round(xMid)));
                        foundY = clamped.Top + Math.Max(0, Math.Min(clamped.Height - 1, (int)Math.Round(yMid)));
                        return true;
                    }
                }
            }
            return false;
        }

        public static BitmapSource CropLotStrip(Bitmap src, RecognizedLot lot)
        {
            if (src == null || lot == null || lot.RowWidth <= 20 || lot.RowHeight <= 10) return null;
            Rectangle r = Rectangle.Intersect(
                new Rectangle(0, 0, src.Width, src.Height),
                new Rectangle(Math.Max(0, lot.RowLeft - 6), Math.Max(0, lot.RowTop - 4), lot.RowWidth + 12, lot.RowHeight + 8));
            if (r.Width <= 20 || r.Height <= 10) return null;
            using (var sub = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(sub))
                {
                    g.DrawImage(src, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
                }
                return ToBitmapSource(sub);
            }
        }

        public static bool IsSortedByBuyoutAscending(RecognizedFrameResult frame)
        {
            if (frame == null) return false;
            if (!string.IsNullOrEmpty(frame.SortingLabel) && frame.SortingLabel.Contains("▲")) return true;
            if (!string.IsNullOrEmpty(frame.SortingLabel) && frame.SortingLabel.Contains("▼")) return false;
            if (frame.Lots == null || frame.Lots.Count < 2) return false;
            int asc = 0, desc = 0;
            for (int i = 0; i + 1 < frame.Lots.Count; i++)
            {
                if (frame.Lots[i].BuyoutPrice <= frame.Lots[i + 1].BuyoutPrice) asc++;
                else desc++;
            }
            return asc >= frame.Lots.Count - 1 && desc == 0;
        }

        public static bool IsSortedByBuyoutDescending(RecognizedFrameResult frame)
        {
            if (frame == null) return false;
            if (!string.IsNullOrEmpty(frame.SortingLabel) && frame.SortingLabel.Contains("▼")) return true;
            if (!string.IsNullOrEmpty(frame.SortingLabel) && frame.SortingLabel.Contains("▲")) return false;
            if (frame.Lots == null || frame.Lots.Count < 2) return false;
            int desc = 0, asc = 0;
            for (int i = 0; i + 1 < frame.Lots.Count; i++)
            {
                if (frame.Lots[i].BuyoutPrice >= frame.Lots[i + 1].BuyoutPrice) desc++;
                else asc++;
            }
            return desc >= frame.Lots.Count - 1 && asc == 0;
        }

        public static BitmapSource RenderAnnotatedPreview(Bitmap src, RecognizedFrameResult res)
        {
            if (src == null) return null;
            using (var copy = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(copy))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawImage(src, 0, 0, src.Width, src.Height);

                    if (res != null && res.Lots.Count > 0)
                    {
                        using (var font = new Font("Segoe UI", Math.Max(10f, src.Height / 78f), System.Drawing.FontStyle.Bold))
                        using (var penGreen = new Pen(Color.FromArgb(235, 46, 184, 108), Math.Max(2f, src.Width / 640f)))
                        using (var penAmber = new Pen(Color.FromArgb(230, 242, 182, 50), Math.Max(2f, src.Width / 640f)))
                        using (var brGreen = new SolidBrush(Color.FromArgb(240, 46, 184, 108)))
                        using (var brAmber = new SolidBrush(Color.FromArgb(240, 242, 182, 50)))
                        using (var brDark = new SolidBrush(Color.FromArgb(240, 17, 20, 27)))
                        {
                            foreach (RecognizedLot l in res.Lots)
                            {
                                Pen pen = l.IsMatch ? penGreen : penAmber;
                                Brush badgeBg = l.IsMatch ? brGreen : brAmber;
                                var rect = new Rectangle(l.RowLeft, l.RowTop, l.RowWidth, l.RowHeight);
                                g.DrawRectangle(pen, rect);

                                int bSize = Math.Max(20, l.RowHeight - 6);
                                var badgeRect = new Rectangle(rect.Right + 4, rect.Top + 3, bSize, bSize);
                                if (badgeRect.Right > src.Width - 2)
                                    badgeRect.X = rect.Right - bSize - 4;
                                g.FillRectangle(badgeBg, badgeRect);
                                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                                g.DrawString(l.Number.ToString(CultureInfo.InvariantCulture), font, brDark, badgeRect, sf);
                            }
                        }
                    }
                }
                return ToBitmapSource(copy);
            }
        }

        public static BitmapSource ToBitmapSource(Bitmap bmp)
        {
            if (bmp == null) return null;
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                ms.Position = 0;
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.StreamSource = ms;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
        }

        public static void EvaluateLotMatch(RecognizedLot lot, XtraBuyItem rule, XtraBotSettings settings)
        {
            lot.IsMatch = false;
            lot.MatchReason = "";
            if (lot == null || rule == null || !rule.Enabled) return;

            string targetNorm = TradePriceBook.NormalizeText(rule.Name);
            string lotNorm = TradePriceBook.NormalizeText(lot.Name);
            if (string.IsNullOrEmpty(lotNorm) || lotNorm.StartsWith("лот ") || lotNorm.Length < 4)
                return;

            bool nameOk = lotNorm.Contains(targetNorm) ||
                          (lotNorm.Length >= 5 && targetNorm.Contains(lotNorm)) ||
                          Similarity(lotNorm, targetNorm) >= 0.72;
            if (!nameOk) return;

            bool allowSingle = settings == null || settings.SingleLots;
            bool allowBulk = settings == null || settings.BulkLots;
            double commPct = settings != null ? Math.Max(0.0, Math.Min(50.0, settings.CommissionPct)) : 5.0;
            double targetProfitPct = settings != null ? Math.Max(0.0, settings.TargetProfitPct) : 15.0;
            bool checkMarketComm = settings == null || settings.AutoApplyCommissionCheck;
            bool checkBids = settings == null || settings.IncludeBidsInAuctionCheck;

            long marketSaleRef = rule.MarketAvgSalePrice > 0 ? rule.MarketAvgSalePrice : rule.MarketMinSinglePrice;

            if (lot.Quantity <= 1)
            {
                if (!allowSingle) return;
                long effLimit = rule.SinglePriceLimit > 0
                    ? rule.SinglePriceLimit
                    : (marketSaleRef > 0 ? XtraCalculatorService.Calculate(1, marketSaleRef, commPct, targetProfitPct).LimitPerUnit : 0);

                if (effLimit > 0 && lot.BuyoutPrice > 0 && lot.UnitPrice <= effLimit)
                {
                    if (checkMarketComm && marketSaleRef > 0)
                    {
                        double netSaleUnit = marketSaleRef * (1.0 - commPct / 100.0);
                        if (lot.UnitPrice > netSaleUnit)
                        {
                            lot.MatchReason = string.Format("Убыток после комиссии {0:0.#}%", commPct);
                            return;
                        }
                        double prof = XtraCalculatorService.CalculateExpectedProfitPct((long)Math.Round(lot.UnitPrice), marketSaleRef, commPct);
                        lot.IsMatch = true;
                        lot.MatchReason = string.Format("По 1 ≤ {0} (профит {1:+0;-0;0}% после ком. {2:0.#}%)",
                            XtraCalculatorService.FormatRub(effLimit), prof, commPct);
                    }
                    else
                    {
                        lot.IsMatch = true;
                        lot.MatchReason = "По одной <= лимита";
                    }
                    return;
                }

                // If buyout not matched/absent and bid-inclusion is enabled with a favorable CurrentBid
                if (checkBids && effLimit > 0 && lot.BidPrice > 0 && (lot.BuyoutPrice == 0 || (settings != null && !settings.EnableWithBuyout)))
                {
                    long nextBid = XtraCalculatorService.ComputeNextBid(lot.BidPrice);
                    if (nextBid <= effLimit && (!checkMarketComm || marketSaleRef <= 0 || nextBid <= marketSaleRef * (1.0 - commPct / 100.0)))
                    {
                        lot.IsMatch = true;
                        lot.MatchReason = string.Format("Ставка {0} <= лимит {1} (ком. {2:0.#}%)",
                            XtraCalculatorService.FormatRub(nextBid), XtraCalculatorService.FormatRub(effLimit), commPct);
                    }
                }
            }
            else
            {
                if (!allowBulk) return;
                if (lot.Quantity < rule.MinStack || (rule.MaxStack > 0 && lot.Quantity > rule.MaxStack)) return;

                long bulkSaleRef = rule.MarketMinBulkUnitPrice > 0
                    ? (marketSaleRef > 0 ? Math.Min(marketSaleRef, rule.MarketMinBulkUnitPrice) : rule.MarketMinBulkUnitPrice)
                    : marketSaleRef;
                long effLimit = rule.BulkPriceLimit > 0
                    ? rule.BulkPriceLimit
                    : (bulkSaleRef > 0 ? XtraCalculatorService.Calculate(1, bulkSaleRef, commPct, targetProfitPct).LimitPerUnit : 0);

                if (effLimit > 0 && lot.BuyoutPrice > 0 && lot.UnitPrice <= effLimit)
                {
                    if (checkMarketComm && marketSaleRef > 0)
                    {
                        double netSaleUnit = marketSaleRef * (1.0 - commPct / 100.0);
                        if (lot.UnitPrice > netSaleUnit)
                        {
                            lot.MatchReason = string.Format("Пачка в убыток после комиссии {0:0.#}%", commPct);
                            return;
                        }
                        double prof = XtraCalculatorService.CalculateExpectedProfitPct((long)Math.Round(lot.UnitPrice), marketSaleRef, commPct);
                        lot.IsMatch = true;
                        lot.MatchReason = string.Format("Пачка ≤ {0}/шт (профит {1:+0;-0;0}% после ком. {2:0.#}%)",
                            XtraCalculatorService.FormatRub(effLimit), prof, commPct);
                    }
                    else
                    {
                        lot.IsMatch = true;
                        lot.MatchReason = "Пачка <= лимита";
                    }
                    return;
                }

                if (checkBids && effLimit > 0 && lot.BidPrice > 0 && (lot.BuyoutPrice == 0 || (settings != null && !settings.EnableWithBuyout)))
                {
                    long nextBid = XtraCalculatorService.ComputeNextBid(lot.BidPrice);
                    double nextBidUnit = (double)nextBid / lot.Quantity;
                    if (nextBidUnit <= effLimit && (!checkMarketComm || marketSaleRef <= 0 || nextBidUnit <= marketSaleRef * (1.0 - commPct / 100.0)))
                    {
                        lot.IsMatch = true;
                        lot.MatchReason = string.Format("Ставка пачки {0}/шт <= {1} (ком. {2:0.#}%)",
                            XtraCalculatorService.FormatRub((long)Math.Round(nextBidUnit)), XtraCalculatorService.FormatRub(effLimit), commPct);
                    }
                }
            }
        }

        private static string CleanRecognizedItemName(string s)
        {
            string clean = Regex.Replace(s ?? "", @"^\d+\s+", "").Trim();
            return clean;
        }

        private static long ParseRubNumber(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            // Strip "руб..." tail first so Cyrillic 'О'/'З' inside number tokens (e.g. "50 ООО рублей") normalize cleanly to digits
            string head = Regex.Replace(text, @"\s*руб.*$", "", RegexOptions.IgnoreCase).Trim();
            string norm = head
                .Replace('О', '0').Replace('о', '0')
                .Replace('O', '0').Replace('o', '0')
                .Replace('З', '3').Replace('з', '3');
            Match m = Regex.Match(norm, @"(\d[\d\s]{1,12})\s*$");
            if (!m.Success) m = Regex.Match(norm, @"\b(\d[\d\s]{2,12})\b");
            if (!m.Success) return 0;
            string digits = Regex.Replace(m.Groups[1].Value, @"\s+", "");
            long val;
            return long.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out val) ? val : 0;
        }

        private static double Similarity(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            int n = a.Length, m = b.Length;
            int[,] d = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;
            for (int i = 1; i <= n; i++)
                for (int j = 1; j <= m; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            int mx = Math.Max(n, m);
            return mx > 0 ? 1.0 - ((double)d[n, m] / mx) : 0;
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

        public static void DetectPaginationInfo(Bitmap src, Rectangle pagRect, RecognizedFrameResult result)
        {
            if (src == null || result == null || pagRect.Width < 40 || pagRect.Height < 10) return;
            const int scale = 4;
            const int pad = 16;
            List<OcrRowToken> words = RunOcrWords(src, pagRect, scale, pad, 150, 2.8, true);

            int maxPg = 0;
            int minPg = int.MaxValue;
            double minPgX = double.MaxValue;
            double maxPgX = 0;
            double maxPgRightRel = 0;
            // Filter OCR words to the horizontal baseline containing the pagination bar (ignoring any row text above it)
            double baselineY = pagRect.Top + pagRect.Height * 0.5;
            if (words.Count > 0)
            {
                double maxRowY = 0;
                foreach (OcrRowToken w in words)
                {
                    if (Regex.IsMatch(w.Text, @"\d") && w.YCenter > maxRowY) maxRowY = w.YCenter;
                }
                if (maxRowY > 0)
                {
                    var filtered = new List<OcrRowToken>();
                    foreach (OcrRowToken w in words)
                    {
                        if (Math.Abs(w.YCenter - maxRowY) <= 7.0 * scale) filtered.Add(w);
                    }
                    words = filtered;
                    baselineY = pagRect.Top + ((maxRowY - pad) / scale);
                }
            }
            int clickY = (int)Math.Round(baselineY);

            foreach (OcrRowToken w in words)
            {
                double xLeftRel = (w.XLeft - pad) / scale;
                double xRightRel = (w.XRight - pad) / scale;
                if (xLeftRel < 0 || xRightRel > pagRect.Width + 6) continue;
                int wordY = pagRect.Top + Math.Max(4, Math.Min(pagRect.Height - 4, (int)Math.Round((w.YCenter - pad) / scale)));

                if (w.Text.Contains(">") || w.Text.Contains("»") || w.Text.Contains("ь»"))
                    result.HasNextArrow = true;

                string digits = Regex.Replace(w.Text, @"\D", "");
                if (string.IsNullOrEmpty(digits)) continue;

                // Try splitting concatenated ascending page numbers like "123", "12345678", "1011", "1213",
                // or a 2-digit merged adjacent pair ("45", "67", "89") sitting to the left of smaller single/double-digit pages.
                List<int> seq = ParseMergedPageSequence(digits);
                if (seq == null && digits.Length == 2 && digits[1] == digits[0] + 1 && digits[0] >= '1' && digits[0] <= '8')
                {
                    int pairVal = int.Parse(digits, CultureInfo.InvariantCulture);
                    bool smallerPageToRight = false;
                    foreach (OcrRowToken rw in words)
                    {
                        double rx = (rw.XLeft - pad) / scale;
                        if (rx <= xRightRel) continue;
                        int rp;
                        if (int.TryParse(Regex.Replace(rw.Text, @"\D", ""), out rp) && rp >= 1 && rp < pairVal)
                        {
                            smallerPageToRight = true;
                            break;
                        }
                    }
                    if (smallerPageToRight)
                        seq = new List<int> { digits[0] - '0', digits[1] - '0' };
                }
                if (seq != null && seq.Count >= 2)
                {
                    double cellW = Math.Max(8.0, (xRightRel - xLeftRel) / seq.Count);
                    for (int i = 0; i < seq.Count; i++)
                    {
                        int p = seq[i];
                        double cx = xLeftRel + (i + 0.5) * cellW;
                        result.PageButtonCoords[p] = new System.Drawing.Point(pagRect.Left + (int)Math.Round(cx), wordY);
                        if (p > maxPg) { maxPg = p; maxPgX = cx; maxPgRightRel = cx + cellW * 0.5; }
                        if (p < minPg) { minPg = p; minPgX = cx; }
                    }
                    continue;
                }

                int singleP;
                if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out singleP) && singleP >= 1 && singleP <= 999)
                {
                    double cx = (xLeftRel + xRightRel) * 0.5;
                    result.PageButtonCoords[singleP] = new System.Drawing.Point(pagRect.Left + (int)Math.Round(cx), wordY);
                    if (singleP > maxPg) { maxPg = singleP; maxPgX = cx; maxPgRightRel = xRightRel; }
                    if (singleP < minPg) { minPg = singleP; minPgX = cx; }
                }
            }

            // Fill in any missing single/small gaps via linear spacing between recognized page numbers
            if (result.PageButtonCoords.Count >= 2 && maxPg > minPg && maxPg - minPg <= 20)
            {
                double step = (maxPgX - minPgX) / (maxPg - minPg);
                if (step >= 12.0 && step <= 60.0)
                {
                    for (int p = minPg; p <= maxPg; p++)
                    {
                        if (!result.PageButtonCoords.ContainsKey(p))
                        {
                            double cx = minPgX + (p - minPg) * step;
                            result.PageButtonCoords[p] = new System.Drawing.Point(pagRect.Left + (int)Math.Round(cx), clickY);
                        }
                    }
                }
            }

            // Detect bright pixels strictly to the right of maxPg (" > » ") in case arrows are present without clean OCR
            if (!result.HasNextArrow && maxPgRightRel > 0 && maxPgRightRel + 10 < pagRect.Width)
            {
                int scanX0 = (int)Math.Round(maxPgRightRel + 8);
                int scanX1 = Math.Min(pagRect.Width - 2, scanX0 + 46);
                int y0 = Math.Max(2, (int)(pagRect.Height * 0.20));
                int y1 = Math.Min(pagRect.Height - 2, (int)(pagRect.Height * 0.80));
                int arrowBright = 0;
                for (int x = scanX0; x < scanX1; x++)
                    for (int y = y0; y < y1; y++)
                    {
                        Color c = src.GetPixel(pagRect.Left + x, pagRect.Top + y);
                        if ((c.R + c.G + c.B) / 3 >= 120) arrowBright++;
                    }
                if (arrowBright >= 8) result.HasNextArrow = true;
            }

            // Locate active highlighted square pill (grey highlight behind active page number)
            int pillStart = -1, pillEnd = -1, runStart = -1, bestRunW = 0;
            int minBrightRows = Math.Max(8, (int)(pagRect.Height * 0.24));
            for (int x = 2; x < pagRect.Width - 2; x++)
            {
                int brightRows = 0;
                for (int y = 2; y < pagRect.Height - 2; y++)
                {
                    Color c = src.GetPixel(pagRect.Left + x, pagRect.Top + y);
                    if ((c.R + c.G + c.B) / 3 >= 110) brightRows++;
                }
                if (brightRows >= minBrightRows)
                {
                    if (runStart < 0) runStart = x;
                }
                else if (runStart >= 0)
                {
                    int rw = x - runStart;
                    if (rw >= 7 && rw <= 44 && rw > bestRunW) { bestRunW = rw; pillStart = runStart; pillEnd = x - 1; }
                    runStart = -1;
                }
            }
            if (runStart >= 0)
            {
                int rw = (pagRect.Width - 2) - runStart;
                if (rw >= 7 && rw <= 44 && rw > bestRunW) { bestRunW = rw; pillStart = runStart; pillEnd = pagRect.Width - 3; }
            }

            int activePg = 0;
            if (pillStart >= 0)
            {
                double pillAbsMid = pagRect.Left + (pillStart + pillEnd) * 0.5;
                int bestDist = int.MaxValue;
                foreach (KeyValuePair<int, System.Drawing.Point> kv in result.PageButtonCoords)
                {
                    int d = (int)Math.Abs(kv.Value.X - pillAbsMid);
                    if (d < bestDist && d <= 20)
                    {
                        bestDist = d;
                        activePg = kv.Key;
                    }
                }
                if (activePg == 0)
                {
                    var pillRect = new Rectangle(pagRect.Left + Math.Max(0, pillStart - 3), pagRect.Top,
                        Math.Min(pagRect.Width - Math.Max(0, pillStart - 3), (pillEnd - pillStart) + 7), pagRect.Height);
                    foreach (OcrRowToken kt in RunOcrWords(src, pillRect, 4, 16, 150, 2.8, true))
                    {
                        int pv;
                        if (int.TryParse(Regex.Replace(kt.Text, @"\D", ""), out pv) && pv >= 1 && pv <= 999) { activePg = pv; break; }
                    }
                }
                if (activePg == 0 && (pillStart + pillEnd) * 0.5 < minPgX) activePg = 1;
            }

            if (activePg > maxPg) maxPg = activePg;
            if (maxPg > result.VisiblePages) result.VisiblePages = maxPg;
            if (activePg > 0) result.CurrentPage = activePg;
        }

        private static List<int> ParseMergedPageSequence(string digits)
        {
            if (string.IsNullOrEmpty(digits) || digits.Length < 3) return null;
            for (int firstLen = 1; firstLen <= 2 && firstLen < digits.Length; firstLen++)
            {
                int cur;
                if (!int.TryParse(digits.Substring(0, firstLen), out cur) || cur < 1 || cur > 99) continue;
                var list = new List<int> { cur };
                int pos = firstLen;
                while (pos < digits.Length)
                {
                    cur++;
                    string nextStr = cur.ToString(CultureInfo.InvariantCulture);
                    if (pos + nextStr.Length > digits.Length) break;
                    if (digits.Substring(pos, nextStr.Length) != nextStr) break;
                    list.Add(cur);
                    pos += nextStr.Length;
                }
                if (pos == digits.Length && list.Count >= 2)
                    return list;
            }
            return null;
        }

        private static List<OcrRowToken> RunOcrTokens(Bitmap src, Rectangle roi, int scale, int pad, bool invertText = true)
        {
            return RunOcrCore(src, roi, scale, pad, 42, 1.65, invertText, false);
        }

        private static List<OcrRowToken> RunOcrWords(Bitmap src, Rectangle roi, int scale, int pad, int lowCut, double mult, bool invertText)
        {
            return RunOcrCore(src, roi, scale, pad, lowCut, mult, invertText, true);
        }

        private static List<OcrRowToken> RunOcrCore(Bitmap src, Rectangle roi, int scale, int pad, int lowCut, double mult, bool invertText, bool perWord)
        {
            var tokens = new List<OcrRowToken>();
            var raw = new Bitmap(roi.Width, roi.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(raw))
            {
                g.DrawImage(src, new Rectangle(0, 0, roi.Width, roi.Height), roi, GraphicsUnit.Pixel);
            }

            BitmapData bd = raw.LockBits(new Rectangle(0, 0, roi.Width, roi.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            byte[] buf = new byte[bd.Stride * roi.Height];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            raw.UnlockBits(bd);
            raw.Dispose();

            var pre = new Bitmap(roi.Width, roi.Height, PixelFormat.Format24bppRgb);
            BitmapData pbd = pre.LockBits(new Rectangle(0, 0, roi.Width, roi.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] obuf = new byte[pbd.Stride * roi.Height];
            for (int y = 0; y < roi.Height; y++)
            {
                int sr = y * bd.Stride;
                int dr = y * pbd.Stride;
                for (int x = 0; x < roi.Width; x++)
                {
                    byte b = buf[sr + x * 3], g = buf[sr + x * 3 + 1], r = buf[sr + x * 3 + 2];
                    int mx = Math.Max(r, Math.Max(g, b));
                    int v = invertText
                        ? 255 - Math.Max(0, Math.Min(255, (int)((mx - lowCut) * mult)))
                        : Math.Max(0, Math.Min(255, (int)((mx - 48) * 1.85)));
                    obuf[dr + x * 3] = (byte)v;
                    obuf[dr + x * 3 + 1] = (byte)v;
                    obuf[dr + x * 3 + 2] = (byte)v;
                }
            }
            Marshal.Copy(obuf, 0, pbd.Scan0, obuf.Length);
            pre.UnlockBits(pbd);

            var scaled = new Bitmap(roi.Width * scale + pad * 2, roi.Height * scale + pad * 2);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(pre, new Rectangle(pad, pad, roi.Width * scale, roi.Height * scale), new Rectangle(0, 0, roi.Width, roi.Height), GraphicsUnit.Pixel);
            }
            pre.Dispose();

            using (var ms = new MemoryStream())
            {
                scaled.Save(ms, ImageFormat.Png);
                scaled.Dispose();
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

                    Windows.Graphics.Imaging.BitmapDecoder dec = AwaitWinRt(Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(ras));
                    SoftwareBitmap sbmp = AwaitWinRt(dec.GetSoftwareBitmapAsync());
                    OcrEngine engRu = OcrEngine.TryCreateFromLanguage(new Language("ru"));
                    if (engRu == null) engRu = OcrEngine.TryCreateFromUserProfileLanguages();
                    OcrResult res = engRu != null ? AwaitWinRt(engRu.RecognizeAsync(sbmp)) : null;

                    if (res != null && res.Lines != null)
                    {
                        foreach (OcrLine l in res.Lines)
                        {
                            if (l == null || string.IsNullOrWhiteSpace(l.Text) || l.Words == null || l.Words.Count == 0) continue;
                            if (perWord)
                            {
                                foreach (OcrWord w in l.Words)
                                {
                                    if (string.IsNullOrWhiteSpace(w.Text)) continue;
                                    tokens.Add(new OcrRowToken
                                    {
                                        Text = w.Text.Trim(),
                                        XLeft = w.BoundingRect.X,
                                        XRight = w.BoundingRect.X + w.BoundingRect.Width,
                                        YCenter = w.BoundingRect.Y + w.BoundingRect.Height * 0.5,
                                        Height = w.BoundingRect.Height
                                    });
                                }
                            }
                            else
                            {
                                double xMin = double.MaxValue, xMax = 0, ySum = 0;
                                double hSum = 0;
                                foreach (OcrWord w in l.Words)
                                {
                                    if (w.BoundingRect.X < xMin) xMin = w.BoundingRect.X;
                                    if (w.BoundingRect.X + w.BoundingRect.Width > xMax) xMax = w.BoundingRect.X + w.BoundingRect.Width;
                                    ySum += w.BoundingRect.Y + w.BoundingRect.Height * 0.5;
                                    hSum += w.BoundingRect.Height;
                                }
                                tokens.Add(new OcrRowToken
                                {
                                    Text = l.Text.Trim(),
                                    XLeft = xMin,
                                    XRight = xMax,
                                    YCenter = ySum / l.Words.Count,
                                    Height = hSum / l.Words.Count
                                });
                            }
                        }
                    }
                }
            }
            return tokens;
        }
    }
}
