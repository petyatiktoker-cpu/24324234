using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Forms;

namespace StalcraftAuctionHelper
{
    public sealed class XtraBotEngine
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        private static readonly int CurrentPid = Process.GetCurrentProcess().Id;

        private Thread _auctionThread;
        private CancellationTokenSource _auctionCts;
        private volatile bool _isAuctionRunning;

        private Thread _bidThread;
        private CancellationTokenSource _bidCts;
        private volatile bool _isBidRunning;

        public bool IsAuctionRunning { get { return _isAuctionRunning; } }
        public bool IsBidRunning { get { return _isBidRunning; } }
        public bool IsAnyRunning { get { return _isAuctionRunning || _isBidRunning; } }

        public event Action<string, bool> AuctionStatusChanged;
        public event Action<int, int, long> AuctionCountersChanged; // matches, purchases, expenses
        public event Action<XtraJournalEntry> JournalLogged;
        public event Action RequestMinimizeApp;

        public event Action<XtraBidSession, string> BidSessionUpdated;
        public event Action<bool, string> BidStatusChanged;

        private static bool IsSelfForeground()
        {
            try
            {
                IntPtr hw = GetForegroundWindow();
                if (hw == IntPtr.Zero) return false;
                uint pid;
                GetWindowThreadProcessId(hw, out pid);
                return (int)pid == CurrentPid;
            }
            catch
            {
                return false;
            }
        }

        public void StartAuctionBot(IList<XtraBuyItem> items, XtraBotSettings settings)
        {
            if (_isAuctionRunning) return;
            var enabledItems = new List<XtraBuyItem>();
            if (items != null)
            {
                foreach (XtraBuyItem it in items)
                {
                    if (it != null && it.Enabled) enabledItems.Add(it);
                }
            }

            if (enabledItems.Count == 0)
            {
                RaiseAuctionStatus("Нет включённых предметов", false);
                return;
            }

            _isAuctionRunning = true;
            _auctionCts = new CancellationTokenSource();
            CancellationToken token = _auctionCts.Token;

            _auctionThread = new Thread(() => RunAuctionLoop(enabledItems, settings, token))
            {
                IsBackground = true
            };
            _auctionThread.Start();
        }

        public void StopAuctionBot()
        {
            if (!_isAuctionRunning) return;
            _isAuctionRunning = false;
            if (_auctionCts != null) _auctionCts.Cancel();
            RaiseAuctionStatus("Остановлен", false);
            AddJournal("Бот", "Аукцион", 0, 0, "Бот аукциона остановлен пользователем.");
        }

        public void StartBidMonitor(XtraBidSession session, XtraBotSettings settings)
        {
            if (_isBidRunning || session == null) return;
            _isBidRunning = true;
            _bidCts = new CancellationTokenSource();
            CancellationToken token = _bidCts.Token;
            _bidThread = new Thread(() => RunBidLoop(session, settings, token))
            {
                IsBackground = true
            };
            _bidThread.Start();
        }

        public void StopBidMonitor()
        {
            if (!_isBidRunning) return;
            _isBidRunning = false;
            if (_bidCts != null) _bidCts.Cancel();
            if (BidStatusChanged != null) BidStatusChanged(false, "Мониторинг остановлен");
            AddJournal("Ставка", "Мониторинг", 0, 0, "Мониторинг ставок остановлен.");
        }

        public void EmergencyStopAll()
        {
            StopAuctionBot();
            StopBidMonitor();
        }

