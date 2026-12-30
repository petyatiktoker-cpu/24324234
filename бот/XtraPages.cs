using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace StalcraftAuctionHelper
{
    public sealed class XtraWorkspaceHost
    {
        private readonly Window _owner;
        private readonly AppConfig _config;
        private readonly StalcraftApiClient _apiClient;
        private readonly ItemDatabaseService _itemDb;
        private readonly IconCacheService _iconCache;
        private readonly XtraBotEngine _botEngine;
        private readonly XtraBotSettings _settings;
        private readonly List<XtraBuyItem> _items;
        private readonly List<XtraJournalEntry> _journal;
        private readonly Action _saveConfigCallback;
        private readonly Action<int> _navigatePageCallback;

        // Dashboard (Page 0)
        private Ellipse _dashStatusDot;
        private TextBlock _lblDashStatus;
        private Button _btnDashStartStop;
        private Button _btnModeObserve;
        private Button _btnModeAutoBuy;
        private TextBlock _lblMatchesCount;
        private TextBlock _lblPurchasedCount;
        private TextBlock _lblExpensesSum;
        private TextBlock _lblExpensesBudget;
        private TextBlock _lblItemsSelectedCount;
        private TextBox _txtItemSearch;
        private StackPanel _itemsTablePanel;
        private Grid _dashItemsView;
        private Grid _dashHistoryView;
        private Button _btnDashTabItems;
        private Button _btnDashTabHistory;
        private ComboBox _cmbDashHistFilter;
        private StackPanel _dashObserverMatchesPanel;
        private TextBlock _lblDashLatestMatch;
        private TextBlock _lblStartGuideWait;
        private Button _btnAnalyzeMarket;

        // Bids (Page 1)
        private ComboBox _cmbBidLots;
        private Border _bidLotVisualBox;
        private Image _imgBidLotStrip;
        private TextBlock _lblBidPosition;
        private TextBlock _lblBidCurrent;
        private TextBlock _lblBidNext;
        private TextBlock _lblBidBuyout;
        private TextBox _txtBidLastMine;
        private TextBox _txtBidMaxLimit;
        private ComboBox _cmbBidMode;
        private TextBlock _lblBidModeHint;
        private Button _btnBidRunStop;
        private Button _btnBidReadGame;
        private XtraBidSession _bidSession = new XtraBidSession
        {
            LotName = "",
            Quantity = 1,
            CurrentBid = 0,
            NextBid = 0,
            BuyoutPrice = 0,
            Mode = XtraBidWorkMode.ObserveWithoutClicks,
            SourceLabel = "",
            IsFromScreenshot = false
        };
        private readonly List<RecognizedLot> _bidFrameLots = new List<RecognizedLot>();
        private readonly List<BitmapSource> _bidLotStrips = new List<BitmapSource>();

        // Buy Price Calculator (Page 2)
        private ComboBox _cmbCalcItem;
        private TextBlock _lblCalcPickedExtra;
        private string _calcSelectedCatalogId = "";
        private string _calcSelectedCatalogName = "";
        private Button _btnCalcMarketMode;
        private Button _btnCalcCustomMode;
        private TextBox _txtCalcLotSize;
        private TextBox _txtCalcSaleUnit;
        private TextBox _txtCalcCommission;
        private TextBox _txtCalcProfitPct;
        private TextBlock _lblCalcSourceSubtitle;
        private TextBlock _lblCalcModeHint;
        private string _calcLastItemKey = "";
        private readonly Dictionary<string, long> _customCalcSalePrices = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private TextBlock _lblCalcLimitUnitBig;
        private TextBlock _lblCalcCmpSingle;
        private TextBlock _lblCalcCmpBulk;
        private TextBlock _lblCalcSaleTotal;
        private TextBlock _lblCalcCommVal;
        private TextBlock _lblCalcNetRev;
        private TextBlock _lblCalcPurchaseTotal;
        private TextBlock _lblCalcNetProfit;
        private TextBlock _lblCalcMarketOffers;
        private TextBlock _lblCalcMarketSales;
        private Border[] _presetCards = new Border[4];
        private TextBlock[] _presetPriceTexts = new TextBlock[4];
        private TextBlock[] _presetSubTexts = new TextBlock[4];
        private ComboBox _cmbCalcApplyTarget;
        private TextBlock _lblCalcApplySummary;
        private XtraMarketSnapshot _lastMarketSnap;
        private bool _calcSyncLock;

        // Journal (Page 3)
        private ComboBox _cmbJournalFilter;
        private TextBlock _lblJournalStats;
        private StackPanel _journalListPanel;

        // Frame Check (Page 4)
        private Image _imgFramePreview;
        private Border _frameZoomViewport;
        private Grid _frameZoomSurface;
        private ScaleTransform _frameScaleTr;
        private TranslateTransform _frameTransTr;
        private TextBlock _lblFrameZoomPct;
        private TextBlock _lblFrameDimensions;
        private TextBlock _lblFrameFooterInfo;
        private ComboBox _cmbFrameTargetItem;
        private TextBlock _lblFrameSummary;
        private StackPanel _frameLotsPanel;
        private System.Drawing.Bitmap _lastFrameBmp;
        private RecognizedFrameResult _lastFrameRes;
        private BitmapSource _lastAnnotatedSource;
        private Button _btnCapture4s;

        // Calibration (Page 5)
        private Button _btnCalTestScroll;
        private Image _imgCalFrame;
        private Canvas _calOverlayCanvas;
        private Border _calZoomViewport;
        private Grid _calZoomSurface;
        private ScaleTransform _calScaleTr;
        private TranslateTransform _calTransTr;
        private TextBlock _lblCalZoomPct;
        private TextBlock _lblCalCanvasHint;
        private TextBlock _lblCalActiveBanner;
        private TextBlock _lblCalActiveGuide;
        private TextBlock _lblCalRoiPx;
        private Button _btnCalCapture3s;
        private TextBox _calTableX, _calTableY, _calTableW, _calTableH, _calDrawerOffsetY;
        private TextBox _calSearchX, _calSearchY, _calSearchBtnX, _calSearchBtnY;
        private TextBox _calBuyFilterX, _calBuyFilterY, _calSortX, _calSortY;
        private TextBox _calBuyBtnX, _calBuyBtnY, _calBidInX, _calBidInY;
        private TextBox _calMakeBidX, _calMakeBidY, _calOkX, _calOkY, _calNextX, _calNextY;
        private TextBlock _lblCalStatus;
        private string _calActiveTargetKey = "TableROI";
        private bool _calDraggingRoi;
        private Point _calDragStartPx;
        private bool _calPanning;
        private Point _calPanStartView;
        private bool _calUpdatingText;
        private readonly Dictionary<string, TextBlock> _calRowPxLabels = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Border> _calRowBorders = new Dictionary<string, Border>();

        // Settings (Page 6)
        private CheckBox _setSingleLots;
        private CheckBox _setBulkLots;
        private CheckBox _setPageSampling;
        private CheckBox _setSortBuyout;
        private ComboBox _setSortDir;
        private CheckBox _setEnableBuyout;
        private TextBox _setPageLimit;
        private TextBox _setScrollPos;
        private TextBox _setScrollTicks;
        private CheckBox _setClickConfirm;
        private CheckBox _setSearchUnicode;
        private CheckBox _setAutoCommCheck;
        private CheckBox _setIncludeBidsCheck;
        private TextBox _setCommissionPct;
        private TextBox _setTargetProfitPct;
        private CheckBox _setUseMonitor;
        private TextBox _setSessionBudget;
        private TextBox _setStartDelay;
        private TextBox _setCycleDelay;
        private TextBox _setMouseDelay;
        private TextBox _setActionDelay;
        private TextBox _setScrollDelay;
        private TextBox _setInputDelay;
        private TextBox _setSearchDelay;
        private TextBlock _lblSettingsApiStatus;
        private TextBlock _lblSettingsStatusMsg;

        private bool _lastBotRunning;
        private string _lastBotStatus = "Остановлен";
        private int _lastMatchesVal;
        private int _lastPurchasesVal;
        private long _lastExpensesVal;

        public event Action<string, bool> BotStatusUpdated;
        public event Action<int, int, long> BotCountersUpdated;
        public event Action JournalUpdated;
        public event Action<XtraBidSession> BidSessionSyncUpdated;

        public XtraBotEngine Engine { get { return _botEngine; } }
        public XtraBotSettings Settings { get { return _settings; } }

        public XtraWorkspaceHost(
            Window owner,
            AppConfig config,
            StalcraftApiClient apiClient,
            ItemDatabaseService itemDb,
            IconCacheService iconCache,
            Action saveConfigCallback,
            Action<int> navigatePageCallback)
        {
            _owner = owner;
            _config = config;
            _apiClient = apiClient;
            _itemDb = itemDb;
            _iconCache = iconCache;
            _saveConfigCallback = saveConfigCallback;
            _navigatePageCallback = navigatePageCallback;

            _botEngine = new XtraBotEngine();
            _settings = XtraStorage.LoadSettings();
            _items = XtraStorage.LoadItems(_itemDb);
            _journal = XtraStorage.LoadJournal();

            WireBotEngineEvents();
        }

        private void WireBotEngineEvents()
        {
            _botEngine.AuctionStatusChanged += delegate(string text, bool running)
            {
                DispatchUi(delegate
                {
                    _lastBotRunning = running;
                    _lastBotStatus = text ?? "Остановлен";
                    if (_lblDashStatus != null) _lblDashStatus.Text = _lastBotStatus;
                    if (_dashStatusDot != null)
                        _dashStatusDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;
                    if (_btnDashStartStop != null)
                    {
                        _btnDashStartStop.Content = running ? "■  Остановить" : "▶  Запустить";
                        _btnDashStartStop.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGold"];
                    }
                    if (BotStatusUpdated != null) BotStatusUpdated(_lastBotStatus, running);
                });
            };

            _botEngine.AuctionCountersChanged += delegate(int matches, int purchases, long expenses)
            {
                DispatchUi(delegate
                {
                    _lastMatchesVal = matches;
                    _lastPurchasesVal = purchases;
                    _lastExpensesVal = expenses;
                    if (_lblMatchesCount != null) _lblMatchesCount.Text = matches.ToString(CultureInfo.InvariantCulture);
                    if (_lblPurchasedCount != null) _lblPurchasedCount.Text = purchases.ToString(CultureInfo.InvariantCulture);
                    if (_lblExpensesSum != null) _lblExpensesSum.Text = XtraCalculatorService.FormatRub(expenses);
                    if (BotCountersUpdated != null) BotCountersUpdated(matches, purchases, expenses);
                });
            };

            _botEngine.JournalLogged += delegate(XtraJournalEntry entry)
            {
                DispatchUi(delegate
                {
                    _journal.Insert(0, entry);
                    if (_journal.Count > 300) _journal.RemoveAt(_journal.Count - 1);
                    XtraStorage.SaveJournal(_journal);
                    RefreshJournalUi();
                    if (JournalUpdated != null) JournalUpdated();
                });
            };

            _botEngine.BidSessionUpdated += delegate(XtraBidSession session, string statusMsg)
            {
                DispatchUi(delegate
                {
                    _bidSession = session;
                    RefreshBidUi();
                    if (BidSessionSyncUpdated != null) BidSessionSyncUpdated(session);
                });
            };

            _botEngine.BidStatusChanged += delegate(bool running, string msg)
            {
                DispatchUi(delegate
                {
                    UpdateBidRunButton(running);
                    if (_lblBidModeHint != null && !string.IsNullOrEmpty(msg))
                        _lblBidModeHint.Text = msg;
                    if (BidSessionSyncUpdated != null) BidSessionSyncUpdated(_bidSession);
                });
            };

            _botEngine.RequestMinimizeApp += delegate
            {
                DispatchUi(delegate
                {
                    if (_owner != null && _owner.IsVisible && _owner.WindowState != WindowState.Minimized)
                        _owner.WindowState = WindowState.Minimized;
                });
            };
        }

        public void ToggleAuctionBotFromOverlay()
        {
            if (_botEngine.IsAuctionRunning) _botEngine.StopAuctionBot();
            else _botEngine.StartAuctionBot(_items, _settings);
        }

        public void ToggleWorkModeFromOverlay()
        {
            SetWorkMode(_settings.WorkMode == XtraBotWorkMode.Observation ? XtraBotWorkMode.AutoBuy : XtraBotWorkMode.Observation);
        }

        public void ToggleBidMonitorFromOverlay()
        {
            if (_botEngine.IsBidRunning) _botEngine.StopBidMonitor();
            else if (_bidSession != null && _bidSession.CurrentBid > 0) _botEngine.StartBidMonitor(_bidSession, _settings);
        }

        public void PushOverlaySnapshot(OverlayWindow ov)
        {
            if (ov == null) return;
            ov.UpdateXtraAuctionState(_lastBotRunning, _lastBotStatus, _settings.WorkMode == XtraBotWorkMode.Observation, _lastMatchesVal, _lastPurchasesVal, _lastExpensesVal, _settings.SessionBudget);
            ov.UpdateXtraObserverHistory(_journal);
            ov.UpdateXtraBidState(_botEngine.IsBidRunning, _bidSession);
        }

        private void DispatchUi(Action act)
        {
            if (Application.Current == null || Application.Current.Dispatcher == null) return;
            if (Application.Current.Dispatcher.CheckAccess()) act();
            else Application.Current.Dispatcher.BeginInvoke(act);
        }

        public void EmergencyStopAll()
        {
            _botEngine.EmergencyStopAll();
        }

        public Grid[] BuildPages()
        {
            var pages = new[]
            {
                BuildAuctionDashboardPage(),
                BuildBidMonitorPage(),
                BuildCalculatorPage(),
                BuildJournalPage(),
                BuildFrameCheckPage(),
                BuildCalibrationPage(),
                BuildSettingsPage()
            };

            RefreshDashboardItems();
            RefreshBidUi();
            RefreshCalculatorItemList();
            RecalculateBuyPrice();
            RefreshJournalUi();
            BindCalibrationUi();
            BindSettingsUi();
            return pages;
        }

        // =====================================================================
        // PAGE 0: АУКЦИОН (Dashboard)
        // =====================================================================
        private Grid BuildAuctionDashboardPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Summary bar
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Items card
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Guide card

            // Top bar
            var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftTitle = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            leftTitle.Children.Add(new TextBlock
            {
                Text = "Аукцион",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });

            var riskPill = new Border
            {
                Background = WpfTheme.AmberDark,
                BorderBrush = FreezeBrush("#4D3B18"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(14, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Автоматизация UI игры может нарушать правила EXBO. Используйте режим наблюдения или осторожные задержки."
            };
            var riskRow = new StackPanel { Orientation = Orientation.Horizontal };
            riskRow.Children.Add(WpfTheme.CreateSvgIcon(
                "M 10.29 3.86 L 1.82 18 A 2 2 0 0 0 3.53 21 H 20.47 A 2 2 0 0 0 22.18 18 L 13.71 3.86 A 2 2 0 0 0 10.29 3.86 Z M 12 9 V 13 M 12 17 H 12.01",
                WpfTheme.Gold, 13, 1.8));
            riskRow.Children.Add(new TextBlock
            {
                Text = "Риск блокировки",
                Foreground = WpfTheme.Gold,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(6, 0, 0, 0)
            });
            riskPill.Child = riskRow;
            leftTitle.Children.Add(riskPill);

            var rightCtrl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _dashStatusDot = new Ellipse { Width = 8, Height = 8, Fill = WpfTheme.TextMuted, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblDashStatus = new TextBlock { Text = "Остановлен", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            _btnDashStartStop = new Button { Content = "▶  Запустить", Height = 36, Padding = new Thickness(18, 0, 18, 0) };
            _btnDashStartStop.Style = (Style)Application.Current.Resources["BtnGold"];
            _btnDashStartStop.Click += delegate
            {
                if (_botEngine.IsAuctionRunning) _botEngine.StopAuctionBot();
                else _botEngine.StartAuctionBot(_items, _settings);
            };
            rightCtrl.Children.Add(_dashStatusDot);
            rightCtrl.Children.Add(_lblDashStatus);
            rightCtrl.Children.Add(_btnDashStartStop);

            Grid.SetColumn(leftTitle, 0);
            Grid.SetColumn(rightCtrl, 1);
            header.Children.Add(leftTitle);
            header.Children.Add(rightCtrl);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            // Summary KPI + mode strip
            var summaryGrid = new Grid();
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var modeBlock = new StackPanel();
            modeBlock.Children.Add(new TextBlock { Text = "Режим работы", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 0, 0, 10) });
            var segWrap = new Border { Background = WpfTheme.BgInput, BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(3) };
            var segGrid = new Grid();
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _btnModeObserve = new Button { Content = "Наблюдение", Height = 30, FontSize = 12 };
            _btnModeAutoBuy = new Button { Content = "Автовыкуп", Height = 30, FontSize = 12 };
            _btnModeObserve.Click += delegate { SetWorkMode(XtraBotWorkMode.Observation); };
            _btnModeAutoBuy.Click += delegate { SetWorkMode(XtraBotWorkMode.AutoBuy); };
            Grid.SetColumn(_btnModeObserve, 0);
            Grid.SetColumn(_btnModeAutoBuy, 1);
            segGrid.Children.Add(_btnModeObserve);
            segGrid.Children.Add(_btnModeAutoBuy);
            segWrap.Child = segGrid;
            modeBlock.Children.Add(segWrap);
            Grid.SetColumn(modeBlock, 0);
            summaryGrid.Children.Add(modeBlock);

            _lblMatchesCount = new TextBlock { Text = "0", Foreground = WpfTheme.TextPrimary, FontSize = 24, FontWeight = FontWeights.Bold };
            var colMatches = MakeKpiColumn("Совпадения", _lblMatchesCount, null);
            Grid.SetColumn(colMatches, 1);
            summaryGrid.Children.Add(colMatches);

            _lblPurchasedCount = new TextBlock { Text = "0", Foreground = WpfTheme.TextPrimary, FontSize = 24, FontWeight = FontWeights.Bold };
            var colPurchased = MakeKpiColumn("Куплено лотов", _lblPurchasedCount, null);
            Grid.SetColumn(colPurchased, 2);
            summaryGrid.Children.Add(colPurchased);

            _lblExpensesSum = new TextBlock { Text = "0 ₽", Foreground = WpfTheme.TextPrimary, FontSize = 24, FontWeight = FontWeights.Bold };
            _lblExpensesBudget = new TextBlock { Text = "из " + XtraCalculatorService.FormatRub(_settings.SessionBudget), Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 0) };
            var colExp = MakeKpiColumn("Расходы", _lblExpensesSum, _lblExpensesBudget);
            Grid.SetColumn(colExp, 3);
            summaryGrid.Children.Add(colExp);

            var summaryCard = new Border
            {
                Background = new LinearGradientBrush(
                    (Color)ColorConverter.ConvertFromString("#1F1B15"),
                    (Color)ColorConverter.ConvertFromString("#141821"), 15),
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 14),
                Child = summaryGrid
            };
            Grid.SetRow(summaryCard, 1);
            page.Children.Add(summaryCard);

            // Center Card with crisp segmented tabs: [ Предметы ] | [ Находки Наблюдателя и сделки ]
            var centerGrid = new Grid();
            centerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Switcher + Toolbar
            centerGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body Views

            var tabHeader = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            tabHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tabHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tabSwitchWrap = new Border { Background = WpfTheme.BgInput, BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center };
            var tabSwitchGrid = new Grid();
            tabSwitchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tabSwitchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _btnDashTabItems = new Button { Content = "Предметы", Height = 30, Padding = new Thickness(14, 0, 14, 0), FontSize = 12.5, FontWeight = FontWeights.SemiBold };
            _btnDashTabHistory = new Button { Content = "Находки и сделки (0)", Height = 30, Padding = new Thickness(14, 0, 14, 0), FontSize = 12.5, FontWeight = FontWeights.SemiBold };
            _btnDashTabItems.Click += delegate { SwitchDashCenterTab(0); };
            _btnDashTabHistory.Click += delegate { SwitchDashCenterTab(1); };
            Grid.SetColumn(_btnDashTabItems, 0);
            Grid.SetColumn(_btnDashTabHistory, 1);
            tabSwitchGrid.Children.Add(_btnDashTabItems);
            tabSwitchGrid.Children.Add(_btnDashTabHistory);
            tabSwitchWrap.Child = tabSwitchGrid;

            _lblItemsSelectedCount = new TextBlock { Text = "Выбрано 0 из 0", Foreground = WpfTheme.TextMuted, FontSize = 12.5, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(tabSwitchWrap, 0);
            Grid.SetColumn(_lblItemsSelectedCount, 1);
            tabHeader.Children.Add(tabSwitchWrap);
            tabHeader.Children.Add(_lblItemsSelectedCount);
            Grid.SetRow(tabHeader, 0);
            centerGrid.Children.Add(tabHeader);

            // View 0: Items Table
            _dashItemsView = new Grid();
            _dashItemsView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // toolbar
            _dashItemsView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // columns header
            _dashItemsView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // scroll rows
            _dashItemsView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // hint

            var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var searchBoxWrap = new Grid { Width = 195, Margin = new Thickness(0, 0, 8, 0) };
            _txtItemSearch = new TextBox { Height = 32, Padding = new Thickness(10, 0, 10, 0), FontSize = 12.5, ToolTip = "Фильтр предметов по названию" };
            var searchPh = new TextBlock { Text = "Найти предмет...", Foreground = WpfTheme.TextMuted, FontSize = 12, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 0, 0) };
            _txtItemSearch.TextChanged += delegate
            {
                searchPh.Visibility = string.IsNullOrEmpty(_txtItemSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
                RefreshDashboardItems();
            };
            searchBoxWrap.Children.Add(_txtItemSearch);
            searchBoxWrap.Children.Add(searchPh);

            _btnAnalyzeMarket = new Button { Content = "Анализ рынка (API)", Height = 32, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12, ToolTip = "Загрузить минимальную цену поштучно, оптом и среднюю цену продаж из EXBO API" };
            _btnAnalyzeMarket.Click += delegate { var _t = RefreshAllDashboardMarketAsync(); };

            var btnApplyMarket = new Button { Content = "Лимиты по рынку", Height = 32, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12, ToolTip = "Автоматически выставить лимиты скупки по рыночной цене и целевой прибыли" };
            btnApplyMarket.Click += delegate { ApplyMarketLimitsToAllItems(); };

            var btnCalcLink = new Button { Content = "Калькулятор", Height = 32, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnCalcLink.Click += delegate { if (_navigatePageCallback != null) _navigatePageCallback(2); };

            var btnAdd = new Button { Content = "+ Добавить", Height = 32, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnAdd.Style = (Style)Application.Current.Resources["BtnGold"];
            btnAdd.Click += delegate { ShowItemEditorDialog(null); };

            var btnMore = new Button { Content = "•••", Width = 34, Height = 32, FontSize = 12, ToolTip = "Включить все / Отключить все" };
            var ctx = new ContextMenu();
            var miEnableAll = new MenuItem { Header = "Включить все" };
            miEnableAll.Click += delegate { SetAllItemsEnabled(true); };
            var miDisableAll = new MenuItem { Header = "Отключить все" };
            miDisableAll.Click += delegate { SetAllItemsEnabled(false); };
            var miResetDef = new MenuItem { Header = "Восстановить стартовый список" };
            miResetDef.Click += delegate
            {
                try { if (File.Exists(XtraStorage.ItemsPath)) File.Delete(XtraStorage.ItemsPath); } catch { }
                _items.Clear();
                _items.AddRange(XtraStorage.LoadItems(_itemDb));
                RefreshDashboardItems();
                RefreshCalculatorItemList();
            };
            ctx.Items.Add(miEnableAll);
            ctx.Items.Add(miDisableAll);
            ctx.Items.Add(new Separator());
            ctx.Items.Add(miResetDef);
            btnMore.Click += delegate { ctx.IsOpen = true; };

            tRight.Children.Add(searchBoxWrap);
            tRight.Children.Add(_btnAnalyzeMarket);
            tRight.Children.Add(btnApplyMarket);
            tRight.Children.Add(btnCalcLink);
            tRight.Children.Add(btnAdd);
            tRight.Children.Add(btnMore);

            Grid.SetColumn(tRight, 1);
            toolbar.Children.Add(tRight);
            Grid.SetRow(toolbar, 0);
            _dashItemsView.Children.Add(toolbar);

            var colHeader = MakeItemsHeaderRow();
            Grid.SetRow(colHeader, 1);
            _dashItemsView.Children.Add(colHeader);

            _itemsTablePanel = new StackPanel();
            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _itemsTablePanel };
            Grid.SetRow(sv, 2);
            _dashItemsView.Children.Add(sv);

            var hintLbl = new TextBlock
            {
                Text = "Одиночный лот — макс. цена при покупке 1 шт.  •  Оптом за 1 шт. — макс. цена за 1 ед. внутри пачки (От–До): например, пачка 50 шт. с лимитом 52 000 ₽ пропустит лоты дешевле 2 600 000 ₽.  •  «🧮» — расчёт в калькуляторе.",
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 0)
            };
            Grid.SetRow(hintLbl, 3);
            _dashItemsView.Children.Add(hintLbl);

            // View 1: Clean Spacious Full-Height Observer & Purchases History
            _dashHistoryView = new Grid { Visibility = Visibility.Collapsed };
            _dashHistoryView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _dashHistoryView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var histBar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            histBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            histBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            histBar.Children.Add(new TextBlock
            {
                Text = "Лоты, которые бот в режиме «Наблюдение» посчитал выгодными, и реальные выкупы:",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            var hRightCtrl = new StackPanel { Orientation = Orientation.Horizontal };
            _cmbDashHistFilter = new ComboBox { Width = 175, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
            _cmbDashHistFilter.Items.Add("Все (Наблюд. + Покупки)");
            _cmbDashHistFilter.Items.Add("Только Наблюдение");
            _cmbDashHistFilter.Items.Add("Только Покупки");
            _cmbDashHistFilter.SelectedIndex = 0;
            _cmbDashHistFilter.SelectionChanged += delegate { RefreshObserverDashboardHistory(); };

            var btnClearMatches = new Button { Content = "Очистить находки", Height = 30, Padding = new Thickness(12, 0, 12, 0), FontSize = 11.5 };
            btnClearMatches.Click += delegate
            {
                _journal.RemoveAll(delegate(XtraJournalEntry x) { return x.Kind == "Совпадение" || x.Kind == "Покупка"; });
                XtraStorage.SaveJournal(_journal);
                RefreshJournalUi();
            };
            hRightCtrl.Children.Add(_cmbDashHistFilter);
            hRightCtrl.Children.Add(btnClearMatches);
            Grid.SetColumn(hRightCtrl, 1);
            histBar.Children.Add(hRightCtrl);

            _dashObserverMatchesPanel = new StackPanel();
            var hScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _dashObserverMatchesPanel };

            Grid.SetRow(histBar, 0);
            Grid.SetRow(hScroll, 1);
            _dashHistoryView.Children.Add(histBar);
            _dashHistoryView.Children.Add(hScroll);

            Grid.SetRow(_dashItemsView, 1);
            Grid.SetRow(_dashHistoryView, 1);
            centerGrid.Children.Add(_dashItemsView);
            centerGrid.Children.Add(_dashHistoryView);

            var itemsCard = WpfTheme.CreateCard(centerGrid, 18, "#141821", "#222836");
            itemsCard.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(itemsCard, 2);
            page.Children.Add(itemsCard);

            // Bottom Compact Strip: Quick Guide + Latest Match toast
            var guideStack = new StackPanel();
            var gTop = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            gTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var gTitle = new StackPanel { Orientation = Orientation.Horizontal };
            gTitle.Children.Add(WpfTheme.CreateSvgIcon("M 2 12 H 6 L 9 5 L 15 19 L 18 12 H 22", WpfTheme.Gold, 15, 1.8));
            gTitle.Children.Add(new TextBlock { Text = "Как работает бот", Foreground = WpfTheme.TextPrimary, FontSize = 13.5, FontWeight = FontWeights.Bold, Margin = new Thickness(8, 0, 0, 0) });

            var btnOpenHistQuick = new Button { Content = "→ Открыть находки", Height = 24, Padding = new Thickness(8, 0, 8, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.SemiBold };
            btnOpenHistQuick.Click += delegate { SwitchDashCenterTab(1); };

            Grid.SetColumn(gTitle, 0);
            Grid.SetColumn(btnOpenHistQuick, 1);
            gTop.Children.Add(gTitle);
            gTop.Children.Add(btnOpenHistQuick);
            guideStack.Children.Add(gTop);

            guideStack.Children.Add(MakeGuideLine("В игре", "Откройте КПК → «Аукцион» → вкладка «Предметы»."));
            _lblStartGuideWait = new TextBlock { Text = string.Format("После «Запустить» у вас {0} с вернуться в игру. «Наблюдение» проверяет все страницы без покупок; F8 — стоп.", _settings.StartDelaySec), Foreground = WpfTheme.TextSecondary, FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
            guideStack.Children.Add(MakeGuideLinePanel("В Xtra", _lblStartGuideWait));
            _lblDashLatestMatch = new TextBlock { Text = "Последняя находка: пока нет.", Foreground = WpfTheme.TextMuted, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0) };
            guideStack.Children.Add(_lblDashLatestMatch);

            var guideCard = WpfTheme.CreateCard(guideStack, 12, "#141821", "#222836");
            Grid.SetRow(guideCard, 3);
            page.Children.Add(guideCard);

            SwitchDashCenterTab(0);
            UpdateWorkModeButtons();
            return page;
        }

        private void SwitchDashCenterTab(int idx)
        {
            bool showItems = idx == 0;
            if (_dashItemsView != null) _dashItemsView.Visibility = showItems ? Visibility.Visible : Visibility.Collapsed;
            if (_dashHistoryView != null) _dashHistoryView.Visibility = showItems ? Visibility.Collapsed : Visibility.Visible;
            if (_btnDashTabItems != null)
            {
                _btnDashTabItems.Background = showItems ? WpfTheme.BgCardAlt : Brushes.Transparent;
                _btnDashTabItems.BorderThickness = new Thickness(0);
                _btnDashTabItems.Foreground = showItems ? WpfTheme.TextPrimary : WpfTheme.TextMuted;
            }
            if (_btnDashTabHistory != null)
            {
                _btnDashTabHistory.Background = !showItems ? WpfTheme.BgCardAlt : Brushes.Transparent;
                _btnDashTabHistory.BorderThickness = new Thickness(0);
                _btnDashTabHistory.Foreground = !showItems ? WpfTheme.Gold : WpfTheme.TextMuted;
            }
        }

        private Grid MakeKpiColumn(string caption, TextBlock valueBlock, TextBlock subBlock)
        {
            var g = new Grid { Margin = new Thickness(16, 0, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var sep = new Border { Background = WpfTheme.BorderSubtle, Margin = new Thickness(0, 4, 0, 4) };
            var st = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            st.Children.Add(new TextBlock { Text = caption, Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 0, 0, 4) });
            st.Children.Add(valueBlock);
            if (subBlock != null) st.Children.Add(subBlock);

            Grid.SetColumn(sep, 0);
            Grid.SetColumn(st, 1);
            g.Children.Add(sep);
            g.Children.Add(st);
            return g;
        }

        private Border MakeItemsHeaderRow()
        {
            var g = CreateItemColumnsGrid();
            AddHeaderLabel(g, 1, "Предмет (что ищем)", HorizontalAlignment.Left);
            AddHeaderLabel(g, 2, "Одиночный лот (до ₽)", HorizontalAlignment.Right);
            AddHeaderLabel(g, 3, "Оптом за 1 шт. (до ₽)", HorizontalAlignment.Right);
            AddHeaderLabel(g, 4, "Размер пачки (от–до)", HorizontalAlignment.Center);
            return new Border
            {
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(6, 0, 6, 8),
                Child = g
            };
        }

        private static Grid CreateItemColumnsGrid()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(148) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(136) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            return g;
        }

        private static void AddHeaderLabel(Grid g, int col, string text, HorizontalAlignment align)
        {
            var tb = new TextBlock
            {
                Text = text,
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                HorizontalAlignment = align,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, col);
            g.Children.Add(tb);
        }

        private static StackPanel MakeGuideLine(string badge, string body)
        {
            var tb = new TextBlock { Text = body, Foreground = WpfTheme.TextSecondary, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            return MakeGuideLinePanel(badge, tb);
        }

        private static StackPanel MakeGuideLinePanel(string badge, TextBlock body)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
            sp.Children.Add(new TextBlock { Text = badge, Foreground = WpfTheme.TextMuted, Width = 62, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(body);
            return sp;
        }

        private void SetWorkMode(XtraBotWorkMode mode)
        {
            _settings.WorkMode = mode;
            XtraStorage.SaveSettings(_settings);
            UpdateWorkModeButtons();
            if (BotStatusUpdated != null) BotStatusUpdated(_lastBotStatus, _lastBotRunning);
        }

        private void UpdateWorkModeButtons()
        {
            bool obs = _settings.WorkMode == XtraBotWorkMode.Observation;
            if (_btnModeObserve != null)
            {
                _btnModeObserve.Background = obs ? WpfTheme.BgCardAlt : Brushes.Transparent;
                _btnModeObserve.BorderThickness = new Thickness(0);
                _btnModeObserve.Foreground = obs ? WpfTheme.TextPrimary : WpfTheme.TextMuted;
            }
            if (_btnModeAutoBuy != null)
            {
                _btnModeAutoBuy.Background = !obs ? WpfTheme.BgCardAlt : Brushes.Transparent;
                _btnModeAutoBuy.BorderThickness = new Thickness(0);
                _btnModeAutoBuy.Foreground = !obs ? WpfTheme.TextPrimary : WpfTheme.TextMuted;
            }
        }

        private void SetAllItemsEnabled(bool en)
        {
            foreach (XtraBuyItem it in _items) it.Enabled = en;
            XtraStorage.SaveItems(_items);
            RefreshDashboardItems();
        }

        private async Task RefreshAllDashboardMarketAsync()
        {
            if (_btnAnalyzeMarket != null)
            {
                _btnAnalyzeMarket.IsEnabled = false;
                _btnAnalyzeMarket.Content = "Анализ API...";
            }
            try
            {
                int updated = 0;
                string lastErr = "";
                foreach (XtraBuyItem it in _items)
                {
                    string itemId = !string.IsNullOrEmpty(it.CatalogItemId) ? it.CatalogItemId : "";
                    if (string.IsNullOrEmpty(itemId))
                    {
                        CatalogItem ci = _itemDb.FindByName(it.Name);
                        if (ci != null) { itemId = ci.Id; it.CatalogItemId = itemId; }
                    }
                    if (string.IsNullOrEmpty(itemId)) continue;

                    Task<LotsFetchResult> tLots = _apiClient.FetchAuctionLotsAsync(_config.ApiUseProduction, _config.ApiRegion, itemId, _config.ApiBearerToken, 200);
                    Task<HistoryFetchResult> tHist = _apiClient.FetchSalesHistoryAsync(_config.ApiUseProduction, _config.ApiRegion, itemId, _config.ApiBearerToken, 100);
                    await Task.WhenAll(tLots, tHist);

                    XtraMarketSnapshot snap = XtraCalculatorService.BuildMarketSnapshot(tLots.Result, tHist.Result);
                    if (snap.Success)
                    {
                        it.MarketMinSinglePrice = snap.MinSingleUnitPrice;
                        it.MarketMinBulkUnitPrice = snap.MinBulkUnitPrice;
                        it.MarketAvgSalePrice = snap.AverageSaleUnitPrice > 0 ? snap.AverageSaleUnitPrice : snap.MedianSaleUnitPrice;
                        it.MarketUpdatedAt = snap.OffersUpdatedText;
                        updated++;
                    }
                    else
                    {
                        lastErr = snap.ErrorMessage;
                    }
                }
                XtraStorage.SaveItems(_items);
                RefreshDashboardItems();
                if (_lblDashStatus != null)
                {
                    _lblDashStatus.Text = updated > 0
                        ? string.Format("Рынок обновлён ({0} шт.)", updated)
                        : ("Ошибка API: " + (string.IsNullOrEmpty(lastErr) ? "нет токена" : lastErr));
                }
            }
            finally
            {
                if (_btnAnalyzeMarket != null)
                {
                    _btnAnalyzeMarket.IsEnabled = true;
                    _btnAnalyzeMarket.Content = "Анализ рынка (API)";
                }
            }
        }

        private void ApplyMarketLimitsToAllItems()
        {
            int applied = 0;
            foreach (XtraBuyItem it in _items)
            {
                long saleRef = it.MarketAvgSalePrice > 0 ? it.MarketAvgSalePrice : it.MarketMinSinglePrice;
                if (it.MarketMinSinglePrice > 0 && it.MarketAvgSalePrice > 0)
                    saleRef = Math.Min(it.MarketMinSinglePrice, it.MarketAvgSalePrice);
                if (saleRef <= 0) continue;

                XtraCalcResult singleCalc = XtraCalculatorService.Calculate(1, saleRef, _settings.CommissionPct, _settings.TargetProfitPct);
                it.SinglePriceLimit = singleCalc.LimitPerUnit;

                long bulkSaleRef = it.MarketMinBulkUnitPrice > 0 ? Math.Min(saleRef, it.MarketMinBulkUnitPrice) : saleRef;
                XtraCalcResult bulkCalc = XtraCalculatorService.Calculate(1, bulkSaleRef, _settings.CommissionPct, _settings.TargetProfitPct);
                it.BulkPriceLimit = bulkCalc.LimitPerUnit;
                applied++;
            }
            if (applied > 0)
            {
                XtraStorage.SaveItems(_items);
                RefreshDashboardItems();
                if (_lblDashStatus != null)
                    _lblDashStatus.Text = string.Format("Лимиты обновлены по рынку ({0}, +{1:0.#}%)", applied, _settings.TargetProfitPct);
            }
            else
            {
                if (_lblDashStatus != null) _lblDashStatus.Text = "Сначала нажмите «Анализ рынка (API)»";
            }
        }

        private void RefreshDashboardItems()
        {
            if (_itemsTablePanel == null) return;
            _itemsTablePanel.Children.Clear();

            string filter = (_txtItemSearch != null ? _txtItemSearch.Text : "").Trim().ToLowerInvariant();
            int enabledCount = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                XtraBuyItem item = _items[i];
                if (item.Enabled) enabledCount++;
                if (!string.IsNullOrEmpty(filter) && (item.Name ?? "").ToLowerInvariant().IndexOf(filter) < 0) continue;

                _itemsTablePanel.Children.Add(CreateItemRowElement(item));
            }

            if (_lblItemsSelectedCount != null)
                _lblItemsSelectedCount.Text = string.Format("Выбрано {0} из {1}", enabledCount, _items.Count);
        }

        private Border CreateItemRowElement(XtraBuyItem item)
        {
            var g = CreateItemColumnsGrid();
            g.Height = 48;

            var chk = new CheckBox { IsChecked = item.Enabled, Style = (Style)Application.Current.Resources["ChkGold"], VerticalAlignment = VerticalAlignment.Center };
            chk.Click += delegate
            {
                item.Enabled = chk.IsChecked == true;
                XtraStorage.SaveItems(_items);
                RefreshDashboardItems();
            };
            Grid.SetColumn(chk, 0);
            g.Children.Add(chk);

            var nameWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            CatalogItem cat = !string.IsNullOrEmpty(item.CatalogItemId) ? _itemDb.FindById(item.CatalogItemId) : _itemDb.FindByName(item.Name);
            if (cat != null && string.IsNullOrEmpty(item.CatalogItemId)) item.CatalogItemId = cat.Id;
            nameWrap.Children.Add(CreateItemGameIconBox(cat, item.IconKind, item.Enabled));

            var nameTextCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0) };
            Brush nameColor = item.Enabled
                ? (cat != null ? RarityPalette.GetBrush(null, cat.RankColor) : WpfTheme.TextPrimary)
                : WpfTheme.TextMuted;
            nameTextCol.Children.Add(new TextBlock
            {
                Text = item.Name,
                Foreground = nameColor,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (cat != null && !string.IsNullOrEmpty(cat.RankLabelRu))
            {
                string marketSub = cat.RankLabelRu;
                if (item.MarketAvgSalePrice > 0 || item.MarketMinSinglePrice > 0 || item.MarketMinBulkUnitPrice > 0)
                {
                    marketSub = string.Format("1шт: {0}  •  Опт: {1}  •  Ср. продаж: {2}",
                        item.MarketMinSinglePrice > 0 ? XtraCalculatorService.FormatRub(item.MarketMinSinglePrice) : "—",
                        item.MarketMinBulkUnitPrice > 0 ? XtraCalculatorService.FormatRub(item.MarketMinBulkUnitPrice) : "—",
                        item.MarketAvgSalePrice > 0 ? XtraCalculatorService.FormatRub(item.MarketAvgSalePrice) : "—");
                }
                nameTextCol.Children.Add(new TextBlock
                {
                    Text = marketSub,
                    Foreground = item.Enabled ? (item.MarketAvgSalePrice > 0 ? WpfTheme.Gold : WpfTheme.TextSecondary) : WpfTheme.TextMuted,
                    FontSize = 10.5
                });
            }
            else if (item.MarketAvgSalePrice > 0 || item.MarketMinSinglePrice > 0)
            {
                nameTextCol.Children.Add(new TextBlock
                {
                    Text = string.Format("1шт: {0}  •  Опт: {1}  •  Ср. продаж: {2}",
                        item.MarketMinSinglePrice > 0 ? XtraCalculatorService.FormatRub(item.MarketMinSinglePrice) : "—",
                        item.MarketMinBulkUnitPrice > 0 ? XtraCalculatorService.FormatRub(item.MarketMinBulkUnitPrice) : "—",
                        item.MarketAvgSalePrice > 0 ? XtraCalculatorService.FormatRub(item.MarketAvgSalePrice) : "—"),
                    Foreground = item.Enabled ? WpfTheme.Gold : WpfTheme.TextMuted,
                    FontSize = 10.5
                });
            }
            nameWrap.Children.Add(nameTextCol);
            Grid.SetColumn(nameWrap, 1);
            g.Children.Add(nameWrap);

            // Inline editable Single Limit
            var boxSingle = new TextBox
            {
                Text = item.SinglePriceLimit.ToString(CultureInfo.InvariantCulture),
                Width = 104, Height = 28, FontSize = 12,
                TextAlignment = TextAlignment.Right,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = item.Enabled ? WpfTheme.TextPrimary : WpfTheme.TextMuted,
                ToolTip = "Макс. цена скупки за 1 шт. (одиночный лот)"
            };
            boxSingle.LostFocus += delegate
            {
                item.SinglePriceLimit = Math.Max(0, ParseLongSafe(boxSingle.Text, item.SinglePriceLimit));
                XtraStorage.SaveItems(_items);
            };
            Grid.SetColumn(boxSingle, 2);
            g.Children.Add(boxSingle);

            // Inline editable Bulk Limit per unit
            var boxBulk = new TextBox
            {
                Text = item.BulkPriceLimit.ToString(CultureInfo.InvariantCulture),
                Width = 104, Height = 28, FontSize = 12,
                TextAlignment = TextAlignment.Right,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = item.Enabled ? WpfTheme.TextPrimary : WpfTheme.TextMuted,
                ToolTip = "Макс. цена за 1 шт. при покупке пачкой"
            };
            boxBulk.LostFocus += delegate
            {
                item.BulkPriceLimit = Math.Max(0, ParseLongSafe(boxBulk.Text, item.BulkPriceLimit));
                XtraStorage.SaveItems(_items);
            };
            Grid.SetColumn(boxBulk, 3);
            g.Children.Add(boxBulk);

            // Inline Min - Max stack inputs
            var stackWrap = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var boxMinS = new TextBox { Text = item.MinStack.ToString(CultureInfo.InvariantCulture), Width = 42, Height = 28, FontSize = 11.5, Padding = new Thickness(2, 0, 2, 0), TextAlignment = TextAlignment.Center, ToolTip = "От (мин. шт. в пачке)" };
            var boxMaxS = new TextBox { Text = item.MaxStack.ToString(CultureInfo.InvariantCulture), Width = 46, Height = 28, FontSize = 11.5, Padding = new Thickness(2, 0, 2, 0), TextAlignment = TextAlignment.Center, ToolTip = "До (макс. шт. в пачке)" };
            boxMinS.LostFocus += delegate
            {
                item.MinStack = Math.Max(1, (int)ParseLongSafe(boxMinS.Text, item.MinStack));
                XtraStorage.SaveItems(_items);
            };
            boxMaxS.LostFocus += delegate
            {
                item.MaxStack = Math.Max(item.MinStack, (int)ParseLongSafe(boxMaxS.Text, item.MaxStack));
                XtraStorage.SaveItems(_items);
            };
            stackWrap.Children.Add(boxMinS);
            stackWrap.Children.Add(new TextBlock { Text = "–", Foreground = WpfTheme.TextMuted, Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
            stackWrap.Children.Add(boxMaxS);
            Grid.SetColumn(stackWrap, 4);
            g.Children.Add(stackWrap);

            // Actions: Open in Calculator + Edit modal + Delete
            var actPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var btnCalc = new Button { Width = 28, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = "Рассчитать цену скупки для этого предмета" };
            btnCalc.Content = WpfTheme.CreateSvgIcon("M 3 17 L 9 11 L 13 15 L 21 7 M 16 7 H 21 V 12", WpfTheme.Gold, 13, 1.6);
            btnCalc.Click += delegate
            {
                if (_cmbCalcItem != null) _cmbCalcItem.SelectedItem = item;
                if (_navigatePageCallback != null) _navigatePageCallback(2);
            };

            var btnEdit = new Button { Width = 28, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(2, 0, 0, 0), ToolTip = "Изменить название / диалог" };
            btnEdit.Content = WpfTheme.CreateSvgIcon("M 11 4 H 4 A 2 2 0 0 0 2 6 V 20 A 2 2 0 0 0 4 22 H 18 A 2 2 0 0 0 20 20 V 13 M 18.5 2.5 A 2.121 2.121 0 0 1 21.5 5.5 L 12 15 L 8 16 L 9 12 Z", WpfTheme.TextSecondary, 13, 1.5);
            btnEdit.Click += delegate { ShowItemEditorDialog(item); };

            var btnDel = new Button { Width = 28, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(2, 0, 0, 0), ToolTip = "Удалить" };
            btnDel.Content = WpfTheme.CreateSvgIcon("M 3 6 H 21 M 19 6 V 20 A 2 2 0 0 1 17 22 H 7 A 2 2 0 0 1 5 20 V 6 M 8 6 V 4 A 2 2 0 0 1 10 2 H 14 A 2 2 0 0 1 16 4 V 6", WpfTheme.TextSecondary, 13, 1.5);
            btnDel.Click += delegate
            {
                _items.Remove(item);
                XtraStorage.SaveItems(_items);
                RefreshDashboardItems();
                RefreshCalculatorItemList();
            };
            actPanel.Children.Add(btnCalc);
            actPanel.Children.Add(btnEdit);
            actPanel.Children.Add(btnDel);
            Grid.SetColumn(actPanel, 5);
            g.Children.Add(actPanel);

            var bd = new Border
            {
                BorderBrush = FreezeBrush("#1C2230"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(6, 0, 6, 0),
                Background = Brushes.Transparent,
                Child = g
            };
            bd.MouseEnter += delegate { bd.Background = FreezeBrush("#181D29"); };
            bd.MouseLeave += delegate { bd.Background = Brushes.Transparent; };
            return bd;
        }

        private static UIElement BuildCategorySvgIcon(string kind, bool enabled)
        {
            Brush col;
            string path;
            if (kind == "wrench")
            {
                col = enabled ? FreezeBrush("#50B4E8") : WpfTheme.TextMuted;
                path = "M 14.7 6.3 A 1 1 0 0 0 0 1.4 L 1.6 1.6 A 5 5 0 0 1 -7 7 L -2 2 L -5 -1 L -7 -3 A 5 5 0 0 1 2 -7";
                path = "M 14.7 6.3 A 5 5 0 0 1 7.6 13.4 L 3 18 L 6 21 L 10.6 16.4 A 5 5 0 0 1 17.7 9.3";
            }
            else if (kind == "cube")
            {
                col = enabled ? FreezeBrush("#9F7AEA") : WpfTheme.TextMuted;
                path = "M 12 2 L 21 7 V 17 L 12 22 L 3 17 V 7 Z M 3 7 L 12 12 L 21 7 M 12 12 V 22";
            }
            else if (kind == "box")
            {
                col = enabled ? FreezeBrush("#9AA6BA") : WpfTheme.TextMuted;
                path = "M 21 16 V 8 A 2 2 0 0 0 20 6.27 L 13 2.27 A 2 2 0 0 0 11 2.27 L 4 6.27 A 2 2 0 0 0 3 8 V 16 A 2 2 0 0 0 4 17.73 L 11 21.73 A 2 2 0 0 0 13 21.73 L 20 17.73 A 2 2 0 0 0 21 16 Z";
            }
            else
            {
                col = enabled ? WpfTheme.Gold : WpfTheme.TextMuted;
                path = "M 12 15 A 3 3 0 1 0 12 9 A 3 3 0 0 0 12 15 Z M 19.4 15 A 1.65 1.65 0 0 0 19.73 16.82 L 19.79 16.88 A 2 2 0 1 1 16.96 19.71 L 16.9 19.65 A 1.65 1.65 0 0 0 15.08 19.32 A 1.65 1.65 0 0 0 14 20.85 V 21 A 2 2 0 1 1 10 21 V 20.91 A 1.65 1.65 0 0 0 8.92 19.4 A 1.65 1.65 0 0 0 7.1 19.73";
            }
            return WpfTheme.CreateSvgIcon(path, col, 15, 1.6);
        }

        private Border CreateItemGameIconBox(CatalogItem cat, string fallbackKind, bool enabled)
        {
            Brush borderBr = cat != null ? RarityPalette.GetBrush(null, cat.RankColor) : WpfTheme.BorderSubtle;
            Brush bgBr = cat != null ? RarityPalette.GetTintBrush(null, cat.RankColor) : WpfTheme.BgInput;
            var box = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(7),
                BorderBrush = borderBr,
                BorderThickness = new Thickness(1.2),
                Background = bgBr,
                Opacity = enabled ? 1.0 : 0.45,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (_iconCache != null && cat != null)
            {
                var img = new Image { Width = 28, Height = 28, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                BitmapImage cached = _iconCache.TryGetMemoryOrDisk(cat.Id);
                if (cached != null)
                {
                    img.Source = cached;
                    box.Child = img;
                    return box;
                }

                box.Child = BuildCategorySvgIcon(fallbackKind, enabled);
                _iconCache.GetIconAsync(cat.Id, cat.IconPath, cat.FallbackIconPath).ContinueWith(t =>
                {
                    if (t.Status == TaskStatus.RanToCompletion && t.Result != null)
                    {
                        DispatchUi(delegate
                        {
                            img.Source = t.Result;
                            box.Child = img;
                        });
                    }
                });
                return box;
            }

            box.Child = BuildCategorySvgIcon(fallbackKind, enabled);
            return box;
        }

        private void ShowItemEditorDialog(XtraBuyItem existing)
        {
            var dlg = CreateModalWindow(existing == null ? "Добавить предмет" : "Редактировать лимиты", 560, 620);
            var root = new StackPanel();

            // Clean Modal Header with Close button
            var hdrGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var hdrText = new StackPanel();
            hdrText.Children.Add(new TextBlock { Text = existing == null ? "Добавить предмет в скупку" : "Редактирование предмета", Foreground = WpfTheme.TextPrimary, FontSize = 17, FontWeight = FontWeights.Bold });
            hdrText.Children.Add(new TextBlock { Text = "Выберите товар из базы STALCRAFT или введите своё название", Foreground = WpfTheme.TextMuted, FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0) });
            var btnX = new Button { Content = "✕", Width = 30, Height = 30, Padding = new Thickness(0), Background = Brushes.Transparent, BorderBrush = WpfTheme.BorderSubtle };
            btnX.Click += delegate { dlg.Close(); };
            Grid.SetColumn(hdrText, 0);
            Grid.SetColumn(btnX, 1);
            hdrGrid.Children.Add(hdrText);
            hdrGrid.Children.Add(btnX);
            root.Children.Add(hdrGrid);

            // Search box with clean placeholder
            var searchHost = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            var txtName = new TextBox { Text = existing != null ? existing.Name : "", Height = 36, FontSize = 13 };
            var lblSearchPh = new TextBlock { Text = "Введите название (например: запчасти, протоартефакт, пыль)...", Foreground = WpfTheme.TextMuted, FontSize = 12, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 0, 0) };
            lblSearchPh.Visibility = string.IsNullOrEmpty(txtName.Text) ? Visibility.Visible : Visibility.Collapsed;
            searchHost.Children.Add(txtName);
            searchHost.Children.Add(lblSearchPh);

            var lstMatches = new ListBox
            {
                Height = 195,
                Margin = new Thickness(0, 0, 0, 14),
                Background = FreezeBrush("#0D1119"),
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                ItemTemplate = WpfTheme.CreateSearchItemTemplate()
            };

            string selectedCatalogId = existing != null ? existing.CatalogItemId : "";
            Action<string> refreshCatalogList = delegate(string q)
            {
                lstMatches.Items.Clear();
                foreach (CatalogItem ci in _itemDb.Search(q ?? "", 35))
                {
                    if (_iconCache != null && ci.IconImage == null)
                    {
                        BitmapImage disk = _iconCache.TryGetMemoryOrDisk(ci.Id);
                        if (disk != null) ci.IconImage = disk;
                        else
                        {
                            CatalogItem capture = ci;
                            _iconCache.GetIconAsync(capture.Id, capture.IconPath, capture.FallbackIconPath).ContinueWith(t =>
                            {
                                if (t.Status == TaskStatus.RanToCompletion && t.Result != null)
                                    DispatchUi(delegate { capture.IconImage = t.Result; });
                            });
                        }
                    }
                    lstMatches.Items.Add(ci);
                }
            };
            refreshCatalogList(txtName.Text.Trim());

            txtName.TextChanged += delegate
            {
                string q = txtName.Text.Trim();
                lblSearchPh.Visibility = string.IsNullOrEmpty(txtName.Text) ? Visibility.Visible : Visibility.Collapsed;
                refreshCatalogList(q);
                var found = _itemDb.FindByName(q);
                if (found != null) selectedCatalogId = found.Id;
            };
            lstMatches.MouseLeftButtonUp += delegate
            {
                var picked = lstMatches.SelectedItem as CatalogItem;
                if (picked != null)
                {
                    txtName.Text = picked.PrimaryName;
                    selectedCatalogId = picked.Id;
                }
            };

            root.Children.Add(new TextBlock { Text = "ПРЕДМЕТ ИЗ БАЗЫ (" + _itemDb.Count + ")", Foreground = WpfTheme.TextSecondary, FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
            root.Children.Add(searchHost);
            root.Children.Add(lstMatches);

            // Clean symmetric 2x2 form grid for prices & stack
            var formGrid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            formGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            formGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var txtSingle = new TextBox { Text = (existing != null ? existing.SinglePriceLimit : 50000).ToString(CultureInfo.InvariantCulture), Height = 34 };
            var txtBulk = new TextBox { Text = (existing != null ? existing.BulkPriceLimit : 48000).ToString(CultureInfo.InvariantCulture), Height = 34 };
            var txtMinS = new TextBox { Text = (existing != null ? existing.MinStack : 5).ToString(CultureInfo.InvariantCulture), Height = 34 };
            var txtMaxS = new TextBox { Text = (existing != null ? existing.MaxStack : 50).ToString(CultureInfo.InvariantCulture), Height = 34 };

            var fS = WpfTheme.CreateField("Макс. за 1 шт. (₽)", txtSingle);
            var fB = WpfTheme.CreateField("В пачке / за 1 шт. (₽)", txtBulk);
            var fMin = WpfTheme.CreateField("Пачка от (шт.)", txtMinS);
            var fMax = WpfTheme.CreateField("Пачка до (шт.)", txtMaxS);

            Grid.SetRow(fS, 0); Grid.SetColumn(fS, 0);
            Grid.SetRow(fB, 0); Grid.SetColumn(fB, 2);
            Grid.SetRow(fMin, 2); Grid.SetColumn(fMin, 0);
            Grid.SetRow(fMax, 2); Grid.SetColumn(fMax, 2);
            formGrid.Children.Add(fS);
            formGrid.Children.Add(fB);
            formGrid.Children.Add(fMin);
            formGrid.Children.Add(fMax);
            root.Children.Add(formGrid);

            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnCancel = new Button { Content = "Отмена", Height = 36, Padding = new Thickness(18, 0, 18, 0), Margin = new Thickness(0, 0, 10, 0) };
            btnCancel.Click += delegate { dlg.Close(); };
            var btnOk = new Button { Content = "✓  Сохранить", Height = 36, Padding = new Thickness(20, 0, 20, 0) };
            btnOk.Style = (Style)Application.Current.Resources["BtnGold"];
            btnOk.Click += delegate
            {
                string nm = txtName.Text.Trim();
                if (string.IsNullOrEmpty(nm)) return;
                long sLim = ParseLongSafe(txtSingle.Text, 10000);
                long bLim = ParseLongSafe(txtBulk.Text, sLim);
                int minS = Math.Max(1, (int)ParseLongSafe(txtMinS.Text, 5));
                int maxS = Math.Max(minS, (int)ParseLongSafe(txtMaxS.Text, 50));

                if (existing == null)
                {
                    CatalogItem cat = !string.IsNullOrEmpty(selectedCatalogId) ? _itemDb.FindById(selectedCatalogId) : _itemDb.FindByName(nm);
                    _items.Add(new XtraBuyItem
                    {
                        CatalogItemId = cat != null ? cat.Id : selectedCatalogId,
                        Name = nm,
                        Enabled = true,
                        SinglePriceLimit = sLim,
                        BulkPriceLimit = bLim,
                        MinStack = minS,
                        MaxStack = maxS,
                        IconKind = nm.ToLowerInvariant().Contains("инструм") ? "wrench" : (nm.ToLowerInvariant().Contains("пыль") ? "cube" : "gear")
                    });
                }
                else
                {
                    existing.Name = nm;
                    existing.CatalogItemId = selectedCatalogId;
                    existing.SinglePriceLimit = sLim;
                    existing.BulkPriceLimit = bLim;
                    existing.MinStack = minS;
                    existing.MaxStack = maxS;
                }

                XtraStorage.SaveItems(_items);
                RefreshDashboardItems();
                RefreshCalculatorItemList();
                dlg.Close();
            };
            btns.Children.Add(btnCancel);
            btns.Children.Add(btnOk);
            root.Children.Add(btns);

            ((Border)dlg.Content).Child = root;
            dlg.ShowDialog();
        }

        // =====================================================================
        // PAGE 1: СТАВКИ (Bid Monitor)
        // =====================================================================
        private Grid BuildBidMonitorPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // header
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // lot selector + summary
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // bid settings
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // run bar
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Header
            var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            tLeft.Children.Add(new TextBlock { Text = "Ставки", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            tLeft.Children.Add(new TextBlock { Text = "Слежение и авто-перебив (+2%) одного выбранного лота в STALCRAFT: откройте торги в игре → нажмите «Считать из игры».", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 2, 0, 0) });

            var tRight = new StackPanel { Orientation = Orientation.Horizontal };
            var btnOpenShot = new Button { Content = "Открыть снимок", Height = 36, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            btnOpenShot.Click += delegate { LoadBidLotFromFile(); };
            _btnBidReadGame = new Button { Content = "Считать из игры", Height = 36, Padding = new Thickness(16, 0, 16, 0) };
            _btnBidReadGame.Style = (Style)Application.Current.Resources["BtnGold"];
            _btnBidReadGame.Click += delegate { ReadBidLotFromGameAsync(); };
            tRight.Children.Add(btnOpenShot);
            tRight.Children.Add(_btnBidReadGame);

            Grid.SetColumn(tLeft, 0);
            Grid.SetColumn(tRight, 1);
            header.Children.Add(tLeft);
            header.Children.Add(tRight);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            // Card 1: Lot Picker + Cropped Lot Strip + Summary
            var lotStack = new StackPanel();
            var pickGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            pickGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
            pickGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pickGrid.Children.Add(new TextBlock { Text = "ЛОТ", Foreground = WpfTheme.TextMuted, FontSize = 12, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            _cmbBidLots = new ComboBox { Height = 36 };
            _cmbBidLots.SelectionChanged += delegate { OnBidLotSelected(); };
            Grid.SetColumn(_cmbBidLots, 1);
            pickGrid.Children.Add(_cmbBidLots);
            lotStack.Children.Add(pickGrid);

            _imgBidLotStrip = new Image { MaxHeight = 56, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_imgBidLotStrip, BitmapScalingMode.HighQuality);
            _bidLotVisualBox = new Border
            {
                Background = WpfTheme.BgInput,
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 14),
                Visibility = Visibility.Collapsed,
                Child = _imgBidLotStrip
            };
            lotStack.Children.Add(_bidLotVisualBox);

            var metrics = new Grid();
            for (int i = 0; i < 4; i++) metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _lblBidPosition = new TextBlock { Text = "Лот не считан", Foreground = WpfTheme.TextMuted, FontSize = 18, FontWeight = FontWeights.Bold };
            _lblBidCurrent = new TextBlock { Text = "—", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold };
            _lblBidNext = new TextBlock { Text = "—", Foreground = WpfTheme.Gold, FontSize = 22, FontWeight = FontWeights.Bold };
            _lblBidBuyout = new TextBlock { Text = "—", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold };

            AddBidMetric(metrics, 0, "Ваша позиция", _lblBidPosition, null);
            AddBidMetric(metrics, 1, "Текущая ставка", _lblBidCurrent, null);
            AddBidMetric(metrics, 2, "Следующая ставка", _lblBidNext, "+2%");
            AddBidMetric(metrics, 3, "Выкуп лота", _lblBidBuyout, null);

            lotStack.Children.Add(metrics);
            var lotCard = WpfTheme.CreateCard(lotStack, 18, "#141821", "#222836");
            lotCard.Margin = new Thickness(0, 0, 0, 14);
            Grid.SetRow(lotCard, 1);
            page.Children.Add(lotCard);

            // Card 2: User Limits & Mode (with steppers like Screenshot 4)
            var cfgGrid = new Grid();
            cfgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cfgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cfgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cfgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cfgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _txtBidLastMine = new TextBox { Text = "0", Height = 36, TextAlignment = TextAlignment.Right };
            _txtBidLastMine.TextChanged += delegate
            {
                _bidSession.MyLastBid = ParseLongSafe(_txtBidLastMine.Text, 0);
                UpdateBidSummaryTexts();
            };
            var fMine = MakeTitledStepperControl("Сколько я уже поставил (0 если нет)", _txtBidLastMine, "₽", 500);

            _txtBidMaxLimit = new TextBox { Text = "0", Height = 36, TextAlignment = TextAlignment.Right };
            _txtBidMaxLimit.TextChanged += delegate { _bidSession.MaxBidLimit = ParseLongSafe(_txtBidMaxLimit.Text, 0); };
            var fMax = MakeTitledStepperControl("Максимум за весь лот (предел)", _txtBidMaxLimit, "₽", 1000);

            _cmbBidMode = new ComboBox { Height = 36 };
            _cmbBidMode.Items.Add("Только наблюдать (без кликов)");
            _cmbBidMode.Items.Add("Авто-перебив (+2% до лимита)");
            _cmbBidMode.SelectedIndex = 0;
            _cmbBidMode.SelectionChanged += delegate
            {
                _bidSession.Mode = _cmbBidMode.SelectedIndex == 1 ? XtraBidWorkMode.AutoOutbid : XtraBidWorkMode.ObserveWithoutClicks;
                UpdateBidRunButton(_botEngine.IsBidRunning);
            };
            var fMode = WpfTheme.CreateField("Режим", _cmbBidMode);

            Grid.SetColumn(fMine, 0);
            Grid.SetColumn(fMax, 2);
            Grid.SetColumn(fMode, 4);
            cfgGrid.Children.Add(fMine);
            cfgGrid.Children.Add(fMax);
            cfgGrid.Children.Add(fMode);

            var cfgCard = WpfTheme.CreateCard(cfgGrid, 18, "#141821", "#222836");
            cfgCard.Margin = new Thickness(0, 0, 0, 14);
            Grid.SetRow(cfgCard, 2);
            page.Children.Add(cfgCard);

            // Card 3: Action bar
            var actBar = new Grid();
            actBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblBidModeHint = new TextBlock
            {
                Text = "Мониторинг и автоматические ставки без автоклика.",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            _btnBidRunStop = new Button { Content = "▶  Наблюдать", Height = 36, Padding = new Thickness(18, 0, 18, 0) };
            _btnBidRunStop.Style = (Style)Application.Current.Resources["BtnGold"];
            _btnBidRunStop.Click += delegate
            {
                if (_botEngine.IsBidRunning) _botEngine.StopBidMonitor();
                else _botEngine.StartBidMonitor(_bidSession, _settings);
            };

            Grid.SetColumn(_lblBidModeHint, 0);
            Grid.SetColumn(_btnBidRunStop, 1);
            actBar.Children.Add(_lblBidModeHint);
            actBar.Children.Add(_btnBidRunStop);

            var actCard = WpfTheme.CreateCard(actBar, 16, "#141821", "#222836");
            Grid.SetRow(actCard, 3);
            page.Children.Add(actCard);

            return page;
        }

        private static void AddBidMetric(Grid g, int col, string title, TextBlock val, string badge)
        {
            var st = new StackPanel();
            var hRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            hRow.Children.Add(new TextBlock { Text = title, Foreground = WpfTheme.TextSecondary, FontSize = 12 });
            if (!string.IsNullOrEmpty(badge))
                hRow.Children.Add(new TextBlock { Text = "  " + badge, Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.Bold });
            st.Children.Add(hRow);
            st.Children.Add(val);
            Grid.SetColumn(st, col);
            g.Children.Add(st);
        }

        private void LoadBidLotFromFile()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Скриншоты (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
                Title = "Выберите скриншот аукциона"
            };
            if (dlg.ShowDialog(_owner) != true) return;

            try
            {
                using (var bmp = new System.Drawing.Bitmap(dlg.FileName))
                {
                    RecognizedFrameResult frame = XtraVisionEngine.RecognizeAuctionFrame(bmp, _settings.Calibration, null, _settings);
                    ApplyRecognizedLotsToBid(bmp, frame, "Снимок", true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось распознать снимок: " + ex.Message, "Xtra Auction", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void ReadBidLotFromGameAsync()
        {
            if (_btnBidReadGame != null)
            {
                _btnBidReadGame.IsEnabled = false;
                _btnBidReadGame.Content = "Захват через 3 с...";
            }
            WindowState prevState = _owner != null ? _owner.WindowState : WindowState.Normal;
            if (_owner != null) _owner.WindowState = WindowState.Minimized;
            await Task.Delay(3000);
            try
            {
                System.Media.SystemSounds.Beep.Play();
                using (var bmp = XtraVisionEngine.CapturePrimaryScreenBitmap())
                {
                    RecognizedFrameResult frame = XtraVisionEngine.RecognizeAuctionFrame(bmp, _settings.Calibration, null, _settings);
                    ApplyRecognizedLotsToBid(bmp, frame, "Из игры", false);
                }
            }
            catch (Exception ex)
            {
                if (_lblBidModeHint != null) _lblBidModeHint.Text = "Ошибка захвата: " + ex.Message;
            }
            finally
            {
                if (_owner != null)
                {
                    _owner.WindowState = prevState == WindowState.Minimized ? WindowState.Normal : prevState;
                    _owner.Activate();
                }
                if (_btnBidReadGame != null)
                {
                    _btnBidReadGame.IsEnabled = true;
                    _btnBidReadGame.Content = "Считать из игры";
                }
            }
        }

        private void ApplyRecognizedLotsToBid(System.Drawing.Bitmap srcBmp, RecognizedFrameResult frame, string srcLabel, bool fromFile)
        {
            _bidFrameLots.Clear();
            _bidLotStrips.Clear();
            if (frame != null && frame.Lots != null)
            {
                foreach (RecognizedLot l in frame.Lots)
                {
                    _bidFrameLots.Add(l);
                    _bidLotStrips.Add(XtraVisionEngine.CropLotStrip(srcBmp, l));
                }
            }

            _cmbBidLots.Items.Clear();
            if (_bidFrameLots.Count == 0)
            {
                _cmbBidLots.Items.Add("Лоты не распознаны — проверьте Калибровку");
                _cmbBidLots.SelectedIndex = 0;
                if (_bidLotVisualBox != null) _bidLotVisualBox.Visibility = Visibility.Collapsed;
                return;
            }

            foreach (RecognizedLot l in _bidFrameLots)
            {
                long bid = l.BidPrice > 0 ? l.BidPrice : l.BuyoutPrice;
                string time = string.IsNullOrEmpty(l.TimeLeft) ? "—" : l.TimeLeft;
                _cmbBidLots.Items.Add(string.Format("Лот #{0} — {1} ({2})  |  Текущая ставка {3}  |  Выкуп {4}",
                    l.Number, l.Name, time, XtraCalculatorService.FormatRub(bid), XtraCalculatorService.FormatRub(l.BuyoutPrice)));
            }
            _bidSession.SourceLabel = srcLabel;
            _bidSession.IsFromScreenshot = fromFile;
            _cmbBidLots.SelectedIndex = 0;
            UpdateBidSummaryTexts();
        }

        private void OnBidLotSelected()
        {
            int idx = _cmbBidLots.SelectedIndex;
            if (idx >= 0 && idx < _bidFrameLots.Count)
            {
                RecognizedLot l = _bidFrameLots[idx];
                _bidSession.LotName = l.Name;
                _bidSession.SelectedLotIndex = l.Number;
                _bidSession.Quantity = l.Quantity;
                _bidSession.TimeLeft = l.TimeLeft;
                _bidSession.CurrentBid = l.BidPrice > 0 ? l.BidPrice : l.BuyoutPrice;
                _bidSession.NextBid = XtraCalculatorService.ComputeNextBid(_bidSession.CurrentBid);
                _bidSession.BuyoutPrice = l.BuyoutPrice;

                if (_imgBidLotStrip != null && idx < _bidLotStrips.Count && _bidLotStrips[idx] != null)
                {
                    _imgBidLotStrip.Source = _bidLotStrips[idx];
                    _bidLotVisualBox.Visibility = Visibility.Visible;
                }
                else if (_bidLotVisualBox != null)
                {
                    _bidLotVisualBox.Visibility = Visibility.Collapsed;
                }
                UpdateBidSummaryTexts();
            }
        }

        private void RefreshBidUi()
        {
            if (_cmbBidLots != null && _cmbBidLots.Items.Count == 0)
            {
                if (string.IsNullOrEmpty(_bidSession.LotName) || _bidSession.CurrentBid <= 0)
                {
                    _cmbBidLots.Items.Add("Лот ещё не выбран — нажмите «Считать из игры»");
                }
                else
                {
                    _cmbBidLots.Items.Add(string.Format("Лот #{0} — {1} (—)  |  Текущая ставка {2}  |  Выкуп {3}",
                        Math.Max(1, _bidSession.SelectedLotIndex), _bidSession.LotName,
                        XtraCalculatorService.FormatRub(_bidSession.CurrentBid),
                        XtraCalculatorService.FormatRub(_bidSession.BuyoutPrice)));
                }
                _cmbBidLots.SelectedIndex = 0;
            }
            UpdateBidSummaryTexts();
        }

        private void UpdateBidSummaryTexts()
        {
            if (_lblBidPosition == null) return;
            if (_bidSession.CurrentBid <= 0 && _bidSession.BuyoutPrice <= 0)
            {
                _lblBidPosition.Text = "Лот не считан";
                _lblBidPosition.Foreground = WpfTheme.TextMuted;
                _lblBidCurrent.Text = "—";
                _lblBidNext.Text = "—";
                _lblBidBuyout.Text = "—";
                return;
            }

            _lblBidPosition.Text = _bidSession.PositionText;
            _lblBidPosition.Foreground = _bidSession.MyLastBid <= 0
                ? WpfTheme.TextPrimary
                : (_bidSession.IsLeading ? WpfTheme.Green : WpfTheme.Red);

            _lblBidCurrent.Text = XtraCalculatorService.FormatRub(_bidSession.CurrentBid);
            _bidSession.NextBid = XtraCalculatorService.ComputeNextBid(_bidSession.CurrentBid);
            _lblBidNext.Text = XtraCalculatorService.FormatRub(_bidSession.NextBid);
            _lblBidBuyout.Text = XtraCalculatorService.FormatRub(_bidSession.BuyoutPrice);
        }

        private void UpdateBidRunButton(bool running)
        {
            if (_btnBidRunStop == null) return;
            if (running)
            {
                _btnBidRunStop.Content = "■  Остановить";
                _btnBidRunStop.Style = (Style)Application.Current.Resources["BtnRed"];
            }
            else
            {
                _btnBidRunStop.Content = _cmbBidMode.SelectedIndex == 1 ? "▶  Запустить" : "▶  Наблюдать";
                _btnBidRunStop.Style = (Style)Application.Current.Resources["BtnGold"];
            }
        }

        private static StackPanel MakeTitledStepperControl(string caption, TextBox input, string unit, int step)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = caption,
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12.5,
                Margin = new Thickness(0, 0, 0, 6)
            });
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(input);

            var stArrows = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            var btnUp = new Button { Content = "▲", Width = 18, Height = 15, FontSize = 7, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = WpfTheme.TextMuted };
            var btnDn = new Button { Content = "▼", Width = 18, Height = 15, FontSize = 7, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = WpfTheme.TextMuted };
            btnUp.Click += delegate
            {
                long v = ParseLongSafe(input.Text, 0) + step;
                input.Text = v.ToString(CultureInfo.InvariantCulture);
            };
            btnDn.Click += delegate
            {
                long v = Math.Max(0, ParseLongSafe(input.Text, 0) - step);
                input.Text = v.ToString(CultureInfo.InvariantCulture);
            };
            stArrows.Children.Add(btnUp);
            stArrows.Children.Add(btnDn);
            Grid.SetColumn(stArrows, 1);
            row.Children.Add(stArrows);

            if (!string.IsNullOrEmpty(unit))
            {
                var u = new TextBlock
                {
                    Text = unit,
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 12.5,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(u, 2);
                row.Children.Add(u);
            }
            sp.Children.Add(row);
            return sp;
        }

        // =====================================================================
        // PAGE 2: ЦЕНА СКУПКИ (Buy Price Calculator)
        // =====================================================================
        private Grid BuildCalculatorPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Step-by-step guide
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Item + mode strip
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Left Params + Right Result
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Market strip
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Profit presets
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Apply bar
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Header
            var header = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock { Text = "Цена скупки", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            titleStack.Children.Add(new TextBlock { Text = "Помогает рассчитать максимальную цену покупки за 1 шт., чтобы после перепродажи и 5% комиссии оставаться в плюсе.", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 2, 0, 0) });
            var rightHdr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnApi = new Button { Content = "Доступ к API", Height = 34, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            btnApi.Click += delegate { ShowApiAccessDialog(); };
            var btnOpenItems = new Button { Width = 34, Height = 34, Padding = new Thickness(0), Margin = new Thickness(0, 0, 8, 0), ToolTip = "Открыть папку данных" };
            btnOpenItems.Content = WpfTheme.CreateSvgIcon("M 22 19 A 2 2 0 0 1 20 21 H 4 A 2 2 0 0 1 2 19 V 5 A 2 2 0 0 1 4 3 H 9 L 11 6 H 20 A 2 2 0 0 1 22 8 Z", WpfTheme.TextSecondary, 15, 1.6);
            btnOpenItems.Click += delegate { try { System.Diagnostics.Process.Start(AppDomain.CurrentDomain.BaseDirectory); } catch { } };
            var btnRefreshPrices = new Button { Content = "↻  Обновить цены", Height = 34, Padding = new Thickness(14, 0, 14, 0) };
            btnRefreshPrices.Click += delegate { var _t = RefreshCalculatorMarketAsync(); };

            rightHdr.Children.Add(btnApi);
            rightHdr.Children.Add(btnOpenItems);
            rightHdr.Children.Add(btnRefreshPrices);
            Grid.SetColumn(titleStack, 0);
            Grid.SetColumn(rightHdr, 1);
            header.Children.Add(titleStack);
            header.Children.Add(rightHdr);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            // Clear Step-by-step Instruction Banner
            var guideStrip = new Border
            {
                Background = FreezeBrush("#121722"),
                BorderBrush = FreezeBrush("#262F42"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 10),
                Child = new TextBlock
                {
                    Text = "Шаг 1: Выберите предмет и источник цены продажи («По рынку» из API или «Своя цена»)  →  Шаг 2: Укажите комиссию и желаемую прибыль (%)  →  Шаг 3: Нажмите «Применить лимит» — предел за 1 шт. сразу подставится в «Аукцион».",
                    Foreground = WpfTheme.TextSecondary,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap
                }
            };
            Grid.SetRow(guideStrip, 1);
            page.Children.Add(guideStrip);

            // Top Unified Item Selector + Base Picker button + Market/Custom toggle
            var topBar = new Grid();
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(270) });

            topBar.Children.Add(new TextBlock { Text = "Предмет", Foreground = WpfTheme.TextSecondary, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            var itemSelStack = new StackPanel();
            _cmbCalcItem = new ComboBox { Height = 36 };
            _cmbCalcItem.SelectionChanged += delegate
            {
                _calcSelectedCatalogId = "";
                _calcSelectedCatalogName = "";
                if (_lblCalcPickedExtra != null) _lblCalcPickedExtra.Visibility = Visibility.Collapsed;
                OnCalcItemSelected();
            };
            _lblCalcPickedExtra = new TextBlock { Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 4, 0, 0), Visibility = Visibility.Collapsed };
            itemSelStack.Children.Add(_cmbCalcItem);
            itemSelStack.Children.Add(_lblCalcPickedExtra);
            Grid.SetColumn(itemSelStack, 1);
            topBar.Children.Add(itemSelStack);

            var btnPickFromDb = new Button { Content = "Выбрать из базы (2275)", Height = 36, Padding = new Thickness(12, 0, 12, 0), FontSize = 12, VerticalAlignment = VerticalAlignment.Top, ToolTip = "Найти любой предмет STALCRAFT из общей базы для расчёта по EXBO API" };
            btnPickFromDb.Click += delegate
            {
                CatalogItem picked = ShowCatalogPickerDialog();
                if (picked != null)
                {
                    _calcSelectedCatalogId = picked.Id;
                    _calcSelectedCatalogName = picked.PrimaryName;
                    if (_lblCalcPickedExtra != null)
                    {
                        _lblCalcPickedExtra.Text = "Из базы: " + picked.PrimaryName + " (нажмите «Применить лимит», чтобы добавить в «Аукцион»)";
                        _lblCalcPickedExtra.Visibility = Visibility.Visible;
                    }
                    var _t = RefreshCalculatorMarketAsync();
                }
            };
            Grid.SetColumn(btnPickFromDb, 3);
            topBar.Children.Add(btnPickFromDb);

            var modeWrap = new Border { Background = WpfTheme.BgInput, BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Top };
            var modeGrid = new Grid();
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _btnCalcMarketMode = new Button { Content = "По рынку", Height = 30, FontSize = 12 };
            _btnCalcCustomMode = new Button { Content = "Своя цена продажи", Height = 30, FontSize = 12 };
            _btnCalcMarketMode.Click += delegate { SetCalcPriceMode(true); };
            _btnCalcCustomMode.Click += delegate { SetCalcPriceMode(false); };
            Grid.SetColumn(_btnCalcMarketMode, 0);
            Grid.SetColumn(_btnCalcCustomMode, 1);
            modeGrid.Children.Add(_btnCalcMarketMode);
            modeGrid.Children.Add(_btnCalcCustomMode);
            modeWrap.Child = modeGrid;
            Grid.SetColumn(modeWrap, 5);
            topBar.Children.Add(modeWrap);

            var topBarCard = WpfTheme.CreateCard(topBar, 12, "#141821", "#222836");
            topBarCard.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(topBarCard, 2);
            page.Children.Add(topBarCard);

            // Middle 2-column calculation block
            var mid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Sale parameters
            var pLeft = new StackPanel();
            var lHdr = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            lHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lHdr.Children.Add(new TextBlock { Text = "Параметры перепродажи", Foreground = WpfTheme.TextPrimary, FontSize = 15, FontWeight = FontWeights.Bold });
            _lblCalcSourceSubtitle = new TextBlock { Text = "Ручные лимиты • бессрочно", Foreground = WpfTheme.Gold, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(_lblCalcSourceSubtitle, 1);
            lHdr.Children.Add(_lblCalcSourceSubtitle);
            pLeft.Children.Add(lHdr);

            _txtCalcLotSize = new TextBox { Text = _settings.CalcLotSize.ToString(CultureInfo.InvariantCulture) };
            _txtCalcSaleUnit = new TextBox { Text = _settings.CalcCustomSalePrice.ToString(CultureInfo.InvariantCulture) };
            _txtCalcCommission = new TextBox { Text = _settings.CommissionPct.ToString("0.0", CultureInfo.InvariantCulture) };
            _txtCalcProfitPct = new TextBox { Text = _settings.TargetProfitPct.ToString("0.##", CultureInfo.InvariantCulture) };

            _txtCalcLotSize.TextChanged += delegate { RecalculateBuyPrice(); };
            _txtCalcSaleUnit.TextChanged += delegate { RecalculateBuyPrice(); };
            _txtCalcCommission.TextChanged += delegate { RecalculateBuyPrice(); };
            _txtCalcProfitPct.TextChanged += delegate { RecalculateBuyPrice(); };

            pLeft.Children.Add(MakeParamStepperRow("Пачка при продаже", _txtCalcLotSize, "шт.", 1, 1, 1000));
            pLeft.Children.Add(MakeParamStepperRow("Цена продажи за 1 шт.", _txtCalcSaleUnit, "₽", 500, 1, 100000000));
            _lblCalcModeHint = new TextBlock
            {
                Foreground = WpfTheme.Green,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, -4, 0, 8)
            };
            pLeft.Children.Add(_lblCalcModeHint);
            pLeft.Children.Add(MakeParamStepperRow("Комиссия аукциона", _txtCalcCommission, "%", 1, 0, 50));
            pLeft.Children.Add(MakeParamStepperRow("Желаемая прибыль", _txtCalcProfitPct, "%", 1, 0, 500));

            var leftCard = WpfTheme.CreateCard(pLeft, 18, "#141821", "#222836");
            Grid.SetColumn(leftCard, 0);
            mid.Children.Add(leftCard);

            // Right: Calculated Result
            var pRight = new StackPanel();
            var rTop = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            rTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var rLeftRes = new StackPanel();
            rLeftRes.Children.Add(new TextBlock { Text = "ПОКУПАТЬ НЕ ДОРОЖЕ (за 1 шт.)", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) });
            _lblCalcLimitUnitBig = new TextBlock { Text = "54 232 ₽", Foreground = WpfTheme.Gold, FontSize = 30, FontWeight = FontWeights.Bold };
            rLeftRes.Children.Add(_lblCalcLimitUnitBig);

            var rRightCmp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _lblCalcCmpSingle = new TextBlock { Text = "Текущий (1 шт.): 54 500 ₽", Foreground = WpfTheme.TextSecondary, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right };
            _lblCalcCmpBulk = new TextBlock { Text = "Текущий (опт): 52 000 ₽", Foreground = WpfTheme.TextSecondary, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 4, 0, 0) };
            rRightCmp.Children.Add(_lblCalcCmpSingle);
            rRightCmp.Children.Add(_lblCalcCmpBulk);

            Grid.SetColumn(rLeftRes, 0);
            Grid.SetColumn(rRightCmp, 1);
            rTop.Children.Add(rLeftRes);
            rTop.Children.Add(rRightCmp);
            pRight.Children.Add(rTop);
            pRight.Children.Add(new Border { Height = 1, Background = WpfTheme.BorderSubtle, Margin = new Thickness(0, 0, 0, 10) });

            _lblCalcSaleTotal = new TextBlock { Foreground = WpfTheme.TextPrimary, FontSize = 13, FontWeight = FontWeights.SemiBold };
            _lblCalcCommVal = new TextBlock { Foreground = WpfTheme.Red, FontSize = 13, FontWeight = FontWeights.SemiBold };
            _lblCalcNetRev = new TextBlock { Foreground = WpfTheme.TextPrimary, FontSize = 13, FontWeight = FontWeights.SemiBold };
            _lblCalcPurchaseTotal = new TextBlock { Foreground = WpfTheme.TextPrimary, FontSize = 13, FontWeight = FontWeights.SemiBold };
            _lblCalcNetProfit = new TextBlock { Foreground = WpfTheme.Green, FontSize = 14, FontWeight = FontWeights.Bold };

            pRight.Children.Add(MakeBreakdownRow("Продажа лота", _lblCalcSaleTotal));
            pRight.Children.Add(MakeBreakdownRow("Комиссия (5%)", _lblCalcCommVal));
            pRight.Children.Add(MakeBreakdownRow("К получению", _lblCalcNetRev));
            pRight.Children.Add(MakeBreakdownRow("Закупка лота", _lblCalcPurchaseTotal));
            pRight.Children.Add(MakeBreakdownRow("Чистая прибыль", _lblCalcNetProfit));

            var rightCard = WpfTheme.CreateCard(pRight, 18, "#141821", "#222836");
            Grid.SetColumn(rightCard, 2);
            mid.Children.Add(rightCard);

            Grid.SetRow(mid, 3);
            page.Children.Add(mid);

            // Market bar
            var mktGrid = new Grid();
            mktGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mktGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _lblCalcMarketOffers = new TextBlock { Text = "Предложения (0)  •  —", Foreground = WpfTheme.TextSecondary, FontSize = 12.5 };
            _lblCalcMarketSales = new TextBlock { Text = "Продажи (0)  •  —", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(_lblCalcMarketOffers, 0);
            Grid.SetColumn(_lblCalcMarketSales, 1);
            mktGrid.Children.Add(_lblCalcMarketOffers);
            mktGrid.Children.Add(_lblCalcMarketSales);

            var mktCard = WpfTheme.CreateCard(mktGrid, 14, "#141821", "#222836");
            mktCard.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(mktCard, 4);
            page.Children.Add(mktCard);

            // Profit Presets Row: 5%, 10%, 15%, 20%
            var presetGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            double[] pcts = { 5, 10, 15, 20 };
            for (int i = 0; i < 4; i++)
            {
                presetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 3) presetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });

                double pVal = pcts[i];
                var pst = new StackPanel();
                var pTop = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                pTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                pTop.Children.Add(new TextBlock { Text = pVal.ToString("0") + " %", Foreground = WpfTheme.TextPrimary, FontSize = 13, FontWeight = FontWeights.Bold });
                pTop.Children.Add(new Border
                {
                    Width = 8, Height = 8, CornerRadius = new CornerRadius(4),
                    Background = pVal == 15 ? WpfTheme.Gold : FreezeBrush("#2B3446"),
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
                });
                pst.Children.Add(pTop);

                var pPrice = new TextBlock { Text = "—", Foreground = WpfTheme.TextPrimary, FontSize = 17, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 2) };
                var pSub = new TextBlock { Text = string.Format("Прибыль {0:0}% к закупу", pVal), Foreground = WpfTheme.TextMuted, FontSize = 11.5 };
                pst.Children.Add(pPrice);
                pst.Children.Add(pSub);

                var pCard = new Border
                {
                    Background = FreezeBrush("#141821"),
                    BorderBrush = WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 12, 14, 12),
                    Cursor = Cursors.Hand,
                    Child = pst
                };
                pCard.MouseLeftButtonUp += delegate
                {
                    _txtCalcProfitPct.Text = pVal.ToString("0", CultureInfo.InvariantCulture);
                    RecalculateBuyPrice();
                };

                _presetCards[i] = pCard;
                _presetPriceTexts[i] = pPrice;
                _presetSubTexts[i] = pSub;
                Grid.SetColumn(pCard, i * 2);
                presetGrid.Children.Add(pCard);
            }
            Grid.SetRow(presetGrid, 5);
            page.Children.Add(presetGrid);

            // Apply bar
            var applyBar = new Grid();
            applyBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            applyBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
            applyBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            applyBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            applyBar.Children.Add(new TextBlock { Text = "КУДА ЗАПИСАТЬ", Foreground = WpfTheme.TextMuted, FontSize = 11.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            _cmbCalcApplyTarget = new ComboBox { Height = 34 };
            _cmbCalcApplyTarget.Items.Add("Оба лимита (1 шт. и опт)");
            _cmbCalcApplyTarget.Items.Add("Только одиночный лот");
            _cmbCalcApplyTarget.Items.Add("Только оптом (в пачке)");
            _cmbCalcApplyTarget.SelectedIndex = 0;
            _cmbCalcApplyTarget.SelectionChanged += delegate { RecalculateBuyPrice(); };
            Grid.SetColumn(_cmbCalcApplyTarget, 1);
            applyBar.Children.Add(_cmbCalcApplyTarget);

            _lblCalcApplySummary = new TextBlock { Foreground = WpfTheme.TextSecondary, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            Grid.SetColumn(_lblCalcApplySummary, 2);
            applyBar.Children.Add(_lblCalcApplySummary);

            var btnApply = new Button { Content = "✓  Применить лимит", Height = 36, Padding = new Thickness(18, 0, 18, 0) };
            btnApply.Style = (Style)Application.Current.Resources["BtnGold"];
            btnApply.Click += delegate { ApplyCalcLimitToSelectedItem(); };
            Grid.SetColumn(btnApply, 3);
            applyBar.Children.Add(btnApply);

            var applyCard = WpfTheme.CreateCard(applyBar, 14, "#141821", "#222836");
            Grid.SetRow(applyCard, 6);
            page.Children.Add(applyCard);

            UpdateCalcModeButtons();
            return page;
        }

        private CatalogItem ShowCatalogPickerDialog()
        {
            CatalogItem chosen = null;
            var dlg = CreateModalWindow("Выбор предмета из базы STALCRAFT", 520, 440);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "Введите минимум 2 буквы названия предмета для расчёта по EXBO API", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 0, 0, 8) });
            var txtQ = new TextBox { Height = 36, FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
            var lst = new ListBox { Height = 260, ItemTemplate = WpfTheme.CreateSearchItemTemplate() };
            foreach (CatalogItem ci in _itemDb.Search("", 25)) lst.Items.Add(ci);
            txtQ.TextChanged += delegate
            {
                lst.Items.Clear();
                foreach (CatalogItem ci in _itemDb.Search(txtQ.Text.Trim(), 35)) lst.Items.Add(ci);
            };
            lst.MouseDoubleClick += delegate
            {
                var p = lst.SelectedItem as CatalogItem;
                if (p != null) { chosen = p; dlg.DialogResult = true; }
            };
            st.Children.Add(txtQ);
            st.Children.Add(lst);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var btnCancel = new Button { Content = "Отмена", Height = 34, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            btnCancel.Click += delegate { dlg.DialogResult = false; };
            var btnOk = new Button { Content = "Выбрать", Height = 34, Padding = new Thickness(18, 0, 18, 0) };
            btnOk.Style = (Style)Application.Current.Resources["BtnGold"];
            btnOk.Click += delegate
            {
                chosen = lst.SelectedItem as CatalogItem;
                if (chosen != null) dlg.DialogResult = true;
            };
            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnOk);
            st.Children.Add(btnRow);

            ((Border)dlg.Content).Child = st;
            txtQ.Focus();
            bool? res = dlg.ShowDialog();
            return res == true ? chosen : null;
        }

        private Grid MakeParamStepperRow(string label, TextBox box, string unit, int step, int minVal, int maxVal)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(136) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });

            g.Children.Add(new TextBlock { Text = label, Foreground = WpfTheme.TextSecondary, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });

            box.Height = 32;
            box.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(box, 1);
            g.Children.Add(box);

            var stArrows = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            var btnUp = new Button { Content = "▲", Width = 18, Height = 14, FontSize = 7, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = WpfTheme.TextMuted };
            var btnDn = new Button { Content = "▼", Width = 18, Height = 14, FontSize = 7, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = WpfTheme.TextMuted };
            btnUp.Click += delegate
            {
                double v = ParseDoubleSafe(box.Text, minVal) + step;
                box.Text = Math.Min(maxVal, v).ToString("0.##", CultureInfo.InvariantCulture);
            };
            btnDn.Click += delegate
            {
                double v = ParseDoubleSafe(box.Text, minVal) - step;
                box.Text = Math.Max(minVal, v).ToString("0.##", CultureInfo.InvariantCulture);
            };
            stArrows.Children.Add(btnUp);
            stArrows.Children.Add(btnDn);
            Grid.SetColumn(stArrows, 2);
            g.Children.Add(stArrows);

            var uLbl = new TextBlock { Text = unit, Foreground = WpfTheme.TextMuted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(uLbl, 3);
            g.Children.Add(uLbl);
            return g;
        }

        private static Grid MakeBreakdownRow(string label, TextBlock valueBlock)
        {
            var g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Text = label, Foreground = WpfTheme.TextSecondary, FontSize = 13 });
            Grid.SetColumn(valueBlock, 1);
            g.Children.Add(valueBlock);
            return g;
        }

        private void RefreshCalculatorItemList()
        {
            if (_cmbCalcItem == null) return;
            _calcSyncLock = true;
            try
            {
                int prev = _cmbCalcItem.SelectedIndex;
                _cmbCalcItem.Items.Clear();
                foreach (XtraBuyItem it in _items)
                    _cmbCalcItem.Items.Add(it);
                _cmbCalcItem.DisplayMemberPath = "Name";
                if (_cmbCalcItem.Items.Count > 0)
                    _cmbCalcItem.SelectedIndex = (prev >= 0 && prev < _cmbCalcItem.Items.Count) ? prev : 0;
            }
            finally { _calcSyncLock = false; }
            OnCalcItemSelected();
        }

        private void SetCalcPriceMode(bool useMarket)
        {
            _settings.CalcUseMarketPrice = useMarket;
            UpdateCalcModeButtons();
            if (useMarket)
            {
                long cached = 0;
                if (_lastMarketSnap != null && _lastMarketSnap.EffectiveMarketPrice > 0)
                    cached = _lastMarketSnap.EffectiveMarketPrice;
                else
                {
                    var it = _cmbCalcItem != null ? _cmbCalcItem.SelectedItem as XtraBuyItem : null;
                    if (it != null) cached = it.MarketAvgSalePrice > 0 ? it.MarketAvgSalePrice : it.MarketMinSinglePrice;
                }
                if (cached > 0)
                {
                    _calcSyncLock = true;
                    try { _txtCalcSaleUnit.Text = cached.ToString(CultureInfo.InvariantCulture); }
                    finally { _calcSyncLock = false; }
                    RecalculateBuyPrice();
                }
                var _t = RefreshCalculatorMarketAsync();
            }
            else
            {
                if (!string.IsNullOrEmpty(_calcLastItemKey) && _customCalcSalePrices.ContainsKey(_calcLastItemKey))
                {
                    _calcSyncLock = true;
                    try { _txtCalcSaleUnit.Text = _customCalcSalePrices[_calcLastItemKey].ToString(CultureInfo.InvariantCulture); }
                    finally { _calcSyncLock = false; }
                }
                RecalculateBuyPrice();
            }
        }

        private void UpdateCalcModeButtons()
        {
            bool mkt = _settings.CalcUseMarketPrice;
            if (_btnCalcMarketMode != null)
            {
                _btnCalcMarketMode.Background = mkt ? FreezeBrush("#1B3B2B") : Brushes.Transparent;
                _btnCalcMarketMode.BorderBrush = mkt ? WpfTheme.Green : Brushes.Transparent;
                _btnCalcMarketMode.BorderThickness = new Thickness(1);
                _btnCalcMarketMode.Foreground = mkt ? WpfTheme.TextPrimary : WpfTheme.TextMuted;
            }
            if (_btnCalcCustomMode != null)
            {
                _btnCalcCustomMode.Background = !mkt ? FreezeBrush("#342815") : Brushes.Transparent;
                _btnCalcCustomMode.BorderBrush = !mkt ? WpfTheme.Gold : Brushes.Transparent;
                _btnCalcCustomMode.BorderThickness = new Thickness(1);
                _btnCalcCustomMode.Foreground = !mkt ? WpfTheme.TextPrimary : WpfTheme.TextMuted;
            }
            if (_txtCalcSaleUnit != null)
            {
                _txtCalcSaleUnit.IsReadOnly = mkt;
                _txtCalcSaleUnit.Foreground = mkt ? WpfTheme.Green : WpfTheme.TextPrimary;
                _txtCalcSaleUnit.BorderBrush = mkt ? FreezeBrush("#2EB86C") : WpfTheme.BorderSubtle;
                _txtCalcSaleUnit.ToolTip = mkt
                    ? "Включён режим «По рынку»: цена подтягивается автоматически из EXBO API. Для ручного ввода переключите сверху на «Своя цена продажи»."
                    : "Ручной режим: введите свою цену перепродажи за 1 шт.";
            }
            if (_lblCalcSourceSubtitle != null)
            {
                _lblCalcSourceSubtitle.Text = mkt ? "✓ ПО РЫНКУ (EXBO API)" : "✎ СВОЯ ЦЕНА (вручную)";
                _lblCalcSourceSubtitle.Foreground = mkt ? WpfTheme.Green : WpfTheme.Gold;
            }
            if (_lblCalcModeHint != null)
            {
                _lblCalcModeHint.Text = mkt
                    ? "✓ Поле зафиксировано по рынку (EXBO API). Чтобы ввести свою цену — нажмите «Своя цена продажи»."
                    : "✎ Ручная цена перепродажи (сохраняется отдельно для этого предмета).";
                _lblCalcModeHint.Foreground = mkt ? WpfTheme.Green : WpfTheme.TextMuted;
            }
        }

        private void OnCalcItemSelected()
        {
            if (_calcSyncLock || _cmbCalcItem == null) return;
            var it = _cmbCalcItem.SelectedItem as XtraBuyItem;
            if (it == null) return;

            if (!string.IsNullOrEmpty(_calcLastItemKey) && !_settings.CalcUseMarketPrice && _txtCalcSaleUnit != null)
                _customCalcSalePrices[_calcLastItemKey] = Math.Max(0, ParseLongSafe(_txtCalcSaleUnit.Text, 0));

            _calcLastItemKey = it.Name ?? "";
            _lastMarketSnap = null;
            if (_lblCalcCmpSingle != null) _lblCalcCmpSingle.Text = "Текущий (1 шт.): " + XtraCalculatorService.FormatRub(it.SinglePriceLimit);
            if (_lblCalcCmpBulk != null) _lblCalcCmpBulk.Text = "Текущий (опт): " + XtraCalculatorService.FormatRub(it.BulkPriceLimit);

            long saleToShow = 0;
            if (_settings.CalcUseMarketPrice)
            {
                saleToShow = it.MarketAvgSalePrice > 0 ? it.MarketAvgSalePrice : it.MarketMinSinglePrice;
                if (it.MarketAvgSalePrice > 0 || it.MarketMinSinglePrice > 0 || it.MarketMinBulkUnitPrice > 0)
                {
                    if (_lblCalcMarketOffers != null)
                        _lblCalcMarketOffers.Text = string.Format("Рынок ({0}): поштучно {1}  •  оптом {2}",
                            it.Name, XtraCalculatorService.FormatRub(it.MarketMinSinglePrice), XtraCalculatorService.FormatRub(it.MarketMinBulkUnitPrice));
                    if (_lblCalcMarketSales != null)
                        _lblCalcMarketSales.Text = string.Format("Ср. цена продаж: {0} ({1})",
                            XtraCalculatorService.FormatRub(it.MarketAvgSalePrice), string.IsNullOrEmpty(it.MarketUpdatedAt) ? "кэш" : it.MarketUpdatedAt);
                }
                else
                {
                    if (_lblCalcMarketOffers != null) _lblCalcMarketOffers.Text = string.Format("Рынок ({0}): данных нет — загружаем API...", it.Name);
                    if (_lblCalcMarketSales != null) _lblCalcMarketSales.Text = "Или нажмите «Своя цена продажи»";
                    if (it.SinglePriceLimit > 0)
                        saleToShow = (long)Math.Round(it.SinglePriceLimit * (1.0 + _settings.TargetProfitPct / 100.0) / Math.Max(0.1, 1.0 - _settings.CommissionPct / 100.0));
                }

                if (_txtCalcSaleUnit != null)
                {
                    _calcSyncLock = true;
                    try { _txtCalcSaleUnit.Text = saleToShow.ToString(CultureInfo.InvariantCulture); }
                    finally { _calcSyncLock = false; }
                }
                RecalculateBuyPrice();

                if (!string.IsNullOrWhiteSpace(_config.ApiBearerToken))
                {
                    var _t = RefreshCalculatorMarketAsync();
                }
            }
            else
            {
                if (_customCalcSalePrices.ContainsKey(_calcLastItemKey))
                    saleToShow = _customCalcSalePrices[_calcLastItemKey];
                else if (it.MarketAvgSalePrice > 0)
                    saleToShow = it.MarketAvgSalePrice;
                else if (it.SinglePriceLimit > 0)
                    saleToShow = (long)Math.Round(it.SinglePriceLimit * (1.0 + _settings.TargetProfitPct / 100.0) / Math.Max(0.1, 1.0 - _settings.CommissionPct / 100.0));

                if (_txtCalcSaleUnit != null)
                {
                    _calcSyncLock = true;
                    try { _txtCalcSaleUnit.Text = saleToShow.ToString(CultureInfo.InvariantCulture); }
                    finally { _calcSyncLock = false; }
                }
                RecalculateBuyPrice();
            }
        }

        private void RecalculateBuyPrice()
        {
            if (_lblCalcLimitUnitBig == null || _calcSyncLock) return;
            int lotSize = Math.Max(1, (int)ParseLongSafe(_txtCalcLotSize.Text, 1));
            long saleUnit = Math.Max(0, ParseLongSafe(_txtCalcSaleUnit.Text, 0));
            double comm = ParseDoubleSafe(_txtCalcCommission.Text, 5.0);
            double profit = ParseDoubleSafe(_txtCalcProfitPct.Text, 15.0);

            _settings.CalcLotSize = lotSize;
            _settings.CalcCustomSalePrice = saleUnit;
            if (!string.IsNullOrEmpty(_calcLastItemKey) && !_settings.CalcUseMarketPrice)
                _customCalcSalePrices[_calcLastItemKey] = saleUnit;
            _settings.CommissionPct = comm;
            _settings.TargetProfitPct = profit;

            XtraCalcResult res = XtraCalculatorService.Calculate(lotSize, saleUnit, comm, profit);
            _lblCalcLimitUnitBig.Text = XtraCalculatorService.FormatRub(res.LimitPerUnit);
            _lblCalcSaleTotal.Text = XtraCalculatorService.FormatRub(res.SaleRevenueTotal);
            _lblCalcCommVal.Text = "−" + XtraCalculatorService.FormatRub(res.AuctionCommission);
            _lblCalcNetRev.Text = XtraCalculatorService.FormatRub(res.NetRevenue);
            _lblCalcPurchaseTotal.Text = XtraCalculatorService.FormatRub(res.MaxPurchaseTotal);
            _lblCalcNetProfit.Text = XtraCalculatorService.FormatRub(res.NetProfit);

            double[] pcts = { 5, 10, 15, 20 };
            for (int i = 0; i < 4; i++)
            {
                XtraCalcResult pr = XtraCalculatorService.Calculate(lotSize, saleUnit, comm, pcts[i]);
                if (_presetPriceTexts[i] != null) _presetPriceTexts[i].Text = XtraCalculatorService.FormatRub(pr.LimitPerUnit);
                bool active = Math.Abs(profit - pcts[i]) < 0.05;
                if (_presetCards[i] != null)
                {
                    _presetCards[i].Background = FreezeBrush(active ? "#241D13" : "#141821");
                    _presetCards[i].BorderBrush = active ? WpfTheme.Gold : WpfTheme.BorderSubtle;
                }
            }

            if (_lblCalcApplySummary != null && _cmbCalcApplyTarget != null)
            {
                string fmt = XtraCalculatorService.FormatRub(res.LimitPerUnit);
                int idx = _cmbCalcApplyTarget.SelectedIndex;
                if (idx == 1) _lblCalcApplySummary.Text = string.Format("Лимит «Одиночный лот» станет {0}", fmt);
                else if (idx == 2) _lblCalcApplySummary.Text = string.Format("Лимит «Оптом за 1 шт.» станет {0}", fmt);
                else _lblCalcApplySummary.Text = string.Format("Запишется в оба лимита: по {0} / шт.", fmt);
            }
        }

        private async Task RefreshCalculatorMarketAsync()
        {
            string itemId = "";
            string itemName = "";
            if (!string.IsNullOrEmpty(_calcSelectedCatalogId))
            {
                itemId = _calcSelectedCatalogId;
                itemName = _calcSelectedCatalogName;
            }
            else
            {
                var it = _cmbCalcItem.SelectedItem as XtraBuyItem;
                if (it == null) return;
                itemName = it.Name;
                itemId = !string.IsNullOrEmpty(it.CatalogItemId) ? it.CatalogItemId : "";
                if (string.IsNullOrEmpty(itemId))
                {
                    CatalogItem found = _itemDb.FindByName(it.Name);
                    if (found != null) { itemId = found.Id; it.CatalogItemId = itemId; }
                }
            }
            if (string.IsNullOrEmpty(itemId))
            {
                _lblCalcMarketOffers.Text = "Предложения (0)  •  ID предмета не найден в базе";
                return;
            }

            _lblCalcMarketOffers.Text = "Загрузка EXBO API (" + itemName + ")...";
            Task<LotsFetchResult> tLots = _apiClient.FetchAuctionLotsAsync(_config.ApiUseProduction, _config.ApiRegion, itemId, _config.ApiBearerToken, 200);
            Task<HistoryFetchResult> tHist = _apiClient.FetchSalesHistoryAsync(_config.ApiUseProduction, _config.ApiRegion, itemId, _config.ApiBearerToken, 100);
            await Task.WhenAll(tLots, tHist);

            XtraMarketSnapshot snap = XtraCalculatorService.BuildMarketSnapshot(tLots.Result, tHist.Result);
            _lastMarketSnap = snap;
            if (!snap.Success)
            {
                _lblCalcMarketOffers.Text = "Ошибка API: " + snap.ErrorMessage;
                _lblCalcMarketSales.Text = "Проверьте Доступ к API";
                return;
            }

            _lblCalcMarketOffers.Text = string.Format("Поштучно ({0}): мин. {1}  •  Оптом ({2}): мин. {3}",
                snap.SingleOffersCount, XtraCalculatorService.FormatRub(snap.MinSingleUnitPrice),
                snap.BulkOffersCount, XtraCalculatorService.FormatRub(snap.MinBulkUnitPrice));
            _lblCalcMarketSales.Text = string.Format("Продажи ({0}): ср. {1}  •  медиана {2} ({3})",
                snap.SalesCount, XtraCalculatorService.FormatRub(snap.AverageSaleUnitPrice),
                XtraCalculatorService.FormatRub(snap.MedianSaleUnitPrice), snap.LastSaleTimeText);

            var selItem = string.IsNullOrEmpty(_calcSelectedCatalogId) && _cmbCalcItem != null ? _cmbCalcItem.SelectedItem as XtraBuyItem : null;
            if (selItem != null)
            {
                selItem.MarketMinSinglePrice = snap.MinSingleUnitPrice;
                selItem.MarketMinBulkUnitPrice = snap.MinBulkUnitPrice;
                selItem.MarketAvgSalePrice = snap.AverageSaleUnitPrice;
                selItem.MarketUpdatedAt = DateTime.Now.ToString("HH:mm");
                XtraStorage.SaveItems(_items);
            }

            if (_settings.CalcUseMarketPrice && snap.EffectiveMarketPrice > 0)
            {
                _calcSyncLock = true;
                try { _txtCalcSaleUnit.Text = snap.EffectiveMarketPrice.ToString(CultureInfo.InvariantCulture); }
                finally { _calcSyncLock = false; }
                RecalculateBuyPrice();
            }
        }

        private void ApplyCalcLimitToSelectedItem()
        {
            XtraBuyItem target = null;
            if (!string.IsNullOrEmpty(_calcSelectedCatalogId) && !string.IsNullOrEmpty(_calcSelectedCatalogName))
            {
                foreach (XtraBuyItem existing in _items)
                {
                    if (existing.CatalogItemId == _calcSelectedCatalogId ||
                        string.Equals(existing.Name, _calcSelectedCatalogName, StringComparison.OrdinalIgnoreCase))
                    {
                        target = existing;
                        break;
                    }
                }
                if (target == null)
                {
                    target = new XtraBuyItem
                    {
                        CatalogItemId = _calcSelectedCatalogId,
                        Name = _calcSelectedCatalogName,
                        Enabled = true,
                        SinglePriceLimit = 0,
                        BulkPriceLimit = 0,
                        MinStack = 5,
                        MaxStack = 50,
                        IconKind = _calcSelectedCatalogName.ToLowerInvariant().Contains("инструм") ? "wrench" : "gear"
                    };
                    _items.Add(target);
                }
            }
            else
            {
                target = _cmbCalcItem.SelectedItem as XtraBuyItem;
            }
            if (target == null) return;

            XtraCalcResult res = XtraCalculatorService.Calculate(
                _settings.CalcLotSize, _settings.CalcCustomSalePrice, _settings.CommissionPct, _settings.TargetProfitPct);

            int mode = _cmbCalcApplyTarget != null ? _cmbCalcApplyTarget.SelectedIndex : 0;
            if (mode == 0 || mode == 1) target.SinglePriceLimit = res.LimitPerUnit;
            if (mode == 0 || mode == 2) target.BulkPriceLimit = res.LimitPerUnit;

            XtraStorage.SaveItems(_items);
            XtraStorage.SaveSettings(_settings);
            RefreshDashboardItems();
            RefreshCalculatorItemList();
            _cmbCalcItem.SelectedItem = target;

            _journal.Insert(0, new XtraJournalEntry
            {
                Timestamp = DateTime.Now,
                Kind = "Лимит",
                ItemName = target.Name,
                Quantity = _settings.CalcLotSize,
                UnitPrice = res.LimitPerUnit,
                TotalPrice = res.MaxPurchaseTotal,
                Message = string.Format("Применён расчётный лимит {0} за шт. ({1:0.#}% прибыль).", XtraCalculatorService.FormatRub(res.LimitPerUnit), _settings.TargetProfitPct)
            });
            XtraStorage.SaveJournal(_journal);
            RefreshJournalUi();
        }

        // =====================================================================
        // PAGE 3: ЖУРНАЛ (Activity Log)
        // =====================================================================
        private Grid BuildJournalPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = "Журнал", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            _lblJournalStats = new TextBlock { Text = "0 записей", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, Margin = new Thickness(14, 5, 0, 0) };
            left.Children.Add(_lblJournalStats);

            var right = new StackPanel { Orientation = Orientation.Horizontal };
            _cmbJournalFilter = new ComboBox { Width = 170, Height = 34, Margin = new Thickness(0, 0, 8, 0) };
            _cmbJournalFilter.Items.Add("Все события");
            _cmbJournalFilter.Items.Add("Покупка");
            _cmbJournalFilter.Items.Add("Совпадение");
            _cmbJournalFilter.Items.Add("Ставка");
            _cmbJournalFilter.Items.Add("Бот");
            _cmbJournalFilter.SelectedIndex = 0;
            _cmbJournalFilter.SelectionChanged += delegate { RefreshJournalUi(); };

            var btnClear = new Button { Content = "Очистить журнал", Height = 34, Padding = new Thickness(14, 0, 14, 0) };
            btnClear.Click += delegate
            {
                _journal.Clear();
                XtraStorage.SaveJournal(_journal);
                RefreshJournalUi();
            };
            right.Children.Add(_cmbJournalFilter);
            right.Children.Add(btnClear);

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            header.Children.Add(left);
            header.Children.Add(right);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            _journalListPanel = new StackPanel();
            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _journalListPanel };
            var card = WpfTheme.CreateCard(sv, 16, "#141821", "#222836");
            Grid.SetRow(card, 1);
            page.Children.Add(card);
            return page;
        }

        private void RefreshJournalUi()
        {
            if (_journalListPanel == null) return;
            _journalListPanel.Children.Clear();
            string filter = _cmbJournalFilter != null && _cmbJournalFilter.SelectedIndex > 0 ? _cmbJournalFilter.SelectedItem.ToString() : "";
            int shown = 0;

            foreach (XtraJournalEntry e in _journal)
            {
                if (!string.IsNullOrEmpty(filter) && e.Kind != filter) continue;
                shown++;

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });

                row.Children.Add(new TextBlock { Text = e.Timestamp.ToString("HH:mm:ss"), Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center });

                Brush kindCol = e.Kind == "Покупка" ? WpfTheme.Green : (e.Kind == "Совпадение" ? WpfTheme.Gold : WpfTheme.TextSecondary);
                var badge = new Border { Background = FreezeBrush("#1C2230"), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 2, 8, 2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
                badge.Child = new TextBlock { Text = e.Kind ?? "Событие", Foreground = kindCol, FontSize = 11, FontWeight = FontWeights.SemiBold };
                Grid.SetColumn(badge, 1);
                row.Children.Add(badge);

                var itemLbl = new TextBlock { Text = e.ItemName ?? "—", Foreground = WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(itemLbl, 2);
                row.Children.Add(itemLbl);

                string fullMsg = e.Message ?? "";
                if (e.Quantity > 1 && e.UnitPrice > 0)
                    fullMsg += string.Format("  [{0} шт. по {1}/шт]", e.Quantity, XtraCalculatorService.FormatRub(e.UnitPrice));
                var msgLbl = new TextBlock { Text = fullMsg, Foreground = WpfTheme.TextSecondary, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 0, 8, 0) };
                Grid.SetColumn(msgLbl, 3);
                row.Children.Add(msgLbl);

                var sumLbl = new TextBlock { Text = e.TotalPrice > 0 ? XtraCalculatorService.FormatRub(e.TotalPrice) : "", Foreground = kindCol, FontSize = 12.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(sumLbl, 4);
                row.Children.Add(sumLbl);

                _journalListPanel.Children.Add(new Border { BorderBrush = FreezeBrush("#1C2230"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(4, 9, 4, 9), Child = row });
            }

            if (shown == 0)
            {
                _journalListPanel.Children.Add(new TextBlock
                {
                    Text = "Событий пока нет. Запустите бота аукциона, монитор ставок или примените лимит в калькуляторе.",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 13,
                    Margin = new Thickness(8, 16, 8, 16)
                });
            }

            if (_lblJournalStats != null)
                _lblJournalStats.Text = string.Format("{0} записей", shown);

            RefreshObserverDashboardHistory();
        }

        private void RefreshObserverDashboardHistory()
        {
            if (_dashObserverMatchesPanel == null) return;
            _dashObserverMatchesPanel.Children.Clear();
            int fMode = _cmbDashHistFilter != null ? _cmbDashHistFilter.SelectedIndex : 0;
            int totalMatches = 0;
            int shown = 0;
            XtraJournalEntry latestEntry = null;

            foreach (XtraJournalEntry e in _journal)
            {
                if (e.Kind != "Совпадение" && e.Kind != "Покупка") continue;
                totalMatches++;
                if (latestEntry == null) latestEntry = e;

                if (fMode == 1 && e.Kind != "Совпадение") continue;
                if (fMode == 2 && e.Kind != "Покупка") continue;
                shown++;
                if (shown > 60) continue;

                bool isBuy = e.Kind == "Покупка";
                var cardStack = new StackPanel();

                var topRow = new Grid();
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                topRow.Children.Add(new TextBlock { Text = e.Timestamp.ToString("HH:mm:ss"), Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center });

                var pill = new Border
                {
                    Background = FreezeBrush(isBuy ? "#193022" : "#241E14"),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(7, 2, 7, 2),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = isBuy ? "КУПЛЕНО" : "ВЗЯЛ БЫ", Foreground = isBuy ? WpfTheme.Green : WpfTheme.Gold, FontSize = 10.5, FontWeight = FontWeights.Bold }
                };
                Grid.SetColumn(pill, 1);
                topRow.Children.Add(pill);

                var itemLbl = new TextBlock
                {
                    Text = string.Format("{0}  × {1} шт.", e.ItemName ?? "—", Math.Max(1, e.Quantity)),
                    Foreground = WpfTheme.TextPrimary,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(itemLbl, 2);
                topRow.Children.Add(itemLbl);

                string priceStr = e.TotalPrice > 0
                    ? (e.Quantity > 1
                        ? string.Format("{0}  ({1}/шт)", XtraCalculatorService.FormatRub(e.TotalPrice), XtraCalculatorService.FormatRub(e.UnitPrice))
                        : XtraCalculatorService.FormatRub(e.TotalPrice))
                    : "";
                var priceLbl = new TextBlock { Text = priceStr, Foreground = isBuy ? WpfTheme.Green : WpfTheme.Gold, FontSize = 13, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(priceLbl, 3);
                topRow.Children.Add(priceLbl);

                cardStack.Children.Add(topRow);
                cardStack.Children.Add(new TextBlock
                {
                    Text = e.Message ?? "",
                    Foreground = WpfTheme.TextSecondary,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(152, 4, 0, 0)
                });

                _dashObserverMatchesPanel.Children.Add(new Border
                {
                    Background = FreezeBrush("#121722"),
                    BorderBrush = FreezeBrush("#1E2536"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = cardStack
                });
            }

            if (shown == 0)
            {
                _dashObserverMatchesPanel.Children.Add(new TextBlock
                {
                    Text = "Находок пока нет. Запустите «Наблюдение» — здесь подробно появятся все лоты с разбором (шт., цена/шт., лимит, профит).",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 16, 4, 16)
                });
            }

            if (_btnDashTabHistory != null)
                _btnDashTabHistory.Content = string.Format("Находки и сделки ({0})", totalMatches);

            if (_lblDashLatestMatch != null)
            {
                if (latestEntry == null)
                {
                    _lblDashLatestMatch.Text = "Последняя находка: пока нет.";
                    _lblDashLatestMatch.Foreground = WpfTheme.TextMuted;
                }
                else
                {
                    _lblDashLatestMatch.Text = string.Format("Последняя находка ({0}): {1} × {2} шт. — {3} ({4})",
                        latestEntry.Timestamp.ToString("HH:mm:ss"),
                        latestEntry.ItemName, Math.Max(1, latestEntry.Quantity),
                        XtraCalculatorService.FormatRub(latestEntry.TotalPrice), latestEntry.Message);
                    _lblDashLatestMatch.Foreground = latestEntry.Kind == "Покупка" ? WpfTheme.Green : WpfTheme.Gold;
                }
            }
        }

        // =====================================================================
        // PAGE 4: ПРОВЕРКА КАДРА (Frame Check)
        // =====================================================================
        private Grid BuildFrameCheckPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Header
            var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            tLeft.Children.Add(new TextBlock { Text = "Проверка кадра", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            tLeft.Children.Add(new TextBlock { Text = "Проверить распознавание аукциона.", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, Margin = new Thickness(14, 5, 0, 0) });

            var tRight = new StackPanel { Orientation = Orientation.Horizontal };
            _btnCapture4s = new Button { Content = "Снять через 4 с", Height = 36, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            _btnCapture4s.Click += delegate { CaptureFrameAfter4SecAsync(); };
            var btnOpenImg = new Button { Content = "Открыть снимок", Height = 36, Padding = new Thickness(16, 0, 16, 0) };
            btnOpenImg.Style = (Style)Application.Current.Resources["BtnGold"];
            btnOpenImg.Click += delegate { OpenFrameImageFromFile(); };
            tRight.Children.Add(_btnCapture4s);
            tRight.Children.Add(btnOpenImg);

            Grid.SetColumn(tLeft, 0);
            Grid.SetColumn(tRight, 1);
            header.Children.Add(tLeft);
            header.Children.Add(tRight);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            // Split body
            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star), MinWidth = 350 });

            // Left preview card
            var prevGrid = new Grid();
            prevGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            prevGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            prevGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var pTop = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            pTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var pLeftHdr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            pLeftHdr.Children.Add(new TextBlock { Text = "Предпросмотр", Foreground = WpfTheme.TextPrimary, FontSize = 15, FontWeight = FontWeights.Bold });
            _lblFrameDimensions = new TextBlock { Text = "—", Foreground = WpfTheme.TextMuted, FontSize = 12, Margin = new Thickness(12, 2, 0, 0) };
            pLeftHdr.Children.Add(_lblFrameDimensions);

            var pZoomBar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnFZOut = new Button { Content = "−", Width = 28, Height = 28, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), FontSize = 13 };
            _lblFrameZoomPct = new TextBlock { Text = "100%", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, Width = 44, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var btnFZIn = new Button { Content = "+", Width = 28, Height = 28, Padding = new Thickness(0), Margin = new Thickness(4, 0, 4, 0), FontSize = 13 };
            var btnFZReset = new Button { Content = "Сброс", Height = 28, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(2, 0, 8, 0), FontSize = 11 };
            var btnFull = new Button { Content = "Весь экран", Height = 30, Padding = new Thickness(12, 0, 12, 0), FontSize = 12 };
            btnFull.Click += delegate { ShowFullImageDialog(); };

            pZoomBar.Children.Add(btnFZOut);
            pZoomBar.Children.Add(_lblFrameZoomPct);
            pZoomBar.Children.Add(btnFZIn);
            pZoomBar.Children.Add(btnFZReset);
            pZoomBar.Children.Add(btnFull);

            Grid.SetColumn(pLeftHdr, 0);
            Grid.SetColumn(pZoomBar, 1);
            pTop.Children.Add(pLeftHdr);
            pTop.Children.Add(pZoomBar);
            Grid.SetRow(pTop, 0);
            prevGrid.Children.Add(pTop);

            _imgFramePreview = new Image { Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_imgFramePreview, BitmapScalingMode.HighQuality);
            _frameScaleTr = new ScaleTransform(1.0, 1.0);
            _frameTransTr = new TranslateTransform(0.0, 0.0);
            var frameTg = new TransformGroup();
            frameTg.Children.Add(_frameScaleTr);
            frameTg.Children.Add(_frameTransTr);

            _frameZoomSurface = new Grid { Background = Brushes.Transparent, RenderTransform = frameTg };
            _frameZoomSurface.Children.Add(_imgFramePreview);

            _frameZoomViewport = new Border
            {
                Background = WpfTheme.BgInput,
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Cursor = Cursors.SizeAll,
                ToolTip = "Колёсико мыши — приблизить/отдалить, перетаскивание мышью — сдвинуть снимок",
                Child = _frameZoomSurface
            };
            AttachSimpleZoomPan(_frameZoomViewport, _frameZoomSurface, _frameScaleTr, _frameTransTr, _lblFrameZoomPct);
            btnFZOut.Click += delegate { AdjustZoomAtCenter(_frameZoomViewport, _frameScaleTr, _frameTransTr, _lblFrameZoomPct, 0.8, null); };
            btnFZIn.Click += delegate { AdjustZoomAtCenter(_frameZoomViewport, _frameScaleTr, _frameTransTr, _lblFrameZoomPct, 1.25, null); };
            btnFZReset.Click += delegate { ResetZoom(_frameScaleTr, _frameTransTr, _lblFrameZoomPct, null); };

            Grid.SetRow(_frameZoomViewport, 1);
            prevGrid.Children.Add(_frameZoomViewport);

            _lblFrameFooterInfo = new TextBlock
            {
                Text = "Страница —  •  Страниц на экране —  •  Откройте снимок или снимите кадр из игры",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                Margin = new Thickness(0, 10, 0, 0)
            };
            Grid.SetRow(_lblFrameFooterInfo, 2);
            prevGrid.Children.Add(_lblFrameFooterInfo);

            var leftCard = WpfTheme.CreateCard(prevGrid, 16, "#141821", "#222836");
            Grid.SetColumn(leftCard, 0);
            split.Children.Add(leftCard);

            // Right recognized lots card
            var lotsGrid = new Grid();
            lotsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // title + target rule
            lotsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // summary + headers
            lotsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // rows

            var rHdr = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            rHdr.Children.Add(new TextBlock { Text = "Распознанные лоты", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });

            _cmbFrameTargetItem = new ComboBox { Height = 32, Margin = new Thickness(0, 0, 0, 6) };
            _cmbFrameTargetItem.Items.Add("Первый включённый предмет из списка");
            foreach (XtraBuyItem it in _items) _cmbFrameTargetItem.Items.Add(it);
            _cmbFrameTargetItem.SelectedIndex = 0;
            _cmbFrameTargetItem.SelectionChanged += delegate { ReevaluateCurrentFrame(); };
            rHdr.Children.Add(_cmbFrameTargetItem);

            _lblFrameSummary = new TextBlock { Text = "Найдено лотов 0  •  Подходят 0", Foreground = WpfTheme.TextSecondary, FontSize = 12 };
            rHdr.Children.Add(_lblFrameSummary);
            Grid.SetRow(rHdr, 0);
            lotsGrid.Children.Add(rHdr);

            var lColHdr = new Grid();
            lColHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            lColHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            lColHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lColHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            AddHeaderLabel(lColHdr, 0, "№", HorizontalAlignment.Left);
            AddHeaderLabel(lColHdr, 1, "Шт.", HorizontalAlignment.Right);
            AddHeaderLabel(lColHdr, 2, "Сумма", HorizontalAlignment.Right);
            AddHeaderLabel(lColHdr, 3, "За штуку", HorizontalAlignment.Right);
            var lHdrBd = new Border { BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(6, 4, 6, 8), Child = lColHdr };
            Grid.SetRow(lHdrBd, 1);
            lotsGrid.Children.Add(lHdrBd);

            _frameLotsPanel = new StackPanel();
            var lSv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _frameLotsPanel };
            Grid.SetRow(lSv, 2);
            lotsGrid.Children.Add(lSv);

            var rightCard = WpfTheme.CreateCard(lotsGrid, 16, "#141821", "#222836");
            Grid.SetColumn(rightCard, 2);
            split.Children.Add(rightCard);

            Grid.SetRow(split, 1);
            page.Children.Add(split);
            return page;
        }

        private void OpenFrameImageFromFile()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Скриншоты (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
                Title = "Открыть снимок экрана аукциона"
            };
            if (dlg.ShowDialog(_owner) != true) return;
            try
            {
                if (_lastFrameBmp != null) { _lastFrameBmp.Dispose(); _lastFrameBmp = null; }
                _lastFrameBmp = new System.Drawing.Bitmap(dlg.FileName);
                ProcessLoadedFrame();
                RefreshCalibrationCanvas();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки изображения: " + ex.Message, "Xtra Auction");
            }
        }

        private async void CaptureFrameAfter4SecAsync()
        {
            _btnCapture4s.IsEnabled = false;
            WindowState prevState = _owner != null ? _owner.WindowState : WindowState.Normal;
            for (int sec = 4; sec >= 1; sec--)
            {
                _btnCapture4s.Content = string.Format("Снятие через {0} с...", sec);
                if (sec == 2 && _owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(1000);
            }
            try
            {
                System.Media.SystemSounds.Beep.Play();
                if (_lastFrameBmp != null) { _lastFrameBmp.Dispose(); _lastFrameBmp = null; }
                _lastFrameBmp = XtraVisionEngine.CapturePrimaryScreenBitmap();
                ProcessLoadedFrame();
                RefreshCalibrationCanvas();
            }
            finally
            {
                if (_owner != null)
                {
                    _owner.WindowState = prevState == WindowState.Minimized ? WindowState.Normal : prevState;
                    _owner.Activate();
                }
                _btnCapture4s.Content = "Снять через 4 с";
                _btnCapture4s.IsEnabled = true;
            }
        }

        private XtraBuyItem GetSelectedFrameRule()
        {
            var explicitItem = _cmbFrameTargetItem != null ? _cmbFrameTargetItem.SelectedItem as XtraBuyItem : null;
            if (explicitItem != null) return explicitItem;
            foreach (XtraBuyItem it in _items)
                if (it.Enabled) return it;
            return _items.Count > 0 ? _items[0] : null;
        }

        private void ProcessLoadedFrame()
        {
            if (_lastFrameBmp == null) return;
            XtraBuyItem rule = GetSelectedFrameRule();
            _lastFrameRes = XtraVisionEngine.RecognizeAuctionFrame(_lastFrameBmp, _settings.Calibration, rule, _settings);
            RenderAndBindFrameResult();
        }

        private void ReevaluateCurrentFrame()
        {
            if (_lastFrameBmp == null || _lastFrameRes == null) return;
            XtraBuyItem rule = GetSelectedFrameRule();
            _lastFrameRes.MatchCount = 0;
            foreach (RecognizedLot l in _lastFrameRes.Lots)
            {
                XtraVisionEngine.EvaluateLotMatch(l, rule, _settings);
                if (l.IsMatch) _lastFrameRes.MatchCount++;
            }
            RenderAndBindFrameResult();
        }

        private void RenderAndBindFrameResult()
        {
            if (_lastFrameBmp == null || _lastFrameRes == null) return;
            _lastAnnotatedSource = XtraVisionEngine.RenderAnnotatedPreview(_lastFrameBmp, _lastFrameRes);
            _imgFramePreview.Source = _lastAnnotatedSource;
            _lblFrameDimensions.Text = string.Format("{0} × {1}", _lastFrameRes.ImageWidth, _lastFrameRes.ImageHeight);
            _lblFrameFooterInfo.Text = string.Format("Страница {0}  •  Страниц на экране {1}  •  {2}",
                _lastFrameRes.CurrentPage, _lastFrameRes.VisiblePages, _lastFrameRes.SortingLabel);
            _lblFrameSummary.Text = string.Format("Найдено лотов {0}  •  Подходят {1}",
                _lastFrameRes.Lots.Count, _lastFrameRes.MatchCount);

            _frameLotsPanel.Children.Clear();
            foreach (RecognizedLot l in _lastFrameRes.Lots)
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var numBadge = new Border
                {
                    Width = 22, Height = 22, CornerRadius = new CornerRadius(5),
                    Background = l.IsMatch ? WpfTheme.Green : FreezeBrush("#242B3A"),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock { Text = l.Number.ToString(CultureInfo.InvariantCulture), Foreground = l.IsMatch ? FreezeBrush("#11141B") : WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                row.Children.Add(numBadge);

                var qty = new TextBlock { Text = l.Quantity.ToString(CultureInfo.InvariantCulture) + " шт.", Foreground = WpfTheme.TextSecondary, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                var sum = new TextBlock { Text = XtraCalculatorService.FormatRub(l.BuyoutPrice), Foreground = WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                var unit = new TextBlock { Text = XtraCalculatorService.FormatRub((long)Math.Round(l.UnitPrice)), Foreground = l.IsMatch ? WpfTheme.Green : WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

                Grid.SetColumn(qty, 1);
                Grid.SetColumn(sum, 2);
                Grid.SetColumn(unit, 3);
                row.Children.Add(qty);
                row.Children.Add(sum);
                row.Children.Add(unit);

                _frameLotsPanel.Children.Add(new Border
                {
                    Background = l.IsMatch ? FreezeBrush("#152921") : Brushes.Transparent,
                    BorderBrush = FreezeBrush("#1D2330"),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(6, 8, 6, 8),
                    Child = row
                });
            }
        }

        private void ShowFullImageDialog()
        {
            if (_lastAnnotatedSource == null) return;
            var w = new Window
            {
                Title = "Полноэкранный предпросмотр — Xtra Auction",
                Owner = _owner,
                WindowState = WindowState.Maximized,
                WindowStyle = WindowStyle.None,
                Background = FreezeBrush("#090B10")
            };
            var st = new ScaleTransform(1.0, 1.0);
            var tt = new TranslateTransform(0.0, 0.0);
            var tg = new TransformGroup();
            tg.Children.Add(st);
            tg.Children.Add(tt);
            var img = new Image { Source = _lastAnnotatedSource, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            var surf = new Grid { Background = Brushes.Transparent, RenderTransform = tg };
            surf.Children.Add(img);
            var lblHint = new TextBlock
            {
                Text = "Колёсико — зум (100%)  •  ЛКМ перетащить — сдвиг  •  ПКМ или Esc — закрыть",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 12.5,
                Background = FreezeBrush("#CC11141B"),
                Padding = new Thickness(12, 6, 12, 6),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 14, 0, 0),
                IsHitTestVisible = false
            };
            var root = new Grid { ClipToBounds = true, Background = FreezeBrush("#090B10") };
            root.Children.Add(surf);
            root.Children.Add(lblHint);
            AttachSimpleZoomPan(root, surf, st, tt, null);
            w.Content = root;
            w.MouseRightButtonDown += delegate { w.Close(); };
            w.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) w.Close(); };
            w.ShowDialog();
        }

        // =====================================================================
        // PAGE 5: КАЛИБРОВКА (Interactive Visual Calibrator + Zoom/Pan + Guide)
        // =====================================================================
        private Grid BuildCalibrationPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hLeft.Children.Add(new TextBlock { Text = "Калибровка", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            _lblCalStatus = new TextBlock { Text = "Колёсико — зум • ПКМ — сдвиг • ЛКМ — поставить точку", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(12, 4, 0, 0) };
            hLeft.Children.Add(_lblCalStatus);

            var hRight = new StackPanel { Orientation = Orientation.Horizontal };
            var btnCheat = new Button { Content = "? Что выделять", Height = 34, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnCheat.Click += delegate { ShowCalibrationCheatSheetDialog(); };

            _btnCalCapture3s = new Button { Content = "Снять кадр (3 с)", Height = 34, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            _btnCalCapture3s.Click += delegate { CaptureCalibrationFrame3sAsync(); };

            var btnOpenCalImg = new Button { Content = "Открыть снимок", Height = 34, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnOpenCalImg.Click += delegate { OpenFrameImageFromFile(); };

            var btnAutoCal = new Button { Content = "Авто-калибровка", Height = 34, Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnAutoCal.Style = (Style)Application.Current.Resources["BtnAmber"];
            btnAutoCal.Click += delegate { RunAutoCalibrateFromLoadedOrCaptureAsync(); };

            var btnReset = new Button { Content = "Сброс 16:9", Height = 34, Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 12 };
            btnReset.Click += delegate
            {
                _settings.Calibration.ResetDefaults();
                XtraStorage.SaveSettings(_settings);
                BindCalibrationUi();
                _lblCalStatus.Text = "Калибровка сброшена к стандарту 16:9.";
            };
            var btnSave = new Button { Content = "✓  Сохранить", Height = 34, Padding = new Thickness(14, 0, 14, 0), FontSize = 12 };
            btnSave.Style = (Style)Application.Current.Resources["BtnGold"];
            btnSave.Click += delegate
            {
                SaveCalibrationFromUi();
                _lblCalStatus.Text = "Калибровка сохранена.";
            };

            hRight.Children.Add(btnCheat);
            hRight.Children.Add(_btnCalCapture3s);
            hRight.Children.Add(btnOpenCalImg);
            hRight.Children.Add(btnAutoCal);
            hRight.Children.Add(btnReset);
            hRight.Children.Add(btnSave);

            Grid.SetColumn(hLeft, 0);
            Grid.SetColumn(hRight, 1);
            header.Children.Add(hLeft);
            header.Children.Add(hRight);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            // Split workspace: Left = Zoomable Interactive Visual Canvas, Right = Target List
            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.36, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star), MinWidth = 390 });

            // Left Visual Canvas Card
            var leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Active banner + zoom bar
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Instruction box
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Zoom canvas
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom controls hint

            var topCanvasHdr = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            topCanvasHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topCanvasHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblCalActiveBanner = new TextBlock
            {
                Text = "Активно: Область таблицы лотов (ROI)",
                Foreground = WpfTheme.Gold,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_lblCalActiveBanner, 0);
            topCanvasHdr.Children.Add(_lblCalActiveBanner);

            var calZoomBar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnCZOut = new Button { Content = "−", Width = 28, Height = 26, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), FontSize = 13 };
            _lblCalZoomPct = new TextBlock { Text = "100%", Foreground = WpfTheme.TextPrimary, FontSize = 11.5, FontWeight = FontWeights.Bold, Width = 44, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var btnCZIn = new Button { Content = "+", Width = 28, Height = 26, Padding = new Thickness(0), Margin = new Thickness(4, 0, 4, 0), FontSize = 13 };
            var btnCZ200 = new Button { Content = "200%", Height = 26, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(2, 0, 4, 0), FontSize = 11 };
            var btnCZFit = new Button { Content = "Вписать", Height = 26, Padding = new Thickness(8, 0, 8, 0), FontSize = 11 };
            calZoomBar.Children.Add(btnCZOut);
            calZoomBar.Children.Add(_lblCalZoomPct);
            calZoomBar.Children.Add(btnCZIn);
            calZoomBar.Children.Add(btnCZ200);
            calZoomBar.Children.Add(btnCZFit);
            Grid.SetColumn(calZoomBar, 1);
            topCanvasHdr.Children.Add(calZoomBar);
            Grid.SetRow(topCanvasHdr, 0);
            leftGrid.Children.Add(topCanvasHdr);

            _lblCalActiveGuide = new TextBlock
            {
                Text = GetCalGuideText("TableROI"),
                Foreground = WpfTheme.TextPrimary,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17
            };
            var guideBox = new Border
            {
                Background = FreezeBrush("#1C1A14"),
                BorderBrush = FreezeBrush("#52411D"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 8),
                Child = _lblCalActiveGuide
            };
            Grid.SetRow(guideBox, 1);
            leftGrid.Children.Add(guideBox);

            _calScaleTr = new ScaleTransform(1.0, 1.0);
            _calTransTr = new TranslateTransform(0.0, 0.0);
            var calTg = new TransformGroup();
            calTg.Children.Add(_calScaleTr);
            calTg.Children.Add(_calTransTr);

            _imgCalFrame = new Image { Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_imgCalFrame, BitmapScalingMode.HighQuality);
            _calOverlayCanvas = new Canvas { Background = Brushes.Transparent, Cursor = Cursors.Cross };
            _calOverlayCanvas.SizeChanged += delegate { RedrawCalibrationPins(); };
            _calOverlayCanvas.MouseLeftButtonDown += OnCalCanvasMouseDown;
            _calOverlayCanvas.MouseMove += OnCalCanvasMouseMove;
            _calOverlayCanvas.MouseLeftButtonUp += OnCalCanvasMouseUp;

            _calZoomSurface = new Grid { Background = Brushes.Transparent, RenderTransform = calTg };
            _calZoomSurface.Children.Add(_imgCalFrame);
            _calZoomSurface.Children.Add(_calOverlayCanvas);

            _lblCalCanvasHint = new TextBlock
            {
                Text = "Нажмите «Снять кадр (3 с)» (откройте аукцион в игре) или «Открыть снимок».\nКолёсико мыши приближает кадр до 600% — удобно целиться по мелким кнопкам.",
                Foreground = WpfTheme.TextMuted,
                FontSize = 12.5,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            var rootWrap = new Grid();
            rootWrap.Children.Add(_calZoomSurface);
            rootWrap.Children.Add(_lblCalCanvasHint);

            _calZoomViewport = new Border
            {
                Background = WpfTheme.BgInput,
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Child = rootWrap
            };
            AttachCalibrationZoomPan();
            btnCZOut.Click += delegate { AdjustZoomAtCenter(_calZoomViewport, _calScaleTr, _calTransTr, _lblCalZoomPct, 0.8, RedrawCalibrationPins); };
            btnCZIn.Click += delegate { AdjustZoomAtCenter(_calZoomViewport, _calScaleTr, _calTransTr, _lblCalZoomPct, 1.25, RedrawCalibrationPins); };
            btnCZ200.Click += delegate { SetFixedZoomAtCenter(_calZoomViewport, _calScaleTr, _calTransTr, _lblCalZoomPct, 2.0, RedrawCalibrationPins); };
            btnCZFit.Click += delegate { ResetZoom(_calScaleTr, _calTransTr, _lblCalZoomPct, RedrawCalibrationPins); };

            Grid.SetRow(_calZoomViewport, 2);
            leftGrid.Children.Add(_calZoomViewport);

            var legend = new TextBlock
            {
                Text = "Управление кадром: Колёсико — зум (до 600%)  |  Зажать ПКМ или СКМ — перемещение кадра  |  ЛКМ — поставить выбранную точку / рамку.",
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            };
            Grid.SetRow(legend, 3);
            leftGrid.Children.Add(legend);

            var leftCard = WpfTheme.CreateCard(leftGrid, 14, "#141821", "#222836");
            Grid.SetColumn(leftCard, 0);
            split.Children.Add(leftCard);

            // Right Controls Column
            var rightStack = new StackPanel();
            _calRowBorders.Clear();
            _calRowPxLabels.Clear();

            // ROI card
            _calTableX = CreateCalNumericBox(); _calTableY = CreateCalNumericBox();
            _calTableW = CreateCalNumericBox(); _calTableH = CreateCalNumericBox();
            _calDrawerOffsetY = CreateCalNumericBox();

            var roiTop = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            roiTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            roiTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            roiTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            roiTop.Children.Add(new TextBlock { Text = "0. Область таблицы лотов (ROI)", Foreground = WpfTheme.Green, FontSize = 13, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            _btnCalTestScroll = new Button
            {
                Content = string.Format("Тест ({0}×{1})", Math.Max(1, _settings.ScrollPositions), Math.Max(4, _settings.ScrollTicksPerStep)),
                Height = 26,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(0, 0, 6, 0),
                FontSize = 11,
                ToolTip = "Свернуть и выполнить все шаги прокрутки (Настройки: Прокруток × Тиков), чтобы проверить проход всей страницы 50 лотов"
            };
            _btnCalTestScroll.Click += async delegate
            {
                WindowState prev = _owner != null ? _owner.WindowState : WindowState.Normal;
                if (_owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(450);
                await Task.Run(delegate { XtraBotEngine.ScrollPageSequenceTest(_settings); });
                await Task.Delay(450);
                if (_owner != null)
                {
                    _owner.WindowState = prev == WindowState.Minimized ? WindowState.Normal : prev;
                    _owner.Activate();
                }
                if (_lblCalStatus != null)
                    _lblCalStatus.Text = string.Format("Тест скролла выполнен: {0} прокруток × {1} тиков.", Math.Max(1, _settings.ScrollPositions), Math.Max(4, _settings.ScrollTicksPerStep));
            };
            Grid.SetColumn(_btnCalTestScroll, 1);
            roiTop.Children.Add(_btnCalTestScroll);

            var btnPickRoi = new Button { Content = "Выделить рамкой", Height = 26, Padding = new Thickness(10, 0, 10, 0), FontSize = 11 };
            btnPickRoi.Click += delegate { SetActiveCalTarget("TableROI", "0. Область таблицы лотов (ROI)"); };
            Grid.SetColumn(btnPickRoi, 2);
            roiTop.Children.Add(btnPickRoi);

            _lblCalRoiPx = new TextBlock { Text = "", Foreground = WpfTheme.TextMuted, FontSize = 11, Margin = new Thickness(0, 0, 0, 6) };
            var roiBoxes = new Grid();
            for (int c = 0; c < 4; c++) roiBoxes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            AddCompactCalCell(roiBoxes, 0, "X", _calTableX);
            AddCompactCalCell(roiBoxes, 1, "Y", _calTableY);
            AddCompactCalCell(roiBoxes, 2, "W", _calTableW);
            AddCompactCalCell(roiBoxes, 3, "H", _calTableH);

            var roiWrap = new StackPanel();
            roiWrap.Children.Add(roiTop);
            roiWrap.Children.Add(_lblCalRoiPx);
            roiWrap.Children.Add(roiBoxes);

            var roiBorder = new Border { Background = FreezeBrush("#1C1A14"), BorderBrush = WpfTheme.Gold, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 10), Cursor = Cursors.Hand, Child = roiWrap };
            roiBorder.MouseLeftButtonDown += delegate { SetActiveCalTarget("TableROI", "0. Область таблицы лотов (ROI)"); };
            _calRowBorders["TableROI"] = roiBorder;
            rightStack.Children.Add(roiBorder);

            // 9 Point rows
            _calSearchX = CreateCalNumericBox(); _calSearchY = CreateCalNumericBox();
            _calSearchBtnX = CreateCalNumericBox(); _calSearchBtnY = CreateCalNumericBox();
            _calBuyFilterX = CreateCalNumericBox(); _calBuyFilterY = CreateCalNumericBox();
            _calSortX = CreateCalNumericBox(); _calSortY = CreateCalNumericBox();
            _calBuyBtnX = CreateCalNumericBox(); _calBuyBtnY = CreateCalNumericBox();
            _calBidInX = CreateCalNumericBox(); _calBidInY = CreateCalNumericBox();
            _calMakeBidX = CreateCalNumericBox(); _calMakeBidY = CreateCalNumericBox();
            _calOkX = CreateCalNumericBox(); _calOkY = CreateCalNumericBox();
            _calNextX = CreateCalNumericBox(); _calNextY = CreateCalNumericBox();

            rightStack.Children.Add(MakeCalPointRow("SearchInput", "#3B82F6", "1. Поле поиска", _calSearchX, _calSearchY));
            rightStack.Children.Add(MakeCalPointRow("SearchBtn", "#60A5FA", "2. Кнопка «Поиск»", _calSearchBtnX, _calSearchBtnY));
            rightStack.Children.Add(MakeCalPointRow("BuyoutFilter", "#A78BFA", "3. Фильтр «С выкупом»", _calBuyFilterX, _calBuyFilterY));
            rightStack.Children.Add(MakeCalPointRow("SortHeader", "#C084FC", "4. Сорт. «Цена выкупа»", _calSortX, _calSortY));
            rightStack.Children.Add(MakeCalPointRow("BuyoutBtn", "#2EB86C", "5. Кн. «Выкупить лот»", _calBuyBtnX, _calBuyBtnY));
            rightStack.Children.Add(MakeCalPointRow("BidInput", "#F2B632", "6. Поле суммы ставки", _calBidInX, _calBidInY));
            rightStack.Children.Add(MakeCalPointRow("MakeBidBtn", "#F59E0B", "7. Кн. «Сделать ставку»", _calMakeBidX, _calMakeBidY));
            rightStack.Children.Add(MakeCalPointRow("ConfirmOk", "#EF4444", "8. Кнопка «ОК»", _calOkX, _calOkY));
            rightStack.Children.Add(MakeCalPointRow("NextPage", "#9AA6BA", "9. След. страница (»)", _calNextX, _calNextY));

            var drawerRow = new Grid { Margin = new Thickness(4, 6, 4, 2) };
            drawerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            drawerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            drawerRow.Children.Add(new TextBlock { Text = "Отступ панели действий (DrawerOffsetY)", Foreground = WpfTheme.TextMuted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center });
            _calDrawerOffsetY.Height = 26;
            Grid.SetColumn(_calDrawerOffsetY, 1);
            drawerRow.Children.Add(_calDrawerOffsetY);
            rightStack.Children.Add(drawerRow);

            var svRight = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = rightStack };
            var rightCard = WpfTheme.CreateCard(svRight, 12, "#141821", "#222836");
            Grid.SetColumn(rightCard, 2);
            split.Children.Add(rightCard);

            Grid.SetRow(split, 1);
            page.Children.Add(split);
            return page;
        }

        private static string GetCalGuideText(string key)
        {
            if (key == "TableROI")
                return "Зажмите ЛКМ и растяните зелёную рамку ровно по таблице лотов: сверху от шапки «Предмет / Время • Цена выкупа», снизу до конца последнего лота (над цифрами страниц «1 2 3 ...»).";
            if (key == "SearchInput")
                return "Кликните по пустому текстовому полю ввода названия предмета (справа от «Редкость», слева от кнопки «Поиск»).";
            if (key == "SearchBtn")
                return "Кликните точно по центру кнопки «Поиск» справа от строки ввода.";
            if (key == "BuyoutFilter")
                return "Кликните по фильтру/галочке лотов с выкупом (если опция «Включать С выкупом» выключена в Настройках — этот шаг не обязателен).";
            if (key == "SortHeader")
                return "Кликните по заголовку столбца «Цена выкупа ▼» в шапке таблицы, чтобы сортировать лоты от самых дешёвых.";
            if (key == "BuyoutBtn")
                return "Перед снятием кадра кликните в игре по 1-му лоту, чтобы открылась нижняя панель. Укажите кнопку «Выкупить лот» внутри этой панели.";
            if (key == "BidInput")
                return "В открытой панели выбранного лота укажите поле ввода цифр «0» слева от кнопки «Сделать ставку».";
            if (key == "MakeBidBtn")
                return "В открытой панели выбранного лота кликните по кнопке «Сделать ставку».";
            if (key == "ConfirmOk")
                return "Укажите место, где в центре экрана появляется кнопка «ОК» подтверждения покупки (по умолчанию центр 0.500, 0.534).";
            if (key == "NextPage")
                return "Кликните по стрелке перехода на следующую страницу («›» или «»» справа от номеров страниц в самом низу таблицы).";
            return "Выберите элемент справа и кликните по нему на снимке.";
        }

        private void ShowCalibrationCheatSheetDialog()
        {
            var dlg = CreateModalWindow("Схема разметки аукциона STALCRAFT", 760, 560);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "ЧТО И ГДЕ ВЫДЕЛЯТЬ НА ЭКРАНЕ АУКЦИОНА", Foreground = WpfTheme.Gold, FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });

            // Visual schematic mockup of STALCRAFT Auction table
            var mockOuter = new Border { Background = FreezeBrush("#12151C"), BorderBrush = FreezeBrush("#343C4F"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 12) };
            var mockStack = new StackPanel();

            // Search bar row
            var sr = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            sr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            sr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            sr.Children.Add(new Border { Background = FreezeBrush("#1F1B2E"), BorderBrush = FreezeBrush("#A78BFA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 8, 0), Child = new TextBlock { Text = "3. Фильтр / Редкость", Foreground = FreezeBrush("#C4B5FD"), FontSize = 11 } });
            var sbIn = new Border { Background = FreezeBrush("#121E33"), BorderBrush = FreezeBrush("#3B82F6"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 8, 0), Child = new TextBlock { Text = "1. Поле поиска (название предмета)", Foreground = FreezeBrush("#93C5FD"), FontSize = 11 } };
            Grid.SetColumn(sbIn, 1);
            sr.Children.Add(sbIn);
            var sbBt = new Border { Background = FreezeBrush("#1E3A5F"), BorderBrush = FreezeBrush("#60A5FA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Child = new TextBlock { Text = "2. Поиск", Foreground = FreezeBrush("#93C5FD"), FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center } };
            Grid.SetColumn(sbBt, 2);
            sr.Children.Add(sbBt);
            mockStack.Children.Add(sr);

            // Green ROI Box representing TableROI
            var roiMock = new Border { Background = FreezeBrush("#112119"), BorderBrush = WpfTheme.Green, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6), Padding = new Thickness(10) };
            var roiInner = new StackPanel();
            var hdrRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            hdrRow.Children.Add(new TextBlock { Text = "0. ОБЛАСТЬ ТАБЛИЦЫ (зелёная рамка): Предмет / Время", Foreground = WpfTheme.Green, FontSize = 11.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            var sortB = new Border { Background = FreezeBrush("#261B38"), BorderBrush = FreezeBrush("#C084FC"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 3, 8, 3), Child = new TextBlock { Text = "4. Цена выкупа ▼", Foreground = FreezeBrush("#E9D5FF"), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center } };
            Grid.SetColumn(sortB, 1);
            hdrRow.Children.Add(sortB);
            roiInner.Children.Add(hdrRow);

            roiInner.Children.Add(new Border { Background = FreezeBrush("#1A202C"), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 0, 4), Child = new TextBlock { Text = "Лот #1: Продвинутые запчасти   |   Осталось 12ч   |   50 000 рублей   (нажать чтобы открыть панель ▼)", Foreground = WpfTheme.TextSecondary, FontSize = 11 } });

            // Expanded drawer bar
            var drw = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            drw.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            drw.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            drw.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            drw.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            drw.Children.Add(new Border { Background = FreezeBrush("#1D2330"), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 6, 0), Child = new TextBlock { Text = "Ник скрыт", Foreground = WpfTheme.TextMuted, FontSize = 10.5 } });
            var bIn = new Border { Background = FreezeBrush("#292011"), BorderBrush = WpfTheme.Gold, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 6, 0), Child = new TextBlock { Text = "6. Поле ставки [ 0 ]", Foreground = WpfTheme.Gold, FontSize = 10.5 } };
            Grid.SetColumn(bIn, 1); drw.Children.Add(bIn);
            var bMk = new Border { Background = FreezeBrush("#2E200E"), BorderBrush = FreezeBrush("#F59E0B"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 6, 0), Child = new TextBlock { Text = "7. Сделать ставку", Foreground = FreezeBrush("#FCD34D"), FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center } };
            Grid.SetColumn(bMk, 2); drw.Children.Add(bMk);
            var bBy = new Border { Background = FreezeBrush("#153224"), BorderBrush = WpfTheme.Green, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 4, 6, 4), Child = new TextBlock { Text = "5. Выкупить лот", Foreground = WpfTheme.Green, FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center } };
            Grid.SetColumn(bBy, 3); drw.Children.Add(bBy);
            roiInner.Children.Add(drw);

            roiInner.Children.Add(new Border { Background = FreezeBrush("#1A202C"), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Child = new TextBlock { Text = "Лот #2..#8: ... остальные строки лотов внутри зелёной рамки ...", Foreground = WpfTheme.TextMuted, FontSize = 11 } });
            roiMock.Child = roiInner;
            mockStack.Children.Add(roiMock);

            // Pagination footer
            var pag = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            pag.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pag.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pag.Children.Add(new TextBlock { Text = "8. Кнопка «ОК» — появляется по центру экрана после нажатия «Выкупить лот»", Foreground = FreezeBrush("#FCA5A5"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center });
            var pgBtn = new Border { Background = FreezeBrush("#1E2533"), BorderBrush = FreezeBrush("#9AA6BA"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 4, 8, 4), Child = new TextBlock { Text = "◀ 1 2 3 ... 13   9. [ » ]", Foreground = WpfTheme.TextPrimary, FontSize = 11 } };
            Grid.SetColumn(pgBtn, 1);
            pag.Children.Add(pgBtn);
            mockStack.Children.Add(pag);

            mockOuter.Child = mockStack;
            st.Children.Add(mockOuter);

            st.Children.Add(new TextBlock
            {
                Text = "Совет: В 90% случаев достаточно нажать «Снять кадр (3 с)» при открытом аукционе, а затем «Авто-калибровка». Если нужно подправить мелкую кнопку — приблизьте снимок колёсиком мыши и кликните по нужному месту.",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var btnClose = new Button { Content = "Понятно", Height = 34, Padding = new Thickness(20, 0, 20, 0), HorizontalAlignment = HorizontalAlignment.Right };
            btnClose.Style = (Style)Application.Current.Resources["BtnGold"];
            btnClose.Click += delegate { dlg.Close(); };
            st.Children.Add(btnClose);
            ((Border)dlg.Content).Child = st;
            dlg.ShowDialog();
        }

        private TextBox CreateCalNumericBox()
        {
            var tb = new TextBox { Height = 28, FontSize = 11.5, Padding = new Thickness(4, 0, 4, 0), TextAlignment = TextAlignment.Center };
            tb.TextChanged += delegate
            {
                if (_calUpdatingText) return;
                SaveCalibrationFromUi(false);
                RedrawCalibrationPins();
            };
            return tb;
        }

        private static void AddCompactCalCell(Grid g, int col, string label, TextBox box)
        {
            var sp = new StackPanel { Margin = new Thickness(col > 0 ? 6 : 0, 0, 0, 0) };
            sp.Children.Add(new TextBlock { Text = label, Foreground = WpfTheme.TextMuted, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(box);
            Grid.SetColumn(sp, col);
            g.Children.Add(sp);
        }

        private Border MakeCalPointRow(string key, string dotHex, string caption, TextBox tx, TextBox ty)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });

            var dot = new Ellipse { Width = 8, Height = 8, Fill = FreezeBrush(dotHex), VerticalAlignment = VerticalAlignment.Center };
            g.Children.Add(dot);

            var lblStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            lblStack.Children.Add(new TextBlock { Text = caption, Foreground = WpfTheme.TextPrimary, FontSize = 12, FontWeight = FontWeights.SemiBold });
            var pxLbl = new TextBlock { Text = "0 × 0 px", Foreground = WpfTheme.TextMuted, FontSize = 10.5 };
            lblStack.Children.Add(pxLbl);
            _calRowPxLabels[key] = pxLbl;
            Grid.SetColumn(lblStack, 1);
            g.Children.Add(lblStack);

            Grid.SetColumn(tx, 2);
            Grid.SetColumn(ty, 4);
            g.Children.Add(tx);
            g.Children.Add(ty);

            var btnPin = new Button { Content = "🎯", Height = 26, Padding = new Thickness(0), FontSize = 11, ToolTip = "Указать кликом на скриншоте слева" };
            btnPin.Click += delegate { SetActiveCalTarget(key, caption); };
            Grid.SetColumn(btnPin, 6);
            g.Children.Add(btnPin);

            var btnCap = new Button { Content = "3с", Height = 26, Padding = new Thickness(0), FontSize = 11, ToolTip = "Свернуть окно на 3с и захватить позицию курсора в игре" };
            btnCap.Click += async delegate
            {
                SetActiveCalTarget(key, caption);
                WindowState prev = _owner != null ? _owner.WindowState : WindowState.Normal;
                if (_owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(3000);
                NativeMethods.POINT pt;
                NativeMethods.GetCursorPos(out pt);
                System.Media.SystemSounds.Beep.Play();
                var scr = GetTargetScreenBounds(pt.X, pt.Y);
                double nx = Math.Max(0.0, Math.Min(1.0, (double)(pt.X - scr.Left) / Math.Max(1, scr.Width)));
                double ny = Math.Max(0.0, Math.Min(1.0, (double)(pt.Y - scr.Top) / Math.Max(1, scr.Height)));
                _calUpdatingText = true;
                tx.Text = nx.ToString("0.000", CultureInfo.InvariantCulture);
                ty.Text = ny.ToString("0.000", CultureInfo.InvariantCulture);
                _calUpdatingText = false;
                SaveCalibrationFromUi(true);
                if (_owner != null)
                {
                    _owner.WindowState = prev == WindowState.Minimized ? WindowState.Normal : prev;
                    _owner.Activate();
                }
                _lblCalStatus.Text = string.Format("{0}: захвачено ({1}, {2} px)", caption, pt.X, pt.Y);
            };
            Grid.SetColumn(btnCap, 8);
            g.Children.Add(btnCap);

            var btnTest = new Button { Content = "Тест", Height = 26, Padding = new Thickness(0), FontSize = 10.5, ToolTip = "Свернуть на 1.2с и навести курсор в игре для проверки" };
            btnTest.Click += async delegate
            {
                var scr = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                int px = scr.Left + (int)Math.Round(ParseDoubleSafe(tx.Text, 0.5) * scr.Width);
                int py = scr.Top + (int)Math.Round(ParseDoubleSafe(ty.Text, 0.5) * scr.Height);
                WindowState prev = _owner != null ? _owner.WindowState : WindowState.Normal;
                if (_owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(250);
                NativeMethods.SetCursorPos(px, py);
                await Task.Delay(1200);
                if (_owner != null)
                {
                    _owner.WindowState = prev == WindowState.Minimized ? WindowState.Normal : prev;
                    _owner.Activate();
                }
            };
            Grid.SetColumn(btnTest, 10);
            g.Children.Add(btnTest);

            var bd = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = FreezeBrush("#202736"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 5),
                Cursor = Cursors.Hand,
                Child = g
            };
            bd.MouseLeftButtonDown += delegate { SetActiveCalTarget(key, caption); };
            _calRowBorders[key] = bd;
            return bd;
        }

        private void SetActiveCalTarget(string key, string caption)
        {
            _calActiveTargetKey = key;
            if (_lblCalActiveBanner != null) _lblCalActiveBanner.Text = "Активно: " + caption;
            if (_lblCalActiveGuide != null) _lblCalActiveGuide.Text = GetCalGuideText(key);
            foreach (KeyValuePair<string, Border> kv in _calRowBorders)
            {
                bool active = kv.Key == key;
                kv.Value.BorderBrush = active ? WpfTheme.Gold : (kv.Key == "TableROI" ? FreezeBrush("#2A4D3B") : FreezeBrush("#202736"));
                kv.Value.Background = active ? FreezeBrush("#211C13") : Brushes.Transparent;
            }
        }

        private async void CaptureCalibrationFrame3sAsync()
        {
            _btnCalCapture3s.IsEnabled = false;
            WindowState prev = _owner != null ? _owner.WindowState : WindowState.Normal;
            for (int sec = 3; sec >= 1; sec--)
            {
                _btnCalCapture3s.Content = string.Format("Через {0} с...", sec);
                if (sec == 2 && _owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(1000);
            }
            try
            {
                System.Media.SystemSounds.Beep.Play();
                if (_lastFrameBmp != null) { _lastFrameBmp.Dispose(); _lastFrameBmp = null; }
                _lastFrameBmp = XtraVisionEngine.CapturePrimaryScreenBitmap();
                ProcessLoadedFrame();
                RefreshCalibrationCanvas();
                _lblCalStatus.Text = string.Format("Кадр снят ({0}×{1}). Кликните Авто-калибровка или точки вручную.", _lastFrameBmp.Width, _lastFrameBmp.Height);
            }
            finally
            {
                if (_owner != null)
                {
                    _owner.WindowState = prev == WindowState.Minimized ? WindowState.Normal : prev;
                    _owner.Activate();
                }
                _btnCalCapture3s.Content = "Снять кадр (3 с)";
                _btnCalCapture3s.IsEnabled = true;
            }
        }

        private async void RunAutoCalibrateFromLoadedOrCaptureAsync()
        {
            if (_lastFrameBmp == null)
            {
                WindowState prev = _owner != null ? _owner.WindowState : WindowState.Normal;
                if (_owner != null) _owner.WindowState = WindowState.Minimized;
                await Task.Delay(2500);
                System.Media.SystemSounds.Beep.Play();
                _lastFrameBmp = XtraVisionEngine.CapturePrimaryScreenBitmap();
                if (_owner != null)
                {
                    _owner.WindowState = prev == WindowState.Minimized ? WindowState.Normal : prev;
                    _owner.Activate();
                }
            }
            if (_lastFrameBmp == null) return;
            XtraVisionEngine.AutoCalibrateReport rep = XtraVisionEngine.AutoCalibrateFromFrame(_lastFrameBmp, _settings.Calibration);
            XtraStorage.SaveSettings(_settings);
            BindCalibrationUi();
            ProcessLoadedFrame();
            RefreshCalibrationCanvas();
            if (_lblCalStatus != null) _lblCalStatus.Text = rep.Summary;
        }

        private void RefreshCalibrationCanvas()
        {
            if (_imgCalFrame == null) return;
            if (_lastFrameBmp != null)
            {
                _imgCalFrame.Source = XtraVisionEngine.ToBitmapSource(_lastFrameBmp);
                if (_lblCalCanvasHint != null) _lblCalCanvasHint.Visibility = Visibility.Collapsed;
            }
            RedrawCalibrationPins();
        }

        private Rect GetCalImageContentRect()
        {
            if (_calOverlayCanvas == null) return new Rect(0, 0, 1, 1);
            double cw = _calOverlayCanvas.ActualWidth;
            double ch = _calOverlayCanvas.ActualHeight;
            if (cw <= 10 || ch <= 10) return new Rect(0, 0, 1, 1);

            double imgW = _lastFrameBmp != null ? _lastFrameBmp.Width : 1920.0;
            double imgH = _lastFrameBmp != null ? _lastFrameBmp.Height : 1080.0;
            double scale = Math.Min(cw / imgW, ch / imgH);
            double rw = imgW * scale;
            double rh = imgH * scale;
            return new Rect((cw - rw) * 0.5, (ch - rh) * 0.5, rw, rh);
        }

        private void RedrawCalibrationPins()
        {
            if (_calOverlayCanvas == null) return;
            _calOverlayCanvas.Children.Clear();
            Rect r = GetCalImageContentRect();
            if (r.Width < 20 || r.Height < 20) return;

            double zoom = _calScaleTr != null ? Math.Max(1.0, _calScaleTr.ScaleX) : 1.0;
            double inv = 1.0 / zoom;

            XtraCalibration c = _settings.Calibration;
            int scrW = _lastFrameBmp != null ? _lastFrameBmp.Width : System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
            int scrH = _lastFrameBmp != null ? _lastFrameBmp.Height : System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;

            if (_lblCalRoiPx != null)
                _lblCalRoiPx.Text = string.Format("ROI: ({0}, {1}) • {2}×{3} px",
                    (int)Math.Round(c.TableX * scrW), (int)Math.Round(c.TableY * scrH),
                    (int)Math.Round(c.TableW * scrW), (int)Math.Round(c.TableH * scrH));

            double rx = r.Left + c.TableX * r.Width;
            double ry = r.Top + c.TableY * r.Height;

            // Draw Table ROI Rectangle (scales line width neatly with zoom)
            var roiRect = new System.Windows.Shapes.Rectangle
            {
                Width = Math.Max(4, c.TableW * r.Width),
                Height = Math.Max(4, c.TableH * r.Height),
                Stroke = WpfTheme.Green,
                StrokeThickness = Math.Max(0.5, 2.0 * inv),
                StrokeDashArray = new DoubleCollection(new[] { 5.0, 3.0 }),
                Fill = new SolidColorBrush(Color.FromArgb(24, 46, 184, 108))
            };
            Canvas.SetLeft(roiRect, rx);
            Canvas.SetTop(roiRect, ry);
            _calOverlayCanvas.Children.Add(roiRect);

            var roiTag = new Border
            {
                Background = WpfTheme.Green,
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(6, 2, 6, 2),
                RenderTransform = new ScaleTransform(inv, inv),
                IsHitTestVisible = false,
                Child = new TextBlock { Text = "Таблица лотов (ROI)", Foreground = FreezeBrush("#11141B"), FontSize = 10, FontWeight = FontWeights.Bold }
            };
            Canvas.SetLeft(roiTag, rx);
            Canvas.SetTop(roiTag, Math.Max(0, ry - 18 * inv));
            _calOverlayCanvas.Children.Add(roiTag);

            // Draw vertical column guides inside TableROI for dynamic-Y drawer buttons (BuyoutBtnX, MakeBidBtnX, BidInputX)
            DrawVerticalColumnGuide(r, inv, c.TableY, c.TableH, c.BuyoutBtnX, "#2EB86C");
            DrawVerticalColumnGuide(r, inv, c.TableY, c.TableH, c.BidInputX, "#F2B632");
            DrawVerticalColumnGuide(r, inv, c.TableY, c.TableH, c.MakeBidBtnX, "#F59E0B");

            DrawCalPin(r, scrW, scrH, inv, "SearchInput", "1", "Поиск", "#3B82F6", c.SearchInputX, c.SearchInputY);
            DrawCalPin(r, scrW, scrH, inv, "SearchBtn", "2", "Кн.Поиск", "#60A5FA", c.SearchBtnX, c.SearchBtnY);
            DrawCalPin(r, scrW, scrH, inv, "BuyoutFilter", "3", "Фильтр", "#A78BFA", c.BuyoutFilterX, c.BuyoutFilterY);
            DrawCalPin(r, scrW, scrH, inv, "SortHeader", "4", "Сорт.", "#C084FC", c.BuyoutSortHeaderX, c.BuyoutSortHeaderY);
            DrawCalPin(r, scrW, scrH, inv, "BuyoutBtn", "5", "Выкуп (X)", "#2EB86C", c.BuyoutBtnX, c.BuyoutBtnY);
            DrawCalPin(r, scrW, scrH, inv, "BidInput", "6", "Поле ст. (X)", "#F2B632", c.BidInputX, c.BidInputY);
            DrawCalPin(r, scrW, scrH, inv, "MakeBidBtn", "7", "Ставка (X)", "#F59E0B", c.MakeBidBtnX, c.MakeBidBtnY);
            DrawCalPin(r, scrW, scrH, inv, "ConfirmOk", "8", "ОК", "#EF4444", c.ConfirmOkX, c.ConfirmOkY);
            DrawCalPin(r, scrW, scrH, inv, "NextPage", "9", "След.", "#9AA6BA", c.NextPageBtnX, c.NextPageBtnY);
        }

        private void DrawVerticalColumnGuide(Rect r, double inv, double tY, double tH, double colX, string hex)
        {
            double px = r.Left + colX * r.Width;
            double y1 = r.Top + tY * r.Height;
            double y2 = y1 + tH * r.Height;
            var line = new System.Windows.Shapes.Line
            {
                X1 = px, Y1 = y1, X2 = px, Y2 = y2,
                Stroke = FreezeBrush(hex),
                StrokeThickness = Math.Max(0.5, 1.2 * inv),
                Opacity = 0.55,
                StrokeDashArray = new DoubleCollection(new[] { 4.0, 4.0 }),
                IsHitTestVisible = false
            };
            _calOverlayCanvas.Children.Add(line);
        }

        private void DrawCalPin(Rect r, int scrW, int scrH, double inv, string key, string num, string shortTag, string hex, double nx, double ny)
        {
            TextBlock pxLbl;
            if (_calRowPxLabels.TryGetValue(key, out pxLbl))
                pxLbl.Text = string.Format("{0} × {1} px", (int)Math.Round(nx * scrW), (int)Math.Round(ny * scrH));

            double cx = r.Left + nx * r.Width;
            double cy = r.Top + ny * r.Height;
            Brush br = FreezeBrush(hex);

            var pinStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                RenderTransform = new ScaleTransform(inv, inv),
                IsHitTestVisible = false
            };

            var dot = new Border
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadius(8),
                Background = br,
                BorderBrush = FreezeBrush("#11141B"),
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock { Text = num, Foreground = FreezeBrush("#11141B"), FontSize = 9.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var lblTag = new Border
            {
                Background = FreezeBrush("#D911141B"),
                BorderBrush = br,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(3, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = shortTag, Foreground = WpfTheme.TextPrimary, FontSize = 9.5, FontWeight = FontWeights.SemiBold }
            };
            pinStack.Children.Add(dot);
            pinStack.Children.Add(lblTag);

            Canvas.SetLeft(pinStack, cx - 8 * inv);
            Canvas.SetTop(pinStack, cy - 8 * inv);
            _calOverlayCanvas.Children.Add(pinStack);
        }

        private void AttachCalibrationZoomPan()
        {
            _calZoomViewport.MouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                e.Handled = true;
                Point pView = e.GetPosition(_calZoomViewport);
                double factor = e.Delta > 0 ? 1.25 : 0.8;
                ApplyZoomAtPoint(_calScaleTr, _calTransTr, _lblCalZoomPct, pView, factor, RedrawCalibrationPins);
            };

            MouseButtonEventHandler startPan = delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton == MouseButton.Right || e.ChangedButton == MouseButton.Middle)
                {
                    _calPanning = true;
                    _calPanStartView = e.GetPosition(_calZoomViewport);
                    _calZoomViewport.CaptureMouse();
                    _calZoomViewport.Cursor = Cursors.ScrollAll;
                    e.Handled = true;
                }
            };
            MouseEventHandler movePan = delegate(object s, MouseEventArgs e)
            {
                if (!_calPanning) return;
                Point cur = e.GetPosition(_calZoomViewport);
                _calTransTr.X += cur.X - _calPanStartView.X;
                _calTransTr.Y += cur.Y - _calPanStartView.Y;
                _calPanStartView = cur;
                ClampPan(_calZoomViewport, _calScaleTr, _calTransTr);
            };
            MouseButtonEventHandler endPan = delegate(object s, MouseButtonEventArgs e)
            {
                if (!_calPanning) return;
                _calPanning = false;
                _calZoomViewport.ReleaseMouseCapture();
                _calZoomViewport.Cursor = Cursors.Arrow;
            };

            _calZoomViewport.MouseDown += startPan;
            _calZoomViewport.MouseMove += movePan;
            _calZoomViewport.MouseUp += endPan;
        }

        private static void AttachSimpleZoomPan(FrameworkElement viewport, FrameworkElement surface, ScaleTransform st, TranslateTransform tt, TextBlock lblPct)
        {
            bool panning = false;
            Point panStart = new Point();

            viewport.MouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                e.Handled = true;
                Point pView = e.GetPosition(viewport);
                double factor = e.Delta > 0 ? 1.25 : 0.8;
                ApplyZoomAtPoint(st, tt, lblPct, pView, factor, null);
            };
            viewport.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                panning = true;
                panStart = e.GetPosition(viewport);
                viewport.CaptureMouse();
            };
            viewport.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!panning) return;
                Point cur = e.GetPosition(viewport);
                tt.X += cur.X - panStart.X;
                tt.Y += cur.Y - panStart.Y;
                panStart = cur;
                ClampPan(viewport, st, tt);
            };
            viewport.MouseLeftButtonUp += delegate
            {
                if (!panning) return;
                panning = false;
                viewport.ReleaseMouseCapture();
            };
        }

        private static void AdjustZoomAtCenter(FrameworkElement viewport, ScaleTransform st, TranslateTransform tt, TextBlock lblPct, double factor, Action after)
        {
            Point center = new Point(viewport.ActualWidth * 0.5, viewport.ActualHeight * 0.5);
            ApplyZoomAtPoint(st, tt, lblPct, center, factor, after);
        }

        private static void SetFixedZoomAtCenter(FrameworkElement viewport, ScaleTransform st, TranslateTransform tt, TextBlock lblPct, double targetZoom, Action after)
        {
            double cur = Math.Max(0.1, st.ScaleX);
            AdjustZoomAtCenter(viewport, st, tt, lblPct, targetZoom / cur, after);
        }

        private static void ResetZoom(ScaleTransform st, TranslateTransform tt, TextBlock lblPct, Action after)
        {
            st.ScaleX = 1.0;
            st.ScaleY = 1.0;
            tt.X = 0.0;
            tt.Y = 0.0;
            if (lblPct != null) lblPct.Text = "100%";
            if (after != null) after();
        }

        private static void ApplyZoomAtPoint(ScaleTransform st, TranslateTransform tt, TextBlock lblPct, Point pView, double factor, Action after)
        {
            double oldS = st.ScaleX;
            double newS = Math.Max(1.0, Math.Min(6.0, oldS * factor));
            if (newS <= 1.02)
            {
                ResetZoom(st, tt, lblPct, after);
                return;
            }
            double localX = (pView.X - tt.X) / oldS;
            double localY = (pView.Y - tt.Y) / oldS;
            st.ScaleX = newS;
            st.ScaleY = newS;
            tt.X = pView.X - localX * newS;
            tt.Y = pView.Y - localY * newS;
            if (lblPct != null) lblPct.Text = string.Format("{0:0}%", newS * 100.0);
            if (after != null) after();
        }

        private static void ClampPan(FrameworkElement viewport, ScaleTransform st, TranslateTransform tt)
        {
            double vw = viewport.ActualWidth;
            double vh = viewport.ActualHeight;
            if (vw <= 10 || vh <= 10) return;
            double maxW = vw * st.ScaleX;
            double maxH = vh * st.ScaleY;
            tt.X = Math.Min(vw * 0.35, Math.Max(vw - maxW - vw * 0.35, tt.X));
            tt.Y = Math.Min(vh * 0.35, Math.Max(vh - maxH - vh * 0.35, tt.Y));
        }

        private void OnCalCanvasMouseDown(object sender, MouseButtonEventArgs e)
        {
            Rect r = GetCalImageContentRect();
            Point p = e.GetPosition(_calOverlayCanvas);
            if (!r.Contains(p)) return;
            double nx = Math.Max(0.0, Math.Min(1.0, (p.X - r.Left) / r.Width));
            double ny = Math.Max(0.0, Math.Min(1.0, (p.Y - r.Top) / r.Height));

            if (_calActiveTargetKey == "TableROI")
            {
                _calDraggingRoi = true;
                _calDragStartPx = p;
                _calOverlayCanvas.CaptureMouse();
                return;
            }

            SetCalibrationPointByKey(_calActiveTargetKey, Math.Round(nx, 3), Math.Round(ny, 3));
        }

        private void OnCalCanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (!_calDraggingRoi) return;
            Rect r = GetCalImageContentRect();
            Point p = e.GetPosition(_calOverlayCanvas);
            double x1 = Math.Max(r.Left, Math.Min(r.Right, Math.Min(_calDragStartPx.X, p.X)));
            double y1 = Math.Max(r.Top, Math.Min(r.Bottom, Math.Min(_calDragStartPx.Y, p.Y)));
            double x2 = Math.Max(r.Left, Math.Min(r.Right, Math.Max(_calDragStartPx.X, p.X)));
            double y2 = Math.Max(r.Top, Math.Min(r.Bottom, Math.Max(_calDragStartPx.Y, p.Y)));

            _settings.Calibration.TableX = Math.Round((x1 - r.Left) / r.Width, 3);
            _settings.Calibration.TableY = Math.Round((y1 - r.Top) / r.Height, 3);
            _settings.Calibration.TableW = Math.Round(Math.Max(0.05, (x2 - x1) / r.Width), 3);
            _settings.Calibration.TableH = Math.Round(Math.Max(0.05, (y2 - y1) / r.Height), 3);
            RedrawCalibrationPins();
        }

        private void OnCalCanvasMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_calDraggingRoi) return;
            _calDraggingRoi = false;
            _calOverlayCanvas.ReleaseMouseCapture();
            XtraStorage.SaveSettings(_settings);
            BindCalibrationUi();
        }

        private void SetCalibrationPointByKey(string key, double nx, double ny)
        {
            XtraCalibration c = _settings.Calibration;
            if (key == "SearchInput") { c.SearchInputX = nx; c.SearchInputY = ny; }
            else if (key == "SearchBtn") { c.SearchBtnX = nx; c.SearchBtnY = ny; }
            else if (key == "BuyoutFilter") { c.BuyoutFilterX = nx; c.BuyoutFilterY = ny; }
            else if (key == "SortHeader") { c.BuyoutSortHeaderX = nx; c.BuyoutSortHeaderY = ny; }
            else if (key == "BuyoutBtn") { c.BuyoutBtnX = nx; c.BuyoutBtnY = ny; }
            else if (key == "BidInput") { c.BidInputX = nx; c.BidInputY = ny; }
            else if (key == "MakeBidBtn") { c.MakeBidBtnX = nx; c.MakeBidBtnY = ny; }
            else if (key == "ConfirmOk") { c.ConfirmOkX = nx; c.ConfirmOkY = ny; }
            else if (key == "NextPage") { c.NextPageBtnX = nx; c.NextPageBtnY = ny; }
            XtraStorage.SaveSettings(_settings);
            BindCalibrationUi();
        }

        private static System.Drawing.Rectangle GetTargetScreenBounds(int px, int py)
        {
            foreach (System.Windows.Forms.Screen s in System.Windows.Forms.Screen.AllScreens)
            {
                if (s.Bounds.Contains(px, py)) return s.Bounds;
            }
            return System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        }

        private void BindCalibrationUi()
        {
            XtraCalibration c = _settings.Calibration;
            if (_calTableX == null || c == null) return;
            _calUpdatingText = true;
            try
            {
                _calTableX.Text = c.TableX.ToString("0.000", CultureInfo.InvariantCulture);
                _calTableY.Text = c.TableY.ToString("0.000", CultureInfo.InvariantCulture);
                _calTableW.Text = c.TableW.ToString("0.000", CultureInfo.InvariantCulture);
                _calTableH.Text = c.TableH.ToString("0.000", CultureInfo.InvariantCulture);
                _calDrawerOffsetY.Text = c.DrawerOffsetY.ToString("0.000", CultureInfo.InvariantCulture);
                _calSearchX.Text = c.SearchInputX.ToString("0.000", CultureInfo.InvariantCulture);
                _calSearchY.Text = c.SearchInputY.ToString("0.000", CultureInfo.InvariantCulture);
                _calSearchBtnX.Text = c.SearchBtnX.ToString("0.000", CultureInfo.InvariantCulture);
                _calSearchBtnY.Text = c.SearchBtnY.ToString("0.000", CultureInfo.InvariantCulture);
                _calBuyFilterX.Text = c.BuyoutFilterX.ToString("0.000", CultureInfo.InvariantCulture);
                _calBuyFilterY.Text = c.BuyoutFilterY.ToString("0.000", CultureInfo.InvariantCulture);
                _calSortX.Text = c.BuyoutSortHeaderX.ToString("0.000", CultureInfo.InvariantCulture);
                _calSortY.Text = c.BuyoutSortHeaderY.ToString("0.000", CultureInfo.InvariantCulture);
                _calBuyBtnX.Text = c.BuyoutBtnX.ToString("0.000", CultureInfo.InvariantCulture);
                _calBuyBtnY.Text = c.BuyoutBtnY.ToString("0.000", CultureInfo.InvariantCulture);
                _calBidInX.Text = c.BidInputX.ToString("0.000", CultureInfo.InvariantCulture);
                _calBidInY.Text = c.BidInputY.ToString("0.000", CultureInfo.InvariantCulture);
                _calMakeBidX.Text = c.MakeBidBtnX.ToString("0.000", CultureInfo.InvariantCulture);
                _calMakeBidY.Text = c.MakeBidBtnY.ToString("0.000", CultureInfo.InvariantCulture);
                _calOkX.Text = c.ConfirmOkX.ToString("0.000", CultureInfo.InvariantCulture);
                _calOkY.Text = c.ConfirmOkY.ToString("0.000", CultureInfo.InvariantCulture);
                _calNextX.Text = c.NextPageBtnX.ToString("0.000", CultureInfo.InvariantCulture);
                _calNextY.Text = c.NextPageBtnY.ToString("0.000", CultureInfo.InvariantCulture);
            }
            finally { _calUpdatingText = false; }
            RedrawCalibrationPins();
        }

        private void SaveCalibrationFromUi(bool writeFile = true)
        {
            XtraCalibration c = _settings.Calibration;
            c.TableX = ParseDoubleSafe(_calTableX.Text, c.TableX);
            c.TableY = ParseDoubleSafe(_calTableY.Text, c.TableY);
            c.TableW = ParseDoubleSafe(_calTableW.Text, c.TableW);
            c.TableH = ParseDoubleSafe(_calTableH.Text, c.TableH);
            c.DrawerOffsetY = ParseDoubleSafe(_calDrawerOffsetY.Text, c.DrawerOffsetY);
            c.SearchInputX = ParseDoubleSafe(_calSearchX.Text, c.SearchInputX);
            c.SearchInputY = ParseDoubleSafe(_calSearchY.Text, c.SearchInputY);
            c.SearchBtnX = ParseDoubleSafe(_calSearchBtnX.Text, c.SearchBtnX);
            c.SearchBtnY = ParseDoubleSafe(_calSearchBtnY.Text, c.SearchBtnY);
            c.BuyoutFilterX = ParseDoubleSafe(_calBuyFilterX.Text, c.BuyoutFilterX);
            c.BuyoutFilterY = ParseDoubleSafe(_calBuyFilterY.Text, c.BuyoutFilterY);
            c.BuyoutSortHeaderX = ParseDoubleSafe(_calSortX.Text, c.BuyoutSortHeaderX);
            c.BuyoutSortHeaderY = ParseDoubleSafe(_calSortY.Text, c.BuyoutSortHeaderY);
            c.BuyoutBtnX = ParseDoubleSafe(_calBuyBtnX.Text, c.BuyoutBtnX);
            c.BuyoutBtnY = ParseDoubleSafe(_calBuyBtnY.Text, c.BuyoutBtnY);
            c.BidInputX = ParseDoubleSafe(_calBidInX.Text, c.BidInputX);
            c.BidInputY = ParseDoubleSafe(_calBidInY.Text, c.BidInputY);
            c.MakeBidBtnX = ParseDoubleSafe(_calMakeBidX.Text, c.MakeBidBtnX);
            c.MakeBidBtnY = ParseDoubleSafe(_calMakeBidY.Text, c.MakeBidBtnY);
            c.ConfirmOkX = ParseDoubleSafe(_calOkX.Text, c.ConfirmOkX);
            c.ConfirmOkY = ParseDoubleSafe(_calOkY.Text, c.ConfirmOkY);
            c.NextPageBtnX = ParseDoubleSafe(_calNextX.Text, c.NextPageBtnX);
            c.NextPageBtnY = ParseDoubleSafe(_calNextY.Text, c.NextPageBtnY);
            if (writeFile) XtraStorage.SaveSettings(_settings);
        }

        // =====================================================================
        // PAGE 6: НАСТРОЙКИ (Settings)
        // =====================================================================
        private Grid BuildSettingsPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = "Настройки", Foreground = WpfTheme.TextPrimary, FontSize = 22, FontWeight = FontWeights.Bold });
            _lblSettingsStatusMsg = new TextBlock { Text = "", Foreground = WpfTheme.Green, FontSize = 12, Margin = new Thickness(14, 5, 0, 0) };
            left.Children.Add(_lblSettingsStatusMsg);

            var right = new StackPanel { Orientation = Orientation.Horizontal };
            var btnDef = new Button { Content = "↺  По умолчанию", Height = 36, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            btnDef.Click += delegate
            {
                _settings.ResetDefaults();
                XtraStorage.SaveSettings(_settings);
                BindSettingsUi();
                _lblSettingsStatusMsg.Text = "Восстановлены настройки по умолчанию";
            };
            var btnSave = new Button { Content = "✓  Сохранить", Height = 36, Padding = new Thickness(18, 0, 18, 0) };
            btnSave.Style = (Style)Application.Current.Resources["BtnGold"];
            btnSave.Click += delegate { SaveSettingsFromUi(); };
            right.Children.Add(btnDef);
            right.Children.Add(btnSave);

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            header.Children.Add(left);
            header.Children.Add(right);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            var cols = new Grid();
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT COLUMN: Поиск лотов + Внешние подсказки
            var leftStack = new StackPanel();
            var searchLotsPanel = new StackPanel();
            searchLotsPanel.Children.Add(new TextBlock { Text = "Поиск лотов", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });

            _setSingleLots = CreateGoldSwitch();
            _setBulkLots = CreateGoldSwitch();
            _setPageSampling = CreateGoldSwitch();
            _setSortBuyout = CreateGoldSwitch();
            _setSortDir = new ComboBox { Width = 228, Height = 30 };
            _setSortDir.Items.Add("От меньшей к большей (2 клика)");
            _setSortDir.Items.Add("От большей к меньшей (1 клик)");
            _setEnableBuyout = CreateGoldSwitch();
            _setPageLimit = new TextBox { Width = 78, Height = 30, TextAlignment = TextAlignment.Center };
            _setScrollPos = new TextBox { Width = 78, Height = 30, TextAlignment = TextAlignment.Center };
            _setScrollTicks = new TextBox { Width = 78, Height = 30, TextAlignment = TextAlignment.Center };
            _setClickConfirm = CreateGoldSwitch();
            _setSearchUnicode = CreateGoldSwitch();
            _setAutoCommCheck = CreateGoldSwitch();
            _setIncludeBidsCheck = CreateGoldSwitch();
            _setCommissionPct = new TextBox { Width = 78, Height = 30, TextAlignment = TextAlignment.Center };
            _setTargetProfitPct = new TextBox { Width = 78, Height = 30, TextAlignment = TextAlignment.Center };

            searchLotsPanel.Children.Add(MakeSettingToggleRow("Одиночные", _setSingleLots, null));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Пачки", _setBulkLots, null));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Выборка страниц для пачек", _setPageSampling, "Выборочная проверка страниц ускоряет поиск пачек на большом объёме лотов."));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Сортировка по цене выкупа", _setSortBuyout, null));

            var sortDirRow = new Grid { Margin = new Thickness(0, 4, 0, 4), Height = 32 };
            sortDirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sortDirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var sortDirLbl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sortDirLbl.Children.Add(new TextBlock { Text = "Направление сортировки выкупа", Foreground = WpfTheme.TextSecondary, FontSize = 13 });
            sortDirLbl.Children.Add(new TextBlock { Text = "  ⓘ", Foreground = WpfTheme.TextMuted, FontSize = 12, Cursor = Cursors.Help, ToolTip = "В STALCRAFT 1-й клик по «Цена выкупа» ставит дорогие первыми (▼), 2-й клик (двойной) — дешёвые первыми (▲)." });
            Grid.SetColumn(sortDirLbl, 0);
            Grid.SetColumn(_setSortDir, 1);
            sortDirRow.Children.Add(sortDirLbl);
            sortDirRow.Children.Add(_setSortDir);
            searchLotsPanel.Children.Add(sortDirRow);
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Включать «С выкупом»", _setEnableBuyout, "Автоматически активирует фильтр лотов с возможностью выкупа."));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Нажимать «ОК» после «Выкупить лот»", _setClickConfirm, "Подтверждает покупку нажатием по модальному окну «ОК» (через OCR или по точке 8 в Калибровке)."));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Поиск: прямой ввод (Unicode вместо Ctrl+V)", _setSearchUnicode, "По умолчанию используется надёжный пошаговый Ctrl+V как в Автопиаре."));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Учитывать комиссию по рынку при решении", _setAutoCommCheck, "Если известна цена рынка, бот отклоняет убыточные после комиссии лоты и подставляет лимит по рынку при 0 ₽."));
            searchLotsPanel.Children.Add(MakeSettingToggleRow("Учитывать ставки и настройки ставок при отборе", _setIncludeBidsCheck, "Включает расчёт след. ставки и проверку бюджета в «Ставках» + подтверждение «ОК» при автоставке."));
            searchLotsPanel.Children.Add(new Border { Height = 1, Background = WpfTheme.BorderSubtle, Margin = new Thickness(0, 8, 0, 10) });
            searchLotsPanel.Children.Add(MakeSettingNumberRow("Комиссия аукциона", _setCommissionPct, "%", "Комиссия игры при расчёте чистой выгоды и лимитов (обычно 5%)."));
            searchLotsPanel.Children.Add(MakeSettingNumberRow("Целевая прибыль", _setTargetProfitPct, "%", "Желаемая маржа при автоматическом расчёте лимитов от рынка."));
            searchLotsPanel.Children.Add(MakeSettingNumberRow("Лимит страниц", _setPageLimit, "", "Максимальное число страниц на один предмет (1–100)."));
            searchLotsPanel.Children.Add(MakeSettingNumberRow("Прокруток на странице (50 шт.)", _setScrollPos, "", "На 1 странице STALCRAFT 50 товаров (~9 на экране): 6–7 прокруток проходят всю страницу."));
            searchLotsPanel.Children.Add(MakeSettingNumberRow("Сила одной прокрутки (тиков)", _setScrollTicks, "", "Сколько тиков колеса мыши прокручивать за 1 шаг (по умолчанию 12 ≈ 7–8 строк)."));
            leftStack.Children.Add(WpfTheme.CreateCard(searchLotsPanel, 18, "#141821", "#222836"));

            var extPanel = new StackPanel();
            extPanel.Children.Add(new TextBlock { Text = "Внешние подсказки", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
            _setUseMonitor = CreateGoldSwitch();
            extPanel.Children.Add(MakeSettingToggleRow("Читать файл монитора", _setUseMonitor, null));
            extPanel.Children.Add(new TextBlock
            {
                Text = "Если включено, бот берёт подсказки лимитов и порядка поиска из файла data/legacy/live_targets.json.",
                Foreground = WpfTheme.TextMuted,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            var extCard = WpfTheme.CreateCard(extPanel, 18, "#141821", "#222836");
            extCard.Margin = new Thickness(0, 12, 0, 0);
            leftStack.Children.Add(extCard);

            // RIGHT COLUMN: Сеанс + Задержки + Доступ к API
            var rightStack = new StackPanel();
            var sessPanel = new StackPanel();
            sessPanel.Children.Add(new TextBlock { Text = "Сеанс", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
            _setSessionBudget = new TextBox { Width = 126, Height = 30, TextAlignment = TextAlignment.Right };
            _setStartDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            _setCycleDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            sessPanel.Children.Add(MakeSettingNumberRow("Бюджет автовыкупа", _setSessionBudget, "₽", "Максимальная сумма расходов за один запуск."));
            sessPanel.Children.Add(MakeSettingNumberRow("До начала поиска", _setStartDelay, "с", null));
            sessPanel.Children.Add(MakeSettingNumberRow("Пауза между циклами", _setCycleDelay, "с", null));
            rightStack.Children.Add(WpfTheme.CreateCard(sessPanel, 18, "#141821", "#222836"));

            var delayPanel = new StackPanel();
            delayPanel.Children.Add(new TextBlock { Text = "Задержки", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
            _setMouseDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            _setActionDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            _setScrollDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            _setInputDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            _setSearchDelay = new TextBox { Width = 92, Height = 30, TextAlignment = TextAlignment.Right };
            delayPanel.Children.Add(MakeSettingNumberRow("Нажатие мыши", _setMouseDelay, "с", null));
            delayPanel.Children.Add(MakeSettingNumberRow("Действия", _setActionDelay, "с", null));
            delayPanel.Children.Add(MakeSettingNumberRow("Прокрутка", _setScrollDelay, "с", null));
            delayPanel.Children.Add(MakeSettingNumberRow("Ввод названия", _setInputDelay, "с", null));
            delayPanel.Children.Add(MakeSettingNumberRow("Обновление поиска", _setSearchDelay, "с", null));
            var delayCard = WpfTheme.CreateCard(delayPanel, 18, "#141821", "#222836");
            delayCard.Margin = new Thickness(0, 12, 0, 0);
            rightStack.Children.Add(delayCard);

            var apiPanel = new StackPanel();
            apiPanel.Children.Add(new TextBlock { Text = "Доступ к API", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
            var apiRow = new Grid();
            apiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            apiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _lblSettingsApiStatus = new TextBlock { Text = "EXBO API", Foreground = WpfTheme.TextSecondary, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            var btnManageApi = new Button { Content = "Управление доступом", Height = 32, Padding = new Thickness(14, 0, 14, 0) };
            btnManageApi.Click += delegate { ShowApiAccessDialog(); };
            Grid.SetColumn(_lblSettingsApiStatus, 0);
            Grid.SetColumn(btnManageApi, 1);
            apiRow.Children.Add(_lblSettingsApiStatus);
            apiRow.Children.Add(btnManageApi);
            apiPanel.Children.Add(apiRow);
            var apiCard = WpfTheme.CreateCard(apiPanel, 18, "#141821", "#222836");
            apiCard.Margin = new Thickness(0, 12, 0, 0);
            rightStack.Children.Add(apiCard);

            Grid.SetColumn(leftStack, 0);
            Grid.SetColumn(rightStack, 2);
            cols.Children.Add(leftStack);
            cols.Children.Add(rightStack);

            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = cols };
            Grid.SetRow(sv, 1);
            page.Children.Add(sv);
            return page;
        }

        private static CheckBox CreateGoldSwitch()
        {
            return new CheckBox { Style = (Style)Application.Current.Resources["ChkGold"], VerticalAlignment = VerticalAlignment.Center };
        }

        private static Grid MakeSettingToggleRow(string label, CheckBox chk, string tooltip)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4), Height = 28 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = label, Foreground = WpfTheme.TextSecondary, FontSize = 13 });
            if (!string.IsNullOrEmpty(tooltip))
                left.Children.Add(new TextBlock { Text = "  ⓘ", Foreground = WpfTheme.TextMuted, FontSize = 12, ToolTip = tooltip, Cursor = Cursors.Help });
            Grid.SetColumn(left, 0);
            Grid.SetColumn(chk, 1);
            g.Children.Add(left);
            g.Children.Add(chk);
            return g;
        }

        private static Grid MakeSettingNumberRow(string label, TextBox box, string unit, string tooltip)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4), Height = 32 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = label, Foreground = WpfTheme.TextSecondary, FontSize = 13 });
            if (!string.IsNullOrEmpty(tooltip))
                left.Children.Add(new TextBlock { Text = "  ⓘ", Foreground = WpfTheme.TextMuted, FontSize = 12, ToolTip = tooltip, Cursor = Cursors.Help });
            Grid.SetColumn(left, 0);
            Grid.SetColumn(box, 1);
            g.Children.Add(left);
            g.Children.Add(box);
            if (!string.IsNullOrEmpty(unit))
            {
                var u = new TextBlock { Text = unit, Foreground = WpfTheme.TextMuted, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(u, 2);
                g.Children.Add(u);
            }
            return g;
        }

        private void BindSettingsUi()
        {
            if (_setSingleLots == null) return;
            _setSingleLots.IsChecked = _settings.SingleLots;
            _setBulkLots.IsChecked = _settings.BulkLots;
            _setPageSampling.IsChecked = _settings.PageSampling;
            _setSortBuyout.IsChecked = _settings.SortByBuyout;
            if (_setSortDir != null) _setSortDir.SelectedIndex = _settings.SortDescendingSingleClick ? 1 : 0;
            _setEnableBuyout.IsChecked = _settings.EnableWithBuyout;
            _setPageLimit.Text = _settings.PageLimit.ToString(CultureInfo.InvariantCulture);
            _setScrollPos.Text = _settings.ScrollPositions.ToString(CultureInfo.InvariantCulture);
            if (_setScrollTicks != null) _setScrollTicks.Text = Math.Max(4, _settings.ScrollTicksPerStep).ToString(CultureInfo.InvariantCulture);
            if (_btnCalTestScroll != null)
                _btnCalTestScroll.Content = string.Format("Тест ({0}×{1})", Math.Max(1, _settings.ScrollPositions), Math.Max(4, _settings.ScrollTicksPerStep));
            if (_setClickConfirm != null) _setClickConfirm.IsChecked = _settings.ClickConfirmDialog;
            if (_setSearchUnicode != null) _setSearchUnicode.IsChecked = _settings.SearchUseUnicode;
            if (_setAutoCommCheck != null) _setAutoCommCheck.IsChecked = _settings.AutoApplyCommissionCheck;
            if (_setIncludeBidsCheck != null) _setIncludeBidsCheck.IsChecked = _settings.IncludeBidsInAuctionCheck;
            if (_setCommissionPct != null) _setCommissionPct.Text = _settings.CommissionPct.ToString("0.##", CultureInfo.InvariantCulture);
            if (_setTargetProfitPct != null) _setTargetProfitPct.Text = _settings.TargetProfitPct.ToString("0.##", CultureInfo.InvariantCulture);
            _setUseMonitor.IsChecked = _settings.UseExternalMonitor;

            _setSessionBudget.Text = _settings.SessionBudget.ToString(CultureInfo.InvariantCulture);
            _setStartDelay.Text = _settings.StartDelaySec.ToString(CultureInfo.InvariantCulture);
            _setCycleDelay.Text = _settings.CycleDelaySec.ToString("0.00", CultureInfo.InvariantCulture);
            _setMouseDelay.Text = _settings.MouseClickDelaySec.ToString("0.00", CultureInfo.InvariantCulture);
            _setActionDelay.Text = _settings.ActionDelaySec.ToString("0.00", CultureInfo.InvariantCulture);
            _setScrollDelay.Text = _settings.ScrollDelaySec.ToString("0.00", CultureInfo.InvariantCulture);
            _setInputDelay.Text = _settings.InputDelaySec.ToString("0.00", CultureInfo.InvariantCulture);
            _setSearchDelay.Text = _settings.SearchRefreshDelaySec.ToString("0.00", CultureInfo.InvariantCulture);

            if (_lblSettingsApiStatus != null)
            {
                bool hasToken = !string.IsNullOrWhiteSpace(_config.ApiBearerToken);
                _lblSettingsApiStatus.Text = hasToken ? "EXBO API подключён (" + _config.ApiRegion + ")" : "Требуется токен EXBO API";
                _lblSettingsApiStatus.Foreground = hasToken ? WpfTheme.Green : WpfTheme.Gold;
            }
            if (_lblExpensesBudget != null)
                _lblExpensesBudget.Text = "из " + XtraCalculatorService.FormatRub(_settings.SessionBudget);
            if (_lblStartGuideWait != null)
                _lblStartGuideWait.Text = string.Format("Нажмите «Запустить» и вернитесь в игру за {0} с.", _settings.StartDelaySec);
        }

        private void SaveSettingsFromUi()
        {
            _settings.SingleLots = _setSingleLots.IsChecked == true;
            _settings.BulkLots = _setBulkLots.IsChecked == true;
            _settings.PageSampling = _setPageSampling.IsChecked == true;
            _settings.SortByBuyout = _setSortBuyout.IsChecked == true;
            if (_setSortDir != null) _settings.SortDescendingSingleClick = _setSortDir.SelectedIndex == 1;
            _settings.EnableWithBuyout = _setEnableBuyout.IsChecked == true;
            _settings.PageLimit = Math.Max(1, Math.Min(100, (int)ParseLongSafe(_setPageLimit.Text, 20)));
            _settings.ScrollPositions = Math.Max(1, Math.Min(15, (int)ParseLongSafe(_setScrollPos.Text, 6)));
            if (_setScrollTicks != null) _settings.ScrollTicksPerStep = Math.Max(4, Math.Min(30, (int)ParseLongSafe(_setScrollTicks.Text, 12)));
            if (_setClickConfirm != null) _settings.ClickConfirmDialog = _setClickConfirm.IsChecked == true;
            if (_setSearchUnicode != null) _settings.SearchUseUnicode = _setSearchUnicode.IsChecked == true;
            if (_setAutoCommCheck != null) _settings.AutoApplyCommissionCheck = _setAutoCommCheck.IsChecked == true;
            if (_setIncludeBidsCheck != null) _settings.IncludeBidsInAuctionCheck = _setIncludeBidsCheck.IsChecked == true;
            if (_setCommissionPct != null) _settings.CommissionPct = Math.Max(0.0, Math.Min(50.0, ParseDoubleSafe(_setCommissionPct.Text, 5.0)));
            if (_setTargetProfitPct != null) _settings.TargetProfitPct = Math.Max(0.0, Math.Min(500.0, ParseDoubleSafe(_setTargetProfitPct.Text, 15.0)));
            if (_txtCalcCommission != null && _txtCalcProfitPct != null)
            {
                _txtCalcCommission.Text = _settings.CommissionPct.ToString("0.0", CultureInfo.InvariantCulture);
                _txtCalcProfitPct.Text = _settings.TargetProfitPct.ToString("0.##", CultureInfo.InvariantCulture);
            }
            _settings.UseExternalMonitor = _setUseMonitor.IsChecked == true;

            _settings.SessionBudget = Math.Max(0, ParseLongSafe(_setSessionBudget.Text, 1500000));
            _settings.StartDelaySec = Math.Max(1, Math.Min(30, (int)ParseLongSafe(_setStartDelay.Text, 5)));
            _settings.CycleDelaySec = (decimal)Math.Max(0.2, ParseDoubleSafe(_setCycleDelay.Text, 3.0));
            _settings.MouseClickDelaySec = (decimal)Math.Max(0.02, ParseDoubleSafe(_setMouseDelay.Text, 0.15));
            _settings.ActionDelaySec = (decimal)Math.Max(0.05, ParseDoubleSafe(_setActionDelay.Text, 0.20));
            _settings.ScrollDelaySec = (decimal)Math.Max(0.02, ParseDoubleSafe(_setScrollDelay.Text, 0.05));
            _settings.InputDelaySec = (decimal)Math.Max(0.05, ParseDoubleSafe(_setInputDelay.Text, 0.15));
            _settings.SearchRefreshDelaySec = (decimal)Math.Max(0.05, ParseDoubleSafe(_setSearchDelay.Text, 0.20));

            XtraStorage.SaveSettings(_settings);
            BindSettingsUi();
            if (_lblSettingsStatusMsg != null) _lblSettingsStatusMsg.Text = "Настройки сохранены";
        }

        // =====================================================================
        // BUILT-IN MODALS: API ACCESS, HELP (F1), UPDATES, LICENSE
        // =====================================================================
        public void ShowApiAccessDialog()
        {
            var dlg = CreateModalWindow("Управление доступом к EXBO API", 490, 420);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "EXBO API — АВТОРИЗАЦИЯ ПРИЛОЖЕНИЯ", Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });

            var cmbRegion = new ComboBox { Margin = new Thickness(0, 0, 0, 10) };
            cmbRegion.Items.Add("RU"); cmbRegion.Items.Add("EU"); cmbRegion.Items.Add("NA"); cmbRegion.Items.Add("SEA");
            cmbRegion.SelectedItem = string.IsNullOrEmpty(_config.ApiRegion) ? "RU" : _config.ApiRegion;

            var txtCid = new TextBox { Text = _config.ApiClientId ?? "", Margin = new Thickness(0, 0, 0, 10) };
            var txtSec = new PasswordBox { Password = _config.ApiClientSecret ?? "", Margin = new Thickness(0, 0, 0, 10) };
            var txtTok = new TextBox { Text = _config.ApiBearerToken ?? "", Margin = new Thickness(0, 0, 0, 10) };
            var lblMsg = new TextBlock { Text = "", Foreground = WpfTheme.TextSecondary, FontSize = 12, Margin = new Thickness(0, 0, 0, 10) };

            st.Children.Add(WpfTheme.CreateField("Регион", cmbRegion));
            st.Children.Add(WpfTheme.CreateField("Client ID", txtCid));
            st.Children.Add(WpfTheme.CreateField("Client Secret", txtSec));
            st.Children.Add(WpfTheme.CreateField("Bearer Token", txtTok));
            st.Children.Add(lblMsg);

            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnToken = new Button { Content = "Получить токен (OAuth)", Height = 34, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
            btnToken.Click += async delegate
            {
                btnToken.IsEnabled = false;
                try
                {
                    string tok = await _apiClient.RequestOAuthTokenAsync(txtCid.Text.Trim(), txtSec.Password.Trim());
                    txtTok.Text = tok;
                    lblMsg.Text = "Bearer Token обновлён!";
                    lblMsg.Foreground = WpfTheme.Green;
                }
                catch (Exception ex)
                {
                    lblMsg.Text = "Ошибка: " + ex.Message;
                    lblMsg.Foreground = WpfTheme.Red;
                }
                finally { btnToken.IsEnabled = true; }
            };

            var btnSave = new Button { Content = "Сохранить", Height = 34, Padding = new Thickness(18, 0, 18, 0) };
            btnSave.Style = (Style)Application.Current.Resources["BtnGold"];
            btnSave.Click += delegate
            {
                _config.ApiRegion = cmbRegion.SelectedItem != null ? cmbRegion.SelectedItem.ToString() : "RU";
                _config.ApiClientId = txtCid.Text.Trim();
                _config.ApiClientSecret = txtSec.Password.Trim();
                _config.ApiBearerToken = txtTok.Text.Trim();
                if (_saveConfigCallback != null) _saveConfigCallback();
                BindSettingsUi();
                dlg.Close();
            };
            row.Children.Add(btnToken);
            row.Children.Add(btnSave);
            st.Children.Add(row);

            ((Border)dlg.Content).Child = st;
            dlg.ShowDialog();
        }

        public void ShowHelpDialog()
        {
            var dlg = CreateModalWindow("Справка — Xtra Auction (F1)", 560, 470);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "СПРАВКА ПО РАБОТЕ С XTRA AUCTION", Foreground = WpfTheme.Gold, FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
            string helpText =
                "1. Аукцион (Автоскупка / Наблюдение):\n" +
                "   • Добавьте нужные предметы и укажите лимит «По одной» и «В пачке / шт.».\n" +
                "   • Включите режим «Наблюдение» для проверки нахождения лотов без кликов выкупа.\n" +
                "   • Клавиша F8 мгновенно останавливает любой запущенный процесс (Emergency Stop).\n\n" +
                "2. Ставки:\n" +
                "   • Позволяет отслеживать выбранный лот со снимка или напрямую с экрана игры.\n" +
                "   • Укажите «Моя последняя ставка» и «Лимит за весь лот» — следующая ставка считается +2%.\n\n" +
                "3. Цена скупки:\n" +
                "   • Калькулятор учитывает 5% комиссию аукциона и целевую прибыль (5% / 10% / 15% / 20%).\n" +
                "   • Кнопка «Обновить цены» подгружает актуальные лоты и историю продаж из EXBO API.\n\n" +
                "4. Проверка кадра и Калибровка:\n" +
                "   • Загрузите скриншот или сделайте снимок через 4 с, чтобы проверить распознавание.\n\n" +
                "Горячие клавиши:\n" +
                "   F1 — Справка  |  F3 — Оценка обмена  |  F4 — Автопиар  |  F6 — Авто-лот\n" +
                "   F8 — Экстренная остановка бота (Emergency Stop)  |  F10 — Игровой оверлей";
            st.Children.Add(new TextBlock { Text = helpText, Foreground = WpfTheme.TextSecondary, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, LineHeight = 19, Margin = new Thickness(0, 0, 0, 14) });
            var btnClose = new Button { Content = "Понятно", Height = 34, Padding = new Thickness(20, 0, 20, 0), HorizontalAlignment = HorizontalAlignment.Right };
            btnClose.Style = (Style)Application.Current.Resources["BtnGold"];
            btnClose.Click += delegate { dlg.Close(); };
            st.Children.Add(btnClose);
            ((Border)dlg.Content).Child = st;
            dlg.ShowDialog();
        }

        public void ShowUpdatesDialog()
        {
            var dlg = CreateModalWindow("Обновления", 430, 240);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "ВЕРСИЯ ПРИЛОЖЕНИЯ", Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
            st.Children.Add(new TextBlock { Text = "Xtra Auction v1.7.2 (EXBO API + WinRT OCR + Trade Suite)", Foreground = WpfTheme.TextPrimary, FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            st.Children.Add(new TextBlock { Text = "Установлена актуальная локальная сборка. База предметов (" + _itemDb.Count + " шт.) готова к работе.", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) });
            var btnClose = new Button { Content = "Закрыть", Height = 34, Padding = new Thickness(18, 0, 18, 0), HorizontalAlignment = HorizontalAlignment.Right };
            btnClose.Style = (Style)Application.Current.Resources["BtnGold"];
            btnClose.Click += delegate { dlg.Close(); };
            st.Children.Add(btnClose);
            ((Border)dlg.Content).Child = st;
            dlg.ShowDialog();
        }

        public void ShowLicenseDialog()
        {
            var dlg = CreateModalWindow("Лицензия", 430, 240);
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = "СТАТУС ЛИЦЕНЗИИ", Foreground = WpfTheme.Gold, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
            st.Children.Add(new TextBlock { Text = "Локальный автономный режим — полный доступ", Foreground = WpfTheme.Green, FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
            st.Children.Add(new TextBlock { Text = "Все модули Xtra Auction (Аукцион, Ставки, Калькулятор скупки, Проверка кадра, Калибровка, Поиск API, Оценка обмена и Автопиар) активны без ограничений.", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) });
            var btnClose = new Button { Content = "Закрыть", Height = 34, Padding = new Thickness(18, 0, 18, 0), HorizontalAlignment = HorizontalAlignment.Right };
            btnClose.Style = (Style)Application.Current.Resources["BtnGold"];
            btnClose.Click += delegate { dlg.Close(); };
            st.Children.Add(btnClose);
            ((Border)dlg.Content).Child = st;
            dlg.ShowDialog();
        }

        private Window CreateModalWindow(string title, double w, double h)
        {
            var dlg = new Window
            {
                Title = title,
                Owner = _owner,
                Width = w,
                SizeToContent = SizeToContent.Height,
                MaxHeight = h + 140,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent
            };
            dlg.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) dlg.Close(); };
            dlg.Content = new Border
            {
                Background = FreezeBrush("#141821"),
                BorderBrush = FreezeBrush("#2B3345"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22)
            };
            return dlg;
        }

        private static SolidColorBrush FreezeBrush(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        private static long ParseLongSafe(string s, long def)
        {
            long v;
            string clean = (s ?? "").Replace(" ", "").Replace("\u00A0", "");
            return long.TryParse(clean, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static double ParseDoubleSafe(string s, double def)
        {
            double v;
            string clean = (s ?? "").Replace(',', '.').Replace(" ", "");
            return double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }
    }
}