        private void RunAuctionLoop(List<XtraBuyItem> items, XtraBotSettings settings, CancellationToken token)
        {
            int matches = 0;
            int purchases = 0;
            long spent = 0;
            long budget = Math.Max(0, settings.SessionBudget);
            bool autoBuy = settings.WorkMode == XtraBotWorkMode.AutoBuy && budget > 0;
            int mouseMs = Math.Max(30, (int)Math.Round(settings.MouseClickDelaySec * 1000m));
            int actionMs = Math.Max(40, (int)Math.Round(settings.ActionDelaySec * 1000m));
            int inputMs = Math.Max(40, (int)Math.Round(settings.InputDelaySec * 1000m));
            int refreshMs = Math.Max(60, (int)Math.Round(settings.SearchRefreshDelaySec * 1000m));
            int scrollMs = Math.Max(30, (int)Math.Round(settings.ScrollDelaySec * 1000m));
            int cycleMs = Math.Max(300, (int)Math.Round(settings.CycleDelaySec * 1000m));

            bool filterConfigured = false;
            var seenObservationKeys = new HashSet<string>(StringComparer.Ordinal);

            try
            {
                // Initial start delay (e.g. 5 sec so user switches to STALCRAFT)
                for (int s = Math.Max(0, settings.StartDelaySec); s > 0; s--)
                {
                    if (token.IsCancellationRequested) return;
                    RaiseAuctionStatus(string.Format("Старт через {0} с — откройте STALCRAFT...", s), true);
                    if (token.WaitHandle.WaitOne(1000)) return;
                }

                // Auto-minimize our window so we never cover STALCRAFT or read our own UI
                if (IsSelfForeground() && RequestMinimizeApp != null)
                {
                    RequestMinimizeApp();
                    token.WaitHandle.WaitOne(350);
                }

                AddJournal("Бот", "Старт", 0, budget, autoBuy
                    ? string.Format("Запущен Автовыкуп (бюджет {0})", XtraCalculatorService.FormatRub(budget))
                    : "Запущено Наблюдение (поиск в игре без кликов выкупа)");

                Rectangle bounds = Screen.PrimaryScreen.Bounds;

                while (!token.IsCancellationRequested)
                {
                    List<XtraBuyItem> cycleItems = ApplyExternalHints(items, settings);
                    if (!autoBuy) seenObservationKeys.Clear();

                    foreach (XtraBuyItem rule in cycleItems)
                    {
                        if (token.IsCancellationRequested) break;
                        if (autoBuy && spent >= budget)
                        {
                            RaiseAuctionStatus("Бюджет исчерпан", false);
                            AddJournal("Бот", "Лимит", 0, spent, "Бюджет сеанса полностью израсходован.");
                            _isAuctionRunning = false;
                            return;
                        }

                        // Guard: never scan or click our own app UI or desktop while Xtra window is focused
                        while (!token.IsCancellationRequested && IsSelfForeground())
                        {
                            RaiseAuctionStatus("Пауза: переключитесь на окно STALCRAFT", true);
                            if (token.WaitHandle.WaitOne(400)) break;
                        }
                        if (token.IsCancellationRequested) break;

                        RaiseAuctionStatus((autoBuy ? "Автовыкуп: " : "Поиск (наблюд.): ") + rule.Name, true);

                        TypeIntoGameSearchBox(bounds, settings, rule.Name, mouseMs, inputMs, token);
                        if (token.IsCancellationRequested) break;

                        ClickNorm(bounds, settings.Calibration.SearchBtnX, settings.Calibration.SearchBtnY, mouseMs, token);
                        if (token.WaitHandle.WaitOne(Math.Max(420, refreshMs))) break;

                        // Configure filter once + verify buyout column sort direction (ascending 2-click default or descending 1-click option)
                        if (!filterConfigured && settings.EnableWithBuyout)
                        {
                            ClickNorm(bounds, settings.Calibration.BuyoutFilterX, settings.Calibration.BuyoutFilterY, mouseMs, token);
                            if (token.WaitHandle.WaitOne(actionMs)) break;
                        }
                        if (settings.SortByBuyout)
                        {
                            EnsureBuyoutSorting(bounds, settings, rule, !filterConfigured, mouseMs, refreshMs, token);
                            if (token.IsCancellationRequested) break;
                        }
                        filterConfigured = true;

                        int pagesToCheck = Math.Max(1, settings.PageLimit);
                        int[] sampledPages = new[] { 7, 10, 13 };
                        int pageLoops = (settings.BulkLots && settings.PageSampling) ? Math.Min(pagesToCheck, sampledPages.Length) : pagesToCheck;
                        int scrollCount = Math.Max(1, Math.Min(15, settings.ScrollPositions));
                        var visitedPageTopSigs = new HashSet<string>(StringComparer.Ordinal);

                        for (int pgIdx = 0; pgIdx < pageLoops; pgIdx++)
                        {
                            if (token.IsCancellationRequested || IsSelfForeground()) break;
                            bool stopItemEarly = false;
                            bool reachedLastPage = false;
                            string pageTopSig = "";
                            string prevScrollSig = "";
                            int knownVisiblePages = 0;
                            int knownCurrentPage = 0;
                            bool knownHasNextArrow = false;
                            var knownPageButtons = new Dictionary<int, System.Drawing.Point>();

                            RaiseAuctionStatus(string.Format("{0}: {1} (стр. {2})", autoBuy ? "Автовыкуп" : "Наблюдение", rule.Name, pgIdx + 1), true);

                            for (int sc = 0; sc <= scrollCount; sc++)
                            {
                                if (token.IsCancellationRequested || IsSelfForeground()) break;

                                RecognizedLot matchToBuy = null;
                                bool scrollEndHit = false;
                                using (Bitmap frame = XtraVisionEngine.CapturePrimaryScreenBitmap())
                                {
                                    RecognizedFrameResult rec = XtraVisionEngine.RecognizeAuctionFrame(frame, settings.Calibration, rule, settings);
                                    if (rec.VisiblePages > knownVisiblePages) knownVisiblePages = rec.VisiblePages;
                                    if (rec.CurrentPage > knownCurrentPage) knownCurrentPage = rec.CurrentPage;
                                    if (rec.HasNextArrow) knownHasNextArrow = true;
                                    foreach (KeyValuePair<int, System.Drawing.Point> kv in rec.PageButtonCoords)
                                        knownPageButtons[kv.Key] = kv.Value;

                                    string curFrameSig = BuildFrameSignature(rec);
                                    if (sc == 0)
                                    {
                                        pageTopSig = curFrameSig;
                                        if (!string.IsNullOrEmpty(pageTopSig)) visitedPageTopSigs.Add(pageTopSig);
                                        if (rec.Lots.Count < 8)
                                        {
                                            // Fewer than 8 rows at top of page (<1 full screen): no more items below and no next page
                                            reachedLastPage = true;
                                            scrollEndHit = true;
                                        }
                                    }
                                    else if (!string.IsNullOrEmpty(curFrameSig) && curFrameSig == prevScrollSig)
                                    {
                                        // Scrolling produced identical rows: reached bottom of this page
                                        scrollEndHit = true;
                                    }
                                    prevScrollSig = curFrameSig;

                                    foreach (RecognizedLot lot in rec.Lots)
                                    {
                                        if (!lot.IsMatch) continue;

                                        if (autoBuy)
                                        {
                                            matches++;
                                            RaiseCounters(matches, purchases, spent);
                                            if (spent + lot.BuyoutPrice <= budget)
                                            {
                                                if (lot.BuyoutPrice > 0)
                                                {
                                                    matchToBuy = lot;
                                                    break;
                                                }
                                            }
                                            else
                                            {
                                                AddJournal("Совпадение", lot.Name, lot.Quantity, lot.BuyoutPrice, "Пропущено: превышает остаток бюджета");
                                            }
                                        }
                                        else
                                        {
                                            string key = string.Format("{0}|{1}|{2}|{3}", lot.Name, lot.Quantity, lot.BuyoutPrice, lot.TimeLeft);
                                            if (seenObservationKeys.Add(key))
                                            {
                                                matches++;
                                                RaiseCounters(matches, purchases, spent);
                                                try { SystemSounds.Beep.Play(); } catch { }
                                                long unitP = (long)Math.Round(lot.UnitPrice);
                                                long dispTotal = lot.BuyoutPrice > 0 ? lot.BuyoutPrice : XtraCalculatorService.ComputeNextBid(lot.BidPrice);
                                                string extraReason = string.IsNullOrEmpty(lot.MatchReason) ? "" : (" • " + lot.MatchReason);
                                                AddJournal("Совпадение", lot.Name, lot.Quantity, dispTotal,
                                                    string.Format("[ВЗЯЛ БЫ • стр.{0}] {1} шт. за {2} ({3}/шт{4})",
                                                        knownCurrentPage > 0 ? knownCurrentPage : (pgIdx + 1),
                                                        lot.Quantity, XtraCalculatorService.FormatRub(dispTotal),
                                                        XtraCalculatorService.FormatRub(unitP), extraReason));
                                            }
                                        }
                                    }

                                    // In AutoBuy mode when sorted ascending by buyout on single lots, stop deep-scanning once prices pass limit
                                    if (autoBuy && matchToBuy == null && settings.SortByBuyout && !settings.SortDescendingSingleClick &&
                                        !settings.BulkLots && rec.Lots.Count > 0 && rule.SinglePriceLimit > 0 &&
                                        rec.Lots[0].UnitPrice > rule.SinglePriceLimit * 1.25)
                                    {
                                        stopItemEarly = true;
                                    }
                                }

                                if (autoBuy && matchToBuy != null)
                                {
                                    if (ExecuteTwoStepBuyout(bounds, matchToBuy, settings, mouseMs, actionMs, token))
                                    {
                                        purchases++;
                                        spent += matchToBuy.BuyoutPrice;
                                        RaiseCounters(matches, purchases, spent);
                                        AddJournal("Покупка", matchToBuy.Name, matchToBuy.Quantity, matchToBuy.BuyoutPrice,
                                            string.Format("Выкуплен лот #{0} ({1} шт.) по {2}/шт",
                                                matchToBuy.Number, matchToBuy.Quantity, XtraCalculatorService.FormatRub((long)Math.Round(matchToBuy.UnitPrice))));
                                        if (token.WaitHandle.WaitOne(refreshMs)) break;
                                        sc--; // Re-scan updated screen from current scroll position
                                        continue;
                                    }
                                }

                                if (stopItemEarly || scrollEndHit) break;

                                if (sc < scrollCount)
                                {
                                    int tblCx = (int)Math.Round(bounds.Left + bounds.Width * (settings.Calibration.TableX + settings.Calibration.TableW * 0.5));
                                    int tblCy = (int)Math.Round(bounds.Top + bounds.Height * (settings.Calibration.TableY + settings.Calibration.TableH * 0.5));
                                    int ticks = Math.Max(4, Math.Min(30, settings.ScrollTicksPerStep > 0 ? settings.ScrollTicksPerStep : 12));
                                    ScrollAtPosition(tblCx, tblCy, ticks, -120);
                                    if (token.WaitHandle.WaitOne(Math.Max(220, scrollMs))) break;
                                }
                            }

                            if (stopItemEarly || reachedLastPage) break;

                            if (pgIdx + 1 < pageLoops)
                            {
                                int curPgNum = knownCurrentPage > 0 ? knownCurrentPage : (pgIdx + 1);
                                int targetPage = curPgNum + 1;

                                if (knownVisiblePages > 0 && curPgNum >= knownVisiblePages && !knownHasNextArrow)
                                    break;
                                if (knownVisiblePages > 0 && knownVisiblePages < 13 && !knownHasNextArrow && pgIdx + 1 >= knownVisiblePages)
                                    break;

                                // If exact page number button (e.g. "2", "3", ... "13") is visible on screen — click it directly (works even when no '>' arrow exists!).
                                System.Drawing.Point pageBtnPt;
                                if (knownPageButtons.TryGetValue(targetPage, out pageBtnPt))
                                {
                                    ClickAbs(bounds.Left + pageBtnPt.X, bounds.Top + pageBtnPt.Y, mouseMs, token);
                                }
                                else if (knownHasNextArrow)
                                {
                                    ClickNorm(bounds, settings.Calibration.NextPageBtnX, settings.Calibration.NextPageBtnY, mouseMs, token);
                                }
                                else
                                {
                                    // Neither page button N+1 nor '>' arrow exists -> reached the true last page
                                    break;
                                }

                                if (token.WaitHandle.WaitOne(Math.Max(450, refreshMs))) break;

                                // Scroll back to the top of the new page so scanning always starts from row #1
                                if (scrollCount > 0)
                                {
                                    int tblCx = (int)Math.Round(bounds.Left + bounds.Width * (settings.Calibration.TableX + settings.Calibration.TableW * 0.5));
                                    int tblCy = (int)Math.Round(bounds.Top + bounds.Height * (settings.Calibration.TableY + settings.Calibration.TableH * 0.5));
                                    int ticksUp = Math.Max(14, scrollCount * Math.Max(4, settings.ScrollTicksPerStep > 0 ? settings.ScrollTicksPerStep : 12) + 4);
                                    ScrollAtPosition(tblCx, tblCy, ticksUp, 120);
                                    if (token.WaitHandle.WaitOne(140)) break;
                                }

                                // Confirm page actually advanced (current page grew & unseen lots appeared); otherwise we hit the last page
                                using (Bitmap chkPost = XtraVisionEngine.CapturePrimaryScreenBitmap())
                                {
                                    RecognizedFrameResult postRec = XtraVisionEngine.RecognizeAuctionFrame(chkPost, settings.Calibration, rule, settings);
                                    if (postRec.Lots.Count == 0) break;
                                    if (knownCurrentPage > 0 && postRec.CurrentPage > 0 && postRec.CurrentPage <= knownCurrentPage) break;
                                    string afterSig = BuildFrameSignature(postRec);
                                    if (!string.IsNullOrEmpty(afterSig) && visitedPageTopSigs.Contains(afterSig)) break;
                                }
                            }
                        }

                        if (token.WaitHandle.WaitOne(actionMs)) break;
                    }

                    RaiseAuctionStatus(autoBuy ? "Пауза между циклами..." : "Наблюдение (ожидание цикла)...", true);
                    if (token.WaitHandle.WaitOne(cycleMs)) break;
                }
            }
            catch (Exception ex)
            {
                AddJournal("Бот", "Ошибка", 0, 0, ex.Message);
            }
            finally
            {
                _isAuctionRunning = false;
                RaiseAuctionStatus("Остановлен", false);
            }
        }

        private static bool ExecuteTwoStepBuyout(Rectangle bounds, RecognizedLot lot, XtraBotSettings settings, int mouseMs, int actionMs, CancellationToken token)
        {
            if (lot == null || settings == null || settings.Calibration == null) return false;
            XtraCalibration cal = settings.Calibration;

            // Step 1: Click the lot row so STALCRAFT expands its action drawer below it
            int rowX = lot.RowWidth > 40
                ? bounds.Left + lot.RowLeft + (int)Math.Round(lot.RowWidth * 0.45)
                : (int)Math.Round(bounds.Left + bounds.Width * (cal.TableX + cal.TableW * 0.45));
            int rowY = bounds.Top + lot.RowTop + Math.Max(12, lot.RowHeight / 2);
            ClickAbs(rowX, rowY, Math.Max(80, actionMs), token);
            if (token.IsCancellationRequested) return false;

            // Step 2: Find "Выкупить лот" inside expanded drawer right beneath clicked row (fallback to calibrated offset)
            int drawerStripTop = Math.Max(0, lot.RowTop + Math.Max(18, lot.RowHeight - 4));
            int drawerStripH = Math.Max(75, (int)Math.Round(bounds.Height * Math.Max(0.055, cal.DrawerOffsetY * 2.0)));
            int tblLeftPx = (int)Math.Round(bounds.Width * cal.TableX);
            int tblWidthPx = Math.Max(200, (int)Math.Round(bounds.Width * cal.TableW));

            int buyX, buyY;
            using (Bitmap afterRow = XtraVisionEngine.CapturePrimaryScreenBitmap())
            {
                if (!XtraVisionEngine.FindPointByKeywordsInRegion(afterRow, new Rectangle(tblLeftPx, drawerStripTop, tblWidthPx, drawerStripH), new[] { "выкупить", "нкупить" }, out buyX, out buyY))
                {
                    buyX = (int)Math.Round(bounds.Left + bounds.Width * cal.BuyoutBtnX);
                    buyY = bounds.Top + lot.RowTop + lot.RowHeight + (int)Math.Round(bounds.Height * cal.DrawerOffsetY * 0.55);
                }
                else
                {
                    buyX += bounds.Left;
                    buyY += bounds.Top;
                }
            }

            ClickAbs(buyX, buyY, Math.Max(120, actionMs), token);
            if (token.IsCancellationRequested) return false;

            // Step 3: Confirmation OK modal ("ОК" / "Подтвердить" / "Да") via OCR center check, or calibrated ConfirmOkX/Y
            int okX, okY;
            using (Bitmap afterBuy = XtraVisionEngine.CapturePrimaryScreenBitmap())
            {
                var okRoi = new Rectangle((int)(bounds.Width * 0.25), (int)(bounds.Height * 0.30), (int)(bounds.Width * 0.50), (int)(bounds.Height * 0.44));
                if (XtraVisionEngine.FindPointByKeywordsInRegion(afterBuy, okRoi, new[] { "ок", "подтверд", "вы уверены", "принять", "да" }, out okX, out okY))
                {
                    ClickAbs(bounds.Left + okX, bounds.Top + okY, mouseMs, token);
                }
                else if (settings.ClickConfirmDialog)
                {
                    okX = (int)Math.Round(bounds.Left + bounds.Width * cal.ConfirmOkX);
                    okY = (int)Math.Round(bounds.Top + bounds.Height * cal.ConfirmOkY);
                    ClickAbs(okX, okY, mouseMs, token);
                }
            }
            return !token.IsCancellationRequested;
        }

        private void RunBidLoop(XtraBidSession session, XtraBotSettings settings, CancellationToken token)
        {
            int mouseMs = Math.Max(30, (int)Math.Round(settings.MouseClickDelaySec * 1000m));
            int actionMs = Math.Max(40, (int)Math.Round(settings.ActionDelaySec * 1000m));
            int cycleMs = Math.Max(1000, (int)Math.Round(settings.CycleDelaySec * 1000m));
            Rectangle bounds = Screen.PrimaryScreen.Bounds;

            try
            {
                if (IsSelfForeground() && RequestMinimizeApp != null)
                {
                    RequestMinimizeApp();
                    token.WaitHandle.WaitOne(350);
                }
                if (BidStatusChanged != null) BidStatusChanged(true,
                    session.Mode == XtraBidWorkMode.AutoOutbid ? "Авто-перебив активен" : "Наблюдение за лотом");
                while (!token.IsCancellationRequested)
                {
                    while (!token.IsCancellationRequested && IsSelfForeground())
                    {
                        if (BidStatusChanged != null) BidStatusChanged(true, "Пауза: переключитесь на окно STALCRAFT");
                        if (token.WaitHandle.WaitOne(400)) break;
                    }
                    if (token.IsCancellationRequested) break;

                    RecognizedLot matchedRow = null;
                    using (Bitmap frame = XtraVisionEngine.CapturePrimaryScreenBitmap())
                    {
                        RecognizedFrameResult full = XtraVisionEngine.RecognizeAuctionFrame(frame, settings.Calibration, null, settings);
                        if (full.Lots.Count > 0)
                        {
                            // Match tracked lot by index or name
                            foreach (RecognizedLot l in full.Lots)
                            {
                                if (!string.IsNullOrEmpty(session.LotName) &&
                                    TradePriceBook.NormalizeText(l.Name) == TradePriceBook.NormalizeText(session.LotName))
                                {
                                    matchedRow = l;
                                    break;
                                }
                            }
                            if (matchedRow == null)
                            {
                                int idx = Math.Max(0, Math.Min(full.Lots.Count - 1, session.SelectedLotIndex - 1));
                                matchedRow = full.Lots[idx];
                            }

                            if (matchedRow != null)
                            {
                                long curBid = matchedRow.BidPrice > 0 ? matchedRow.BidPrice : matchedRow.BuyoutPrice;
                                if (curBid > 0)
                                {
                                    session.CurrentBid = curBid;
                                    session.NextBid = XtraCalculatorService.ComputeNextBid(session.CurrentBid);
                                    if (matchedRow.BuyoutPrice > 0) session.BuyoutPrice = matchedRow.BuyoutPrice;
                                    if (!string.IsNullOrEmpty(matchedRow.TimeLeft)) session.TimeLeft = matchedRow.TimeLeft;
                                }
                            }
                        }
                    }

                    if (session.Mode == XtraBidWorkMode.AutoOutbid &&
                        !session.IsLeading &&
                        session.MaxBidLimit > 0 &&
                        session.NextBid > 0 &&
                        session.NextBid <= session.MaxBidLimit &&
                        (settings.SessionBudget <= 0 || session.NextBid <= settings.SessionBudget))
                    {
                        XtraCalibration cal = settings.Calibration;
                        int tblLeftPx = (int)Math.Round(bounds.Width * cal.TableX);
                        int tblWidthPx = Math.Max(200, (int)Math.Round(bounds.Width * cal.TableW));

                        // Open tracked lot's row drawer if matched on frame
                        int targetDrawerY = (int)Math.Round(bounds.Top + bounds.Height * cal.MakeBidBtnY);
                        if (matchedRow != null)
                        {
                            int rx = bounds.Left + matchedRow.RowLeft + (int)Math.Round(matchedRow.RowWidth * 0.45);
                            int ry = bounds.Top + matchedRow.RowTop + Math.Max(12, matchedRow.RowHeight / 2);
                            ClickAbs(rx, ry, Math.Max(80, actionMs), token);
                            if (token.IsCancellationRequested) break;
                            targetDrawerY = bounds.Top + matchedRow.RowTop + matchedRow.RowHeight + (int)Math.Round(bounds.Height * cal.DrawerOffsetY * 0.55);
                        }

                        int bidBtnX = (int)Math.Round(bounds.Left + bounds.Width * cal.MakeBidBtnX);
                        int bidBtnY = targetDrawerY;
                        int bidInX = (int)Math.Round(bounds.Left + bounds.Width * cal.BidInputX);
                        int bidInY = targetDrawerY;

                        if (matchedRow != null)
                        {
                            using (Bitmap afterRow = XtraVisionEngine.CapturePrimaryScreenBitmap())
                            {
                                int dTop = Math.Max(0, matchedRow.RowTop + Math.Max(18, matchedRow.RowHeight - 4));
                                int dH = Math.Max(75, (int)Math.Round(bounds.Height * Math.Max(0.055, cal.DrawerOffsetY * 2.0)));
                                int fx, fy;
                                if (XtraVisionEngine.FindPointByKeywordsInRegion(afterRow, new Rectangle(tblLeftPx, dTop, tblWidthPx, dH), new[] { "сделать ставку", "ставку" }, out fx, out fy))
                                {
                                    bidBtnX = bounds.Left + fx;
                                    bidBtnY = bounds.Top + fy;
                                    bidInY = bidBtnY;
                                    bidInX = (int)Math.Round(bounds.Left + Math.Max(bounds.Width * cal.TableX + 40, fx - tblWidthPx * 0.22));
                                }
                            }
                        }

                        ClickAbs(bidInX, bidInY, mouseMs, token);
                        if (token.IsCancellationRequested) break;
                        SendCtrlA();
                        Thread.Sleep(25);
                        TypeDigits(session.NextBid.ToString(CultureInfo.InvariantCulture));
                        Thread.Sleep(45);
                        ClickAbs(bidBtnX, bidBtnY, actionMs, token);
                        if (token.IsCancellationRequested) break;

                        if (settings.ClickConfirmDialog)
                        {
                            using (Bitmap afterBid = XtraVisionEngine.CapturePrimaryScreenBitmap())
                            {
                                var okRoi = new Rectangle((int)(bounds.Width * 0.25), (int)(bounds.Height * 0.30), (int)(bounds.Width * 0.50), (int)(bounds.Height * 0.44));
                                int okX, okY;
                                if (XtraVisionEngine.FindPointByKeywordsInRegion(afterBid, okRoi, new[] { "ок", "подтверд", "вы уверены", "принять", "да" }, out okX, out okY))
                                    ClickAbs(bounds.Left + okX, bounds.Top + okY, mouseMs, token);
                            }
                        }

                        session.MyLastBid = session.NextBid;
                        session.CurrentBid = session.NextBid;
                        session.NextBid = XtraCalculatorService.ComputeNextBid(session.CurrentBid);
                        AddJournal("Ставка", session.LotName ?? "Лот", session.Quantity, session.MyLastBid,
                            string.Format("Авто-ставка (ком. {0:0.#}%, лимит {1})", settings.CommissionPct, XtraCalculatorService.FormatRub(session.MaxBidLimit)));
                    }

                    if (BidSessionUpdated != null) BidSessionUpdated(session, session.PositionText);
                    if (token.WaitHandle.WaitOne(cycleMs)) break;
                }
            }
            catch (Exception ex)
            {
                AddJournal("Ставка", "Ошибка", 0, 0, ex.Message);
            }
            finally
            {
                _isBidRunning = false;
                if (BidStatusChanged != null) BidStatusChanged(false, "Мониторинг остановлен");
            }
        }

        private static List<XtraBuyItem> ApplyExternalHints(List<XtraBuyItem> baseItems, XtraBotSettings settings)
        {
            if (!settings.UseExternalMonitor) return baseItems;
            List<ExternalMonitorTarget> hints = XtraStorage.LoadExternalMonitor(settings.ExternalMonitorPath);
            if (hints.Count == 0) return baseItems;

            var list = new List<XtraBuyItem>();
            foreach (XtraBuyItem it in baseItems)
            {
                var copy = new XtraBuyItem
                {
                    CatalogItemId = it.CatalogItemId,
                    Name = it.Name,
                    Enabled = it.Enabled,
                    SinglePriceLimit = it.SinglePriceLimit,
                    BulkPriceLimit = it.BulkPriceLimit,
                    MinStack = it.MinStack,
                    MaxStack = it.MaxStack,
                    IconKind = it.IconKind
                };
                foreach (ExternalMonitorTarget h in hints)
                {
                    if (h != null && !string.IsNullOrEmpty(h.name) &&
                        string.Equals(TradePriceBook.NormalizeText(h.name), TradePriceBook.NormalizeText(it.Name), StringComparison.Ordinal))
                    {
                        if (h.enabled.HasValue) copy.Enabled = h.enabled.Value;
                        if (h.single_limit.HasValue && h.single_limit.Value > 0) copy.SinglePriceLimit = Math.Min(copy.SinglePriceLimit, h.single_limit.Value);
                        if (h.bulk_limit.HasValue && h.bulk_limit.Value > 0) copy.BulkPriceLimit = Math.Min(copy.BulkPriceLimit, h.bulk_limit.Value);
                    }
                }
                if (copy.Enabled) list.Add(copy);
            }
            return list;
        }

        private static string BuildFrameSignature(RecognizedFrameResult rec)
        {
            if (rec == null || rec.Lots == null || rec.Lots.Count == 0) return "";
            RecognizedLot first = rec.Lots[0];
            RecognizedLot last = rec.Lots[rec.Lots.Count - 1];
            return string.Format("{0}|{1}|{2}|{3}|{4}|{5}",
                rec.Lots.Count, first.BuyoutPrice, first.TimeLeft, last.BuyoutPrice, last.TimeLeft, last.Name);
        }

        private void RaiseAuctionStatus(string status, bool running)
        {
            if (AuctionStatusChanged != null) AuctionStatusChanged(status, running);
        }

        private void RaiseCounters(int m, int p, long e)
        {
            if (AuctionCountersChanged != null) AuctionCountersChanged(m, p, e);
        }

        private void AddJournal(string kind, string item, int qty, long price, string msg)
        {
            if (JournalLogged != null)
            {
                JournalLogged(new XtraJournalEntry
                {
                    Timestamp = DateTime.Now,
                    Kind = kind,
                    ItemName = item,
                    Quantity = qty,
                    TotalPrice = price,
                    UnitPrice = qty > 0 ? (long)Math.Round((double)price / qty) : price,
                    Message = msg
                });
            }
        }

        private static void ClickNorm(Rectangle bounds, double nx, double ny, int delayMs, CancellationToken token)
        {
            int x = (int)Math.Round(bounds.Left + bounds.Width * nx);
            int y = (int)Math.Round(bounds.Top + bounds.Height * ny);
            ClickAbs(x, y, delayMs, token);
        }

        private static void ClickAbs(int x, int y, int delayMs, CancellationToken token)
        {
            NativeMethods.SetCursorPos(x, y);
            if (token.WaitHandle.WaitOne(40)) return;
            int cb = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            var down = new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE, U = new NativeMethods.InputUnion { mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN } } } };
            var up = new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE, U = new NativeMethods.InputUnion { mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP } } } };
            NativeMethods.SendInput(1, down, cb);
            Thread.Sleep(45);
            NativeMethods.SendInput(1, up, cb);
            token.WaitHandle.WaitOne(Math.Max(20, delayMs));
        }

        public static void ScrollTableCenter(XtraBotSettings settings)
        {
            if (settings == null || settings.Calibration == null) return;
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            int tblCx = (int)Math.Round(bounds.Left + bounds.Width * (settings.Calibration.TableX + settings.Calibration.TableW * 0.5));
            int tblCy = (int)Math.Round(bounds.Top + bounds.Height * (settings.Calibration.TableY + settings.Calibration.TableH * 0.5));
            int ticks = Math.Max(4, Math.Min(30, settings.ScrollTicksPerStep > 0 ? settings.ScrollTicksPerStep : 12));
            ScrollAtPosition(tblCx, tblCy, ticks, -120);
        }

        public static void ScrollPageSequenceTest(XtraBotSettings settings)
        {
            if (settings == null || settings.Calibration == null) return;
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            int tblCx = (int)Math.Round(bounds.Left + bounds.Width * (settings.Calibration.TableX + settings.Calibration.TableW * 0.5));
            int tblCy = (int)Math.Round(bounds.Top + bounds.Height * (settings.Calibration.TableY + settings.Calibration.TableH * 0.5));
            int steps = Math.Max(1, Math.Min(15, settings.ScrollPositions));
            int ticks = Math.Max(4, Math.Min(30, settings.ScrollTicksPerStep > 0 ? settings.ScrollTicksPerStep : 12));
            int stepPause = Math.Max(260, (int)(settings.ScrollDelaySec * 1000m));
            for (int i = 0; i < steps; i++)
            {
                ScrollAtPosition(tblCx, tblCy, ticks, -120);
                if (i + 1 < steps) Thread.Sleep(stepPause);
            }
        }

        private static void EnsureBuyoutSorting(Rectangle bounds, XtraBotSettings settings, XtraBuyItem rule, bool initialPass, int mouseMs, int refreshMs, CancellationToken token)
        {
            using (Bitmap chkBmp = XtraVisionEngine.CapturePrimaryScreenBitmap())
            {
                RecognizedFrameResult chkRec = XtraVisionEngine.RecognizeAuctionFrame(chkBmp, settings.Calibration, rule, settings);
                if (!settings.SortDescendingSingleClick)
                {
                    // Ascending (от меньшей к большей): 2 клика по фильтру (либо 1 клик, если уже включена ▼)
                    if (XtraVisionEngine.IsSortedByBuyoutAscending(chkRec)) return;
                    if (!initialPass && chkRec.Lots.Count < 2) return;

                    if (XtraVisionEngine.IsSortedByBuyoutDescending(chkRec))
                    {
                        ClickNorm(bounds, settings.Calibration.BuyoutSortHeaderX, settings.Calibration.BuyoutSortHeaderY, mouseMs, token);
                    }
                    else
                    {
                        ClickNorm(bounds, settings.Calibration.BuyoutSortHeaderX, settings.Calibration.BuyoutSortHeaderY, mouseMs, token);
                        if (token.WaitHandle.WaitOne(2000)) return;
                        ClickNorm(bounds, settings.Calibration.BuyoutSortHeaderX, settings.Calibration.BuyoutSortHeaderY, mouseMs, token);
                    }
                    token.WaitHandle.WaitOne(Math.Max(1000, refreshMs));
                }
                else
                {
                    // Descending (от большей к меньшей): 1 клик по фильтру
                    if (XtraVisionEngine.IsSortedByBuyoutDescending(chkRec)) return;
                    if (!initialPass && chkRec.Lots.Count < 2) return;

                    ClickNorm(bounds, settings.Calibration.BuyoutSortHeaderX, settings.Calibration.BuyoutSortHeaderY, mouseMs, token);
                    token.WaitHandle.WaitOne(Math.Max(1000, refreshMs));
                }
            }
        }

        private static void ScrollAtPosition(int x, int y, int ticks, int deltaPerTick)
        {
            NativeMethods.SetCursorPos(x, y);
            Thread.Sleep(55);
            for (int i = 0; i < ticks; i++)
            {
                SendMouseWheel(deltaPerTick);
                Thread.Sleep(16);
            }
        }

        private static void SendMouseWheel(int delta)
        {
            var inp = new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE, U = new NativeMethods.InputUnion { mi = new NativeMethods.MOUSEINPUT { dwFlags = 0x0800, mouseData = unchecked((uint)delta) } } } };
            NativeMethods.SendInput(1, inp, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void TypeIntoGameSearchBox(Rectangle bounds, XtraBotSettings settings, string text, int mouseMs, int inputMs, CancellationToken token)
        {
            bool clipOk = !settings.SearchUseUnicode && SetClipboardTextSta(text);

            // Firm single click inside Search box + focus settle so DirectX game input reliably activates
            ClickNorm(bounds, settings.Calibration.SearchInputX, settings.Calibration.SearchInputY, Math.Max(110, mouseMs), token);
            if (token.IsCancellationRequested) return;

            SendCtrlA();
            Thread.Sleep(55);
            SendSingleKey(NativeMethods.VK_BACK);
            Thread.Sleep(55);
            SendSingleKey(NativeMethods.VK_BACK);
            Thread.Sleep(40);

            if (!settings.SearchUseUnicode && clipOk)
            {
                SendCtrlV();
            }
            else
            {
                SendUnicodeString(text);
            }
            token.WaitHandle.WaitOne(Math.Max(130, inputMs));
        }

        private static bool SetClipboardTextSta(string text)
        {
            if (System.Windows.Application.Current == null) return false;
            bool ok = false;
            System.Windows.Application.Current.Dispatcher.Invoke((Action)(() =>
            {
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    try
                    {
                        System.Windows.Clipboard.SetDataObject(text ?? "", true);
                        ok = true;
                        return;
                    }
                    catch
                    {
                        Thread.Sleep(30);
                    }
                }
            }));
            return ok;
        }

        private static void SendCtrlA() { SendSteppedCombo(NativeMethods.VK_LCONTROL, NativeMethods.VK_A); }
        private static void SendCtrlV() { SendSteppedCombo(NativeMethods.VK_LCONTROL, NativeMethods.VK_V); }

        private static void SendSteppedCombo(ushort modVk, ushort keyVk)
        {
            int cb = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            ushort sMod = (ushort)NativeMethods.MapVirtualKey(modVk, 0);
            ushort sKey = (ushort)NativeMethods.MapVirtualKey(keyVk, 0);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = modVk, wScan = sMod } } } }, cb);
            Thread.Sleep(30);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = keyVk, wScan = sKey } } } }, cb);
            Thread.Sleep(30);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = keyVk, wScan = sKey, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } } }, cb);
            Thread.Sleep(25);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = modVk, wScan = sMod, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } } }, cb);
        }

        private static void SendSingleKey(ushort vk)
        {
            int cb = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            ushort sc = (ushort)NativeMethods.MapVirtualKey(vk, 0);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = sc } } } }, cb);
            Thread.Sleep(20);
            NativeMethods.SendInput(1, new[] { new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = sc, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } } }, cb);
        }

        private static void SendUnicodeString(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int cb = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            foreach (char ch in text)
            {
                var pair = new[]
                {
                    new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = NativeMethods.KEYEVENTF_UNICODE } } },
                    new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = NativeMethods.KEYEVENTF_UNICODE | NativeMethods.KEYEVENTF_KEYUP } } }
                };
                NativeMethods.SendInput(2, pair, cb);
                Thread.Sleep(8);
            }
        }

        private static void TypeDigits(string s)
        {
            int cb = Marshal.SizeOf(typeof(NativeMethods.INPUT));
            foreach (char ch in s)
            {
                if (ch < '0' || ch > '9') continue;
                ushort vk = (ushort)(0x30 + (ch - '0'));
                ushort sc = (ushort)NativeMethods.MapVirtualKey(vk, 0);
                var inputs = new[]
                {
                    new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = sc } } },
                    new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD, U = new NativeMethods.InputUnion { ki = new NativeMethods.KEYBDINPUT { wVk = vk, wScan = sc, dwFlags = NativeMethods.KEYEVENTF_KEYUP } } }
                };
                NativeMethods.SendInput(2, inputs, cb);
                Thread.Sleep(15);
            }
        }
    }
}
