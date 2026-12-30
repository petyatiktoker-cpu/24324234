using System;
using System.Collections.Generic;
using System.Globalization;
using System.Media;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace StalcraftAuctionHelper
{
    public sealed class MainWindow : Window
    {
        private const int HOTKEY_TOGGLE_AUTO = 1;
        private const int HOTKEY_CAPTURE_SEND = 2;
        private const int HOTKEY_CAPTURE_OK = 3;
        private const int HOTKEY_STOP_AUTO = 4;
        private const int HOTKEY_TOGGLE_OVERLAY = 5;
        private const int HOTKEY_TOGGLE_CLICKTHROUGH = 6;
        private const int HOTKEY_TOGGLE_CHAT = 7;
        private const int HOTKEY_CAPTURE_SQUAD = 8;
        private const int HOTKEY_TRADE_SCAN = 9;

        private readonly AppConfig _config;
        private readonly AuctionClickerEngine _engine;
        private readonly ChatAdvertiserEngine _chatEngine;
        private readonly StalcraftApiClient _apiClient;
        private readonly ItemDatabaseService _itemDb;
        private readonly IconCacheService _iconCache;
        private readonly List<WatchlistEntry> _watchlist;
        private readonly List<ChatPreset> _chatPresets;
        private readonly List<TradePriceRule> _tradeRules;
        private readonly List<TradeHistoryEntry> _tradeHistory;
        private readonly OverlayWindow _overlayWindow;
        private XtraWorkspaceHost _xtraHost;

        private readonly DispatcherTimer _cursorTimer;
        private readonly DispatcherTimer _autoScanTimer;

        private HwndSource _hwndSource;
        private bool _loadingUi;
        private bool _loadingChatPreset;
        private bool _isOverlayMode;
        private bool _isScanning;
        private bool _isTradeScanning;
        private int _cyclesCompleted;
        private string _lastAutoStatus = "Ожидает";
        private double _lastAutoProgress;
        private int _chatSentCount;
        private string _lastChatStatus = "Ожидает";
        private double _lastChatProgress;
        private List<LotDisplayRow> _currentRows = new List<LotDisplayRow>();

        // Nav & Pages (4 clean tabs)
        private Border[] _navBorders;
        private Border[] _navIndicators;
        private TextBlock[] _navLabels;
        private Grid[] _pages;
        private Button _btnMaxRestore;

        // Sidebar status
        private Ellipse _sideAutoDot;
        private TextBlock _lblSideAuto;
        private Ellipse _sideChatDot;
        private TextBlock _lblSideChat;
        private Ellipse _sideScanDot;
        private TextBlock _lblSideScan;
        private TextBlock _lblSideDb;

        // Page 1: Intuitive Storefront Scanner
        private Border _selectedItemIconBorder;
        private Image _selectedItemIcon;
        private TextBlock _lblSelectedItemName;
        private Border _selectedRarityBadge;
        private TextBlock _lblSelectedRarity;
        private TextBlock _lblSelectedItemIdTag;

        private TextBox _txtSearchItem;
        private TextBlock _lblSearchPlaceholder;
        private Popup _suggestPopup;
        private ListBox _lstSuggest;
        private Button _btnCatalogToggle;
        private Button _btnScanNow;

        private Border _tableCard;
        private Border _catalogCard;
        private ListBox _lstCatalog;
        private ComboBox _cmbCatalogCategory;
        private ComboBox _cmbCatalogRank;
        private TextBlock _lblCatalogCount;
        private bool _catalogOpen;

        private Border _customIdBar;
        private TextBox _txtCustomId;
        private TextBox _txtCustomName;
        private ComboBox _cmbCustomRarity;

        private TextBox _txtScanMinAmount;
        private TextBox _txtScanMinUnitPrice;
        private TextBox _txtScanRetail;
        private ComboBox _cmbQualityFilter;
        private TextBox _txtScanMinProfit;
        private TextBox _txtScanCommission;

        private CheckBox _chkAutoRetail;
        private CheckBox _chkOnlyBuyout;
        private CheckBox _chkAutoScan;
        private TextBox _txtScanInterval;
        private CheckBox _chkScanSound;
        private ComboBox _cmbWatchlist;
        private Button _btnScanWatchlist;

        private TextBlock _kpiTotalVal;
        private TextBlock _kpiProfitCountVal;
        private TextBlock _kpiNetRetailVal;
        private TextBlock _kpiBestProfitVal;
        private DataGrid _gridLots;
        private TextBlock _lblLotMathBar;

        // Page 2: Auto-Lister
        private Border _statusPillBorder;
        private TextBlock _lblStatusPill;
        private TextBlock _lblStatusDesc;
        private TextBlock _lblCounter;
        private Border[] _stepBorders;
        private TextBlock[] _stepLabels;
        private ProgressBar _progressBar;

        private TextBox _txtSendX;
        private TextBox _txtSendY;
        private TextBox _txtOkX;
        private TextBox _txtOkY;
        private TextBlock _lblCursor;
        private TextBox _txtOkDelaySec;
        private TextBox _txtCycleDelaySec;
        private TextBox _txtMaxCycles;
        private CheckBox _chkTopMost;
        private CheckBox _chkHotkeys;
        private CheckBox _chkJitter;
        private Button _btnStartStop;
        private TextBox _txtLog;

        // Page 3: Chat Advertiser
        private Border _chatStatusPillBorder;
        private TextBlock _lblChatStatusPill;
        private TextBlock _lblChatStatusDesc;
        private TextBlock _lblChatCounter;
        private Border[] _chatStepBorders;
        private TextBlock[] _chatStepLabels;
        private ProgressBar _chatProgressBar;
        private ComboBox _cmbChatPresets;
        private TextBox _txtChatPresetName;
        private TextBox _txtChatMessage;
        private TextBox _txtChatCooldownSec;
        private TextBox _txtChatOpenDelayMs;
        private TextBox _txtChatPasteDelayMs;
        private TextBox _txtChatMaxMessages;
        private CheckBox _chkChatUseClipboard;
        private CheckBox _chkChatRotateLines;
        private CheckBox _chkChatJitter;
        private CheckBox _chkChatAttachSquad;
        private TextBox _txtChatSquadSpaces;
        private TextBox _txtChatTabDelayMs;
        private TextBox _txtSquadX;
        private TextBox _txtSquadY;
        private Button _btnCapSquad;
        private Button _btnTestSquad;
        private Button _btnResetSquad;
        private Button _btnChatStartStop;
        private TextBox _txtChatLog;

        // Page 4: Calculator, Overlay & API Settings
        private TextBox _txtCalcAmt;
        private TextBox _txtCalcLotPrice;
        private TextBox _txtCalcRetail;
        private TextBox _txtCalcComm;
        private TextBlock _lblCalcBuyUnit;
        private TextBlock _lblCalcGross;
        private TextBlock _lblCalcFee;
        private TextBlock _lblCalcNetRev;
        private TextBlock _lblCalcProfit;
        private TextBlock _lblCalcBreakEven;

        private Slider _sliderOpacity;
        private TextBlock _lblOpacityValue;

        private ComboBox _cmbApiEnv;
        private ComboBox _cmbApiRegion;
        private TextBox _txtManualItemId;
        private TextBox _txtBearerToken;
        private TextBox _txtClientId;
        private PasswordBox _txtClientSecret;
        private Button _btnGetToken;
        private Button _btnUpdateDb;
        private TextBlock _lblApiStatus;

        // Page 3 (index 3): Trade Auto-Pricer
        private TextBlock _lblTradeStatusTitle;
        private Border _tradeTotalCard;
        private TextBlock _lblTradeTotalBanner;
        private TextBlock _lblTradeStatsBadge;
        private TextBlock _lblTradeRulesCount;
        private TextBlock _lblTradeScrollWarn;
        private Button _btnTabTradeCurrent;
        private Button _btnTabTradeHistory;
        private Button _btnClearTradeHistory;
        private ScrollViewer _tradeBreakdownScroll;
        private Grid _tradeHistoryContainer;
        private TextBlock _lblTradeHistoryStats;
        private StackPanel _tradeHistoryPanel;
        private StackPanel _tradeBreakdownPanel;
        private TextBox _txtTradeNewItem;
        private TextBlock _lblTradeSearchPh;
        private Popup _tradeSuggestPopup;
        private ListBox _lstTradeSuggest;
        private TextBox _txtTradeNewPrice;
        private StackPanel _tradeRulesPanel;
        private TextBox _txtTradeAmountX;
        private TextBox _txtTradeAmountY;
        private TextBox _txtTradeConfirmX;
        private TextBox _txtTradeConfirmY;
        private TextBox _txtTradeStepDelayMs;
        private CheckBox _chkTradeAutoApply;
        private CheckBox _chkTradeScrollLong;
        private Button _btnTradeScanNow;

        public MainWindow()
        {
            _config = AppConfig.Load();
            _engine = new AuctionClickerEngine();
            _chatEngine = new ChatAdvertiserEngine();
            _apiClient = new StalcraftApiClient();
            _itemDb = new ItemDatabaseService();
            _itemDb.LoadInitial();
            _iconCache = new IconCacheService();
            _watchlist = WatchlistStorage.Load();
            _chatPresets = ChatPresetStorage.Load(_config.ChatMessageText);
            _tradeRules = TradePriceBook.Load();
            _tradeHistory = TradeHistoryStorage.Load();

            _overlayWindow = new OverlayWindow(_config);

            Title = "Xtra Auction v1.7.2 — STALCRAFT";
            Width = 1280;
            Height = 820;
            MinWidth = 1120;
            MinHeight = 720;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            Topmost = _config.TopMost;

            _xtraHost = new XtraWorkspaceHost(
                this,
                _config,
                _apiClient,
                _itemDb,
                _iconCache,
                () => _config.Save(),
                idx => SwitchPage(idx));

            WireOverlayEvents();

            BuildShell();
            BindConfigToUi();
            RefreshSelectedItemPreview();
            RefreshWatchlistCombo();
            RefreshChatPresetsCombo();
            RebuildTradeRulesUi();
            RebuildTradeHistoryUi();
            UpdateStandaloneCalculator();
            UpdateMathBarFromConfig();
            WireEngineEvents();
            SwitchPage(0);

            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.F1)
                {
                    e.Handled = true;
                    _xtraHost.ShowHelpDialog();
                }
            };

            _cursorTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _cursorTimer.Tick += (s, e) => { if (IsVisible && !_isOverlayMode) UpdateCursorDisplay(); };
            _cursorTimer.Start();

            _autoScanTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(5, _config.ScanIntervalSec)) };
            _autoScanTimer.Tick += async (s, e) =>
            {
                if (_chkAutoScan.IsChecked == true && !_isScanning)
                    await ExecuteSingleScanAsync();
            };

            SourceInitialized += OnSourceInitialized;
            Closing += OnWindowClosing;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null) _hwndSource.AddHook(WndProcHook);
            RegisterGlobalHotkeys();
        }

        private void BuildShell()
        {
            var outerBorder = new Border
            {
                Background = WpfTheme.BgWindow,
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12)
            };

            var rootCols = new Grid();
            rootCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            rootCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT FULL-HEIGHT SIDEBAR (matches Xtra Auction layout)
            var sidebar = new Border
            {
                Background = WpfTheme.BgSidebar,
                CornerRadius = new CornerRadius(11, 0, 0, 11),
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(14, 18, 14, 14)
            };

            var sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Brand
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Nav scroll
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // Brand header (draggable)
            var brandRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 2, 0, 20), Cursor = Cursors.Hand };
            brandRow.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            var logoBox = new Border
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadius(7),
                Background = WpfTheme.AmberDark, BorderBrush = WpfTheme.Gold, BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0),
                Child = WpfTheme.CreateSvgIcon("M 4 4 L 20 20 M 20 4 L 4 20", WpfTheme.Gold, 15, 2.5)
            };
            brandRow.Children.Add(logoBox);
            brandRow.Children.Add(new TextBlock
            {
                Text = "Xtra Auction",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(brandRow, 0);
            sideGrid.Children.Add(brandRow);

            // Navigation items (0..6 Xtra + 7..11 Classic tools)
            string[] navTitles =
            {
                "Аукцион", "Ставки", "Цена скупки", "Журнал",
                "Проверка кадра", "Калибровка", "Настройки",
                "Поиск API (SZ)", "Авто-лот", "Автопиар в чате", "Оценка обмена", "База предметов"
            };
            string[] navIcons =
            {
                "M 3 3 H 10 V 10 H 3 Z M 14 3 H 21 V 10 H 14 Z M 3 14 H 10 V 21 H 3 Z M 14 14 H 21 V 21 H 14 Z",
                "M 14.5 5.5 L 18.5 9.5 M 11 9 L 15 13 M 3 21 L 12 12 M 9 3 L 21 15",
                "M 3 17 L 9 11 L 13 15 L 21 7 M 16 7 H 21 V 12",
                "M 12 8 V 12 L 15 14 M 3 12 A 9 9 0 1 0 6 5.3 L 3 8",
                "M 3 5 H 21 V 19 H 3 Z M 8 11 A 1.5 1.5 0 1 0 8 8 M 21 15 L 16 10 L 6 19",
                "M 8 3 H 4 A 1 1 0 0 0 3 4 V 8 M 16 3 H 20 A 1 1 0 0 1 21 4 V 8 M 3 16 V 20 A 1 1 0 0 0 4 21 H 8 M 21 16 V 20 A 1 1 0 0 1 20 21 H 16",
                "M 4 6 H 20 M 4 12 H 20 M 4 18 H 20 M 9 4 V 8 M 15 10 V 14 M 10 16 V 20",
                "M 11 19 A 8 8 0 1 0 11 3 A 8 8 0 0 0 11 19 Z M 21 21 L 16.65 16.65",
                "M 12 5 V 19 M 5 12 H 19",
                "M 21 15 A 2 2 0 0 1 19 17 H 7 L 3 21 V 5 A 2 2 0 0 1 5 3 H 19 A 2 2 0 0 1 21 5 Z",
                "M 12 3 V 21 M 3 7 H 21 M 6 7 L 3 14 H 9 Z M 18 7 L 15 14 H 21 Z",
                "M 12 2 L 21 7 V 17 L 12 22 L 3 17 V 7 Z"
            };
            string[] navBadges = { "", "", "", "", "", "", "", "SZ", "F6", "F4", "F3", "" };

            _navBorders = new Border[navTitles.Length];
            _navIndicators = new Border[navTitles.Length];
            _navLabels = new TextBlock[navTitles.Length];

            var navStack = new StackPanel();
            for (int i = 0; i < navTitles.Length; i++)
            {
                if (i == 0) AddNavSectionHeader(navStack, "РАБОТА");
                else if (i == 4) AddNavSectionHeader(navStack, "ИНСТРУМЕНТЫ");
                else if (i == 7) AddNavSectionHeader(navStack, "ДОП. МОДУЛИ");

                int pageIndex = i;
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var indicator = new Border { Visibility = Visibility.Collapsed };
                var ic = WpfTheme.CreateSvgIcon(navIcons[i], WpfTheme.TextSecondary, 14, 1.6);
                Grid.SetColumn(ic, 0);
                row.Children.Add(ic);

                var lbl = new TextBlock
                {
                    Text = navTitles[i],
                    Foreground = WpfTheme.TextSecondary,
                    FontSize = i >= 7 ? 12 : 13,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                Grid.SetColumn(lbl, 1);
                row.Children.Add(lbl);

                if (!string.IsNullOrEmpty(navBadges[i]))
                {
                    var badge = new Border
                    {
                        Background = WpfTheme.BgCardAlt,
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(5, 1, 5, 1),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock { Text = navBadges[i], Foreground = WpfTheme.TextMuted, FontSize = 9.5, FontWeight = FontWeights.Bold }
                    };
                    Grid.SetColumn(badge, 2);
                    row.Children.Add(badge);
                }

                var itemBorder = new Border
                {
                    Height = i >= 7 ? 32 : 38,
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Brushes.Transparent,
                    Padding = new Thickness(10, 0, 10, 0),
                    Margin = new Thickness(0, 0, 0, 3),
                    Cursor = Cursors.Hand,
                    Background = Brushes.Transparent,
                    Child = row
                };
                itemBorder.MouseLeftButtonUp += (s, e) => SwitchPage(pageIndex);
                _navBorders[i] = itemBorder;
                _navIndicators[i] = indicator;
                _navLabels[i] = lbl;
                navStack.Children.Add(itemBorder);
            }

            var navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = navStack };
            Grid.SetRow(navScroll, 1);
            sideGrid.Children.Add(navScroll);

            // Hidden/compact status bindings so legacy methods stay 100% safe
            _sideAutoDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Visibility = Visibility.Collapsed };
            _lblSideAuto = new TextBlock { Text = "Авто-лот: Ожидает", Visibility = Visibility.Collapsed };
            _sideChatDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Visibility = Visibility.Collapsed };
            _lblSideChat = new TextBlock { Text = "Автопиар: Ожидает", Visibility = Visibility.Collapsed };
            _sideScanDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Visibility = Visibility.Collapsed };
            _lblSideScan = new TextBlock { Text = "Авто-скан: Выкл", Visibility = Visibility.Collapsed };
            _lblSideDb = new TextBlock { Text = string.Format("База: {0}", _itemDb.Count), Visibility = Visibility.Collapsed };

            // Sidebar footer (Обновления / Справка F1 / F8 Остановить бота / Лицензия v1.7.2)
            var footer = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            footer.Children.Add(_sideAutoDot);
            footer.Children.Add(_lblSideAuto);
            footer.Children.Add(_sideChatDot);
            footer.Children.Add(_lblSideChat);
            footer.Children.Add(_sideScanDot);
            footer.Children.Add(_lblSideScan);
            footer.Children.Add(_lblSideDb);

            var btnUpdates = MakeFooterRow("Обновления", "", "M 23 4 V 10 H 17 M 1 20 V 14 H 7 M 3.5 9 A 9 9 0 0 1 18.4 5.6 L 23 10 M 1 14 L 5.6 18.4 A 9 9 0 0 0 20.5 15");
            btnUpdates.MouseLeftButtonUp += (s, e) => _xtraHost.ShowUpdatesDialog();
            footer.Children.Add(btnUpdates);

            var btnHelp = MakeFooterRow("Справка", "F1", "M 12 22 A 10 10 0 1 0 12 2 A 10 10 0 0 0 12 22 Z M 9.09 9 A 3 3 0 0 1 14.83 10 C 14.83 12 12 13 12 13 M 12 17 H 12.01");
            btnHelp.MouseLeftButtonUp += (s, e) => _xtraHost.ShowHelpDialog();
            footer.Children.Add(btnHelp);

            var stopPill = new Border
            {
                Background = WpfTheme.BgCard,
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 8, 0, 10),
                Cursor = Cursors.Hand
            };
            var stopRow = new StackPanel { Orientation = Orientation.Horizontal };
            stopRow.Children.Add(new Border
            {
                Background = WpfTheme.BgCardAlt, CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 10, 0),
                Child = new TextBlock { Text = "F8", Foreground = WpfTheme.TextPrimary, FontSize = 11, FontWeight = FontWeights.Bold }
            });
            stopRow.Children.Add(new TextBlock { Text = "Остановить бота", Foreground = WpfTheme.TextSecondary, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            stopPill.Child = stopRow;
            stopPill.MouseLeftButtonUp += (s, e) => TriggerEmergencyStop();
            footer.Children.Add(stopPill);

            var licGrid = new Grid { Cursor = Cursors.Hand };
            licGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            licGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var licLeft = new StackPanel { Orientation = Orientation.Horizontal };
            licLeft.Children.Add(WpfTheme.CreateSvgIcon("M 21 2 L 19 4 M 11.39 11.61 A 5.5 5.5 0 1 1 3.6 19.4 A 5.5 5.5 0 0 1 11.39 11.61 Z M 11.39 11.61 L 15.5 7.5 L 18.5 10.5 L 21 8", WpfTheme.Gold, 13, 1.6));
            licLeft.Children.Add(new TextBlock { Text = "Лицензия", Foreground = WpfTheme.Gold, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(7, 0, 0, 0) });
            var verLbl = new TextBlock { Text = "v1.7.2", Foreground = WpfTheme.TextMuted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(licLeft, 0);
            Grid.SetColumn(verLbl, 1);
            licGrid.Children.Add(licLeft);
            licGrid.Children.Add(verLbl);
            licGrid.MouseLeftButtonUp += (s, e) => _xtraHost.ShowLicenseDialog();
            footer.Children.Add(licGrid);

            Grid.SetRow(footer, 2);
            sideGrid.Children.Add(footer);
            sidebar.Child = sideGrid;
            Grid.SetColumn(sidebar, 0);
            rootCols.Children.Add(sidebar);

            // RIGHT WORKSPACE (thin drag/window bar + 12 stacked pages)
            var rightShell = new Grid();
            rightShell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });
            rightShell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(18, 6, 14, 0)
            };
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2) ToggleMaximize();
                else if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };

            var hButtons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var btnOverlay = new Button { Content = "Игровой оверлей (F10)", Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(0, 0, 10, 0), FontSize = 11.5 };
            btnOverlay.Click += (s, e) => EnterOverlayMode();

            var btnMin = new Button { Content = "—", Width = 32, Height = 28, Margin = new Thickness(0, 0, 5, 0) };
            btnMin.Click += (s, e) => WindowState = WindowState.Minimized;

            _btnMaxRestore = new Button { Content = "□", Width = 32, Height = 28, Margin = new Thickness(0, 0, 5, 0) };
            _btnMaxRestore.Click += (s, e) => ToggleMaximize();

            var btnClose = new Button { Content = "✕", Width = 32, Height = 28 };
            btnClose.Style = (Style)Application.Current.Resources["BtnRed"];
            btnClose.Click += (s, e) => Close();

            hButtons.Children.Add(btnOverlay);
            hButtons.Children.Add(btnMin);
            hButtons.Children.Add(_btnMaxRestore);
            hButtons.Children.Add(btnClose);
            header.Child = hButtons;
            Grid.SetRow(header, 0);
            rightShell.Children.Add(header);

            var contentArea = new Grid { Margin = new Thickness(24, 6, 24, 20) };
            Grid[] xtraPages = _xtraHost.BuildPages();
            _pages = new[]
            {
                xtraPages[0],
                xtraPages[1],
                xtraPages[2],
                xtraPages[3],
                xtraPages[4],
                xtraPages[5],
                xtraPages[6],
                BuildScannerPage(),
                BuildAutoPage(),
                BuildChatAdPage(),
                BuildTradePage(),
                BuildSettingsCalcPage()
            };
            for (int i = 0; i < _pages.Length; i++)
                contentArea.Children.Add(_pages[i]);

            Grid.SetRow(contentArea, 1);
            rightShell.Children.Add(contentArea);
            Grid.SetColumn(rightShell, 1);
            rootCols.Children.Add(rightShell);

            outerBorder.Child = rootCols;
            Content = outerBorder;
        }

        private static void AddNavSectionHeader(StackPanel sp, string text)
        {
            sp.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = WpfTheme.TextMuted,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(10, sp.Children.Count > 0 ? 12 : 0, 0, 6)
            });
        }

        private static Border MakeFooterRow(string text, string keyHint, string svgPath)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            g.Children.Add(WpfTheme.CreateSvgIcon(svgPath, WpfTheme.TextMuted, 13, 1.5));
            var lbl = new TextBlock { Text = text, Foreground = WpfTheme.TextSecondary, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(lbl, 1);
            g.Children.Add(lbl);
            if (!string.IsNullOrEmpty(keyHint))
            {
                var kh = new TextBlock { Text = keyHint, Foreground = WpfTheme.TextMuted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(kh, 2);
                g.Children.Add(kh);
            }
            return new Border { Padding = new Thickness(6, 5, 6, 5), Cursor = Cursors.Hand, Child = g };
        }

        private void TriggerEmergencyStop()
        {
            if (_xtraHost != null) _xtraHost.EmergencyStopAll();
            if (_engine.IsRunning) _engine.Stop();
            if (_chatEngine.IsRunning) _chatEngine.Stop();
        }

        private Grid BuildScannerPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Hero + Search + Filters
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // KPIs
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Table
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Math bar

            var topStack = new StackPanel();

            // 1. Selected Item Hero + Search Bar
            var heroGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Icon
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) }); // Selected info
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Search box
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) }); // Catalog button
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) }); // Custom ID
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) }); // Find button

            _selectedItemIcon = new Image { Width = 44, Height = 44, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_selectedItemIcon, BitmapScalingMode.HighQuality);
            _selectedItemIconBorder = new Border
            {
                Width = 54,
                Height = 54,
                CornerRadius = new CornerRadius(10),
                Background = WpfTheme.BgInput,
                BorderBrush = WpfTheme.Blue,
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(0, 0, 12, 0),
                Child = _selectedItemIcon
            };

            var selInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _lblSelectedItemName = new TextBlock { Text = "Протоартефакт", Foreground = WpfTheme.TextPrimary, FontSize = 16, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis };
            var selBadges = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            _lblSelectedRarity = new TextBlock { Text = "Особый / Синий", Foreground = WpfTheme.Blue, FontSize = 11, FontWeight = FontWeights.Bold };
            _selectedRarityBadge = new Border { Background = RarityPalette.GetTintBrush(2, null), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(0, 0, 8, 0), Child = _lblSelectedRarity };
            _lblSelectedItemIdTag = new TextBlock { Text = "ID: dm6l2", Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            selBadges.Children.Add(_selectedRarityBadge);
            selBadges.Children.Add(_lblSelectedItemIdTag);
            selInfo.Children.Add(_lblSelectedItemName);
            selInfo.Children.Add(selBadges);

            _txtSearchItem = new TextBox { Height = 38, Padding = new Thickness(10, 0, 10, 0) };
            _txtSearchItem.TextChanged += OnSearchTextChanged;
            _txtSearchItem.GotFocus += (s, e) => OnSearchTextChanged(s, e);

            _lblSearchPlaceholder = new TextBlock
            {
                Text = "Введите название любого товара (Призма, Пыль, АК...)...",
                Foreground = WpfTheme.TextMuted,
                FontSize = 12.5,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 12, 0)
            };

            var searchOverlayGrid = new Grid();
            searchOverlayGrid.Children.Add(_txtSearchItem);
            searchOverlayGrid.Children.Add(_lblSearchPlaceholder);
            var searchBlock = WpfTheme.CreateField(string.Format("Поиск среди всех {0} товаров", _itemDb.Count), searchOverlayGrid);

            // Visual Search Dropdown with Photos & Rarity Colors
            _lstSuggest = new ListBox
            {
                Background = WpfTheme.BgCardAlt,
                Foreground = WpfTheme.TextPrimary,
                BorderBrush = WpfTheme.Amber,
                BorderThickness = new Thickness(1),
                MaxHeight = 320,
                ItemTemplate = WpfTheme.CreateSearchItemTemplate()
            };
            VirtualizingPanel.SetIsVirtualizing(_lstSuggest, true);
            VirtualizingPanel.SetVirtualizationMode(_lstSuggest, VirtualizationMode.Recycling);
            _lstSuggest.PreviewMouseLeftButtonUp += (s, e) =>
            {
                var lbi = FindAncestorListBoxItem(e.OriginalSource as DependencyObject);
                if (lbi != null && lbi.DataContext is CatalogItem)
                {
                    _suggestPopup.IsOpen = false;
                    Forget(SelectCatalogItemAndScanAsync((CatalogItem)lbi.DataContext));
                }
            };
            _lstSuggest.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) OnSuggestChosen(s, e);
                else if (e.Key == Key.Escape) _suggestPopup.IsOpen = false;
            };
            _suggestPopup = new Popup
            {
                PlacementTarget = _txtSearchItem,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = new Border { CornerRadius = new CornerRadius(8), Child = _lstSuggest }
            };

            _btnCatalogToggle = new Button { Content = "📦 Каталог", Height = 38 };
            _btnCatalogToggle.Click += (s, e) => ToggleCatalogView(!_catalogOpen);
            var catBtnBlock = WpfTheme.CreateField("Все товары", _btnCatalogToggle);

            var btnCustomId = new Button { Content = "+ Свой ID", Height = 38 };
            btnCustomId.Click += (s, e) =>
            {
                _customIdBar.Visibility = _customIdBar.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            };
            var customBtnBlock = WpfTheme.CreateField("Нет в базе?", btnCustomId);

            _btnScanNow = new Button { Content = "🔍  Найти лоты", Height = 38, FontSize = 13.5 };
            _btnScanNow.Style = (Style)Application.Current.Resources["BtnBlue"];
            _btnScanNow.Click += async (s, e) => await ExecuteSingleScanAsync();
            var scanBtnBlock = WpfTheme.CreateField("Аукцион онлайн", _btnScanNow);

            Grid.SetColumn(_selectedItemIconBorder, 0);
            Grid.SetColumn(selInfo, 1);
            Grid.SetColumn(searchBlock, 3);
            Grid.SetColumn(catBtnBlock, 5);
            Grid.SetColumn(customBtnBlock, 7);
            Grid.SetColumn(scanBtnBlock, 9);
            heroGrid.Children.Add(_selectedItemIconBorder);
            heroGrid.Children.Add(selInfo);
            heroGrid.Children.Add(searchBlock);
            heroGrid.Children.Add(catBtnBlock);
            heroGrid.Children.Add(customBtnBlock);
            heroGrid.Children.Add(scanBtnBlock);

            // Collapsible Custom ID bar (for missing items like seasonal gifts if user finds ID)
            var custGrid = new Grid();
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });

            _txtCustomName = new TextBox { Height = 32 };
            _txtCustomId = new TextBox { Height = 32 };
            _cmbCustomRarity = new ComboBox { Height = 32 };
            _cmbCustomRarity.Items.Add("Обычный"); _cmbCustomRarity.Items.Add("Зелёный"); _cmbCustomRarity.Items.Add("Синий");
            _cmbCustomRarity.Items.Add("Фиолет."); _cmbCustomRarity.Items.Add("Красный"); _cmbCustomRarity.Items.Add("Золотой");
            _cmbCustomRarity.SelectedIndex = 2;

            var btnSaveCustom = new Button { Content = "Добавить", Height = 32 };
            btnSaveCustom.Style = (Style)Application.Current.Resources["BtnGreen"];
            btnSaveCustom.Click += (s, e) => AddCustomUserItem();

            var cu1 = WpfTheme.CreateField("Название товара (напр. Подарок)", _txtCustomName); Grid.SetColumn(cu1, 0);
            var cu2 = WpfTheme.CreateField("ID предмета", _txtCustomId); Grid.SetColumn(cu2, 2);
            var cu3 = WpfTheme.CreateField("Цвет редкости", _cmbCustomRarity); Grid.SetColumn(cu3, 4);
            var cu4 = WpfTheme.CreateField("Сохранить", btnSaveCustom); Grid.SetColumn(cu4, 6);
            custGrid.Children.Add(cu1); custGrid.Children.Add(cu2); custGrid.Children.Add(cu3); custGrid.Children.Add(cu4);

            _customIdBar = WpfTheme.CreateCard(custGrid, 12, "#121824", "#33425E");
            _customIdBar.Margin = new Thickness(0, 0, 0, 12);
            _customIdBar.Visibility = Visibility.Collapsed;

            // 2. Clean 4-column plain-Russian filter row
            var filterRow = CreateEqual4ColumnGrid();
            filterRow.Margin = new Thickness(0, 0, 0, 12);

            _txtScanMinAmount = new TextBox();
            _txtScanMinUnitPrice = new TextBox();
            _txtScanRetail = new TextBox();
            _cmbQualityFilter = new ComboBox();
            _cmbQualityFilter.Items.Add("Любая редкость");
            _cmbQualityFilter.Items.Add("Обычный");
            _cmbQualityFilter.Items.Add("Необычный (Зелёный)");
            _cmbQualityFilter.Items.Add("Особый (Синий)");
            _cmbQualityFilter.Items.Add("Редкий (Фиолетовый)");
            _cmbQualityFilter.Items.Add("Исключит. (Красный)");
            _cmbQualityFilter.Items.Add("Легендарный (Золотой)");

            TextChangedEventHandler scanTxtChanged = (s, e) =>
            {
                if (_loadingUi) return;
                SaveUiToConfig();
                UpdateMathBarFromConfig();
            };
            _txtScanMinAmount.TextChanged += scanTxtChanged;
            _txtScanMinUnitPrice.TextChanged += scanTxtChanged;
            _txtScanRetail.TextChanged += scanTxtChanged;
            _cmbQualityFilter.SelectionChanged += (s, e) =>
            {
                if (_loadingUi) return;
                SaveUiToConfig();
                RefreshSelectedItemPreview();
            };

            var f1 = WpfTheme.CreateField("Опт от (сколько штук в лоте)", _txtScanMinAmount); Grid.SetColumn(f1, 0);
            var f2 = WpfTheme.CreateField("Мин. цена 1 шт (отсекает дешёвые)", _txtScanMinUnitPrice); Grid.SetColumn(f2, 2);
            var f3 = WpfTheme.CreateField("Цена продажи 1 шт (розница)", _txtScanRetail); Grid.SetColumn(f3, 4);
            var f4 = WpfTheme.CreateField("Редкость (если отдаёт API)", _cmbQualityFilter); Grid.SetColumn(f4, 6);
            filterRow.Children.Add(f1); filterRow.Children.Add(f2); filterRow.Children.Add(f3); filterRow.Children.Add(f4);

            // 3. Watchlist & Toggles row
            var toolsRow = new Grid();
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) }); // Saved dropdown
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) }); // + Save
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) }); // Del
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(148) }); // Scan all
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            toolsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Toggles

            _cmbWatchlist = new ComboBox { Height = 32 };
            _cmbWatchlist.SelectionChanged += OnWatchlistSelected;

            var btnAddWatch = new Button { Content = "+ Сохранить", Height = 32 };
            btnAddWatch.Click += (s, e) => AddCurrentToWatchlist();
            var btnDelWatch = new Button { Content = "Удалить", Height = 32 };
            btnDelWatch.Click += (s, e) => RemoveSelectedFromWatchlist();
            _btnScanWatchlist = new Button { Content = "Проверить все", Height = 32 };
            _btnScanWatchlist.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnScanWatchlist.Click += async (s, e) => await ExecuteWatchlistScanAsync();

            var togglesWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            _chkAutoRetail = new CheckBox { Content = "Авто-цена 1x", Margin = new Thickness(0, 0, 14, 0) };
            _chkOnlyBuyout = new CheckBox { Content = "Только выкуп", Margin = new Thickness(0, 0, 14, 0) };
            _chkAutoScan = new CheckBox { Content = "Авто (с):", Margin = new Thickness(0, 0, 6, 0) };
            _txtScanInterval = new TextBox { Width = 46, Height = 28, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            _chkScanSound = new CheckBox { Content = "Звук" };

            _chkAutoRetail.Click += (s, e) => { _txtScanRetail.IsEnabled = _chkAutoRetail.IsChecked != true; SaveUiToConfig(); UpdateMathBarFromConfig(); };
            _chkOnlyBuyout.Click += (s, e) => SaveUiToConfig();
            _chkScanSound.Click += (s, e) => SaveUiToConfig();
            _chkAutoScan.Click += (s, e) =>
            {
                int sec = Math.Max(5, ParseInt(_txtScanInterval.Text, 15));
                _autoScanTimer.Interval = TimeSpan.FromSeconds(sec);
                if (_chkAutoScan.IsChecked == true) _autoScanTimer.Start();
                else _autoScanTimer.Stop();
                _lblSideScan.Text = _chkAutoScan.IsChecked == true ? "Авто-скан: Вкл" : "Авто-скан: Выкл";
                _sideScanDot.Fill = _chkAutoScan.IsChecked == true ? WpfTheme.Amber : WpfTheme.TextMuted;
            };

            togglesWrap.Children.Add(_chkAutoRetail);
            togglesWrap.Children.Add(_chkOnlyBuyout);
            togglesWrap.Children.Add(_chkAutoScan);
            togglesWrap.Children.Add(_txtScanInterval);
            togglesWrap.Children.Add(_chkScanSound);

            Grid.SetColumn(_cmbWatchlist, 0);
            Grid.SetColumn(btnAddWatch, 2);
            Grid.SetColumn(btnDelWatch, 4);
            Grid.SetColumn(_btnScanWatchlist, 6);
            Grid.SetColumn(togglesWrap, 8);
            toolsRow.Children.Add(_cmbWatchlist);
            toolsRow.Children.Add(btnAddWatch);
            toolsRow.Children.Add(btnDelWatch);
            toolsRow.Children.Add(_btnScanWatchlist);
            toolsRow.Children.Add(togglesWrap);

            topStack.Children.Add(heroGrid);
            topStack.Children.Add(_customIdBar);
            topStack.Children.Add(filterRow);
            topStack.Children.Add(toolsRow);

            var topCard = WpfTheme.CreateCard(topStack, 16);
            topCard.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(topCard, 0);
            page.Children.Add(topCard);

            // KPI Strip
            var kpiGrid = CreateEqual4ColumnGrid();
            kpiGrid.Margin = new Thickness(0, 0, 0, 12);
            _kpiTotalVal = CreateKpiTile(kpiGrid, 0, "ПРОВЕРЕНО ЛОТОВ", "0 / опт: 0", WpfTheme.TextPrimary);
            _kpiProfitCountVal = CreateKpiTile(kpiGrid, 2, "ВЫГОДНЫХ ЛОТОВ", "0", WpfTheme.Green);
            _kpiNetRetailVal = CreateKpiTile(kpiGrid, 4, "ПРОДАЖА ПОСЛЕ -5%", "35 150 ₽ / шт", WpfTheme.Amber);
            _kpiBestProfitVal = CreateKpiTile(kpiGrid, 6, "ЛУЧШАЯ ВЫГОДА", "—", WpfTheme.Green);
            Grid.SetRow(kpiGrid, 1);
            page.Children.Add(kpiGrid);

            // Rich sztracker-style Table
            _gridLots = new DataGrid();
            _gridLots.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Товар и редкость",
                CellTemplate = WpfTheme.CreateItemCellTemplate(),
                Width = new DataGridLength(1.65, DataGridLengthUnitType.Star)
            });
            _gridLots.Columns.Add(new DataGridTextColumn { Header = "Кол-во", Binding = new Binding("AmountText"), Width = new DataGridLength(0.65, DataGridLengthUnitType.Star) });
            _gridLots.Columns.Add(new DataGridTextColumn { Header = "Цена лота", Binding = new Binding("LotPriceText"), Width = new DataGridLength(0.95, DataGridLengthUnitType.Star) });
            _gridLots.Columns.Add(new DataGridTextColumn { Header = "За 1 шт", Binding = new Binding("PerUnitText"), Width = new DataGridLength(0.85, DataGridLengthUnitType.Star) });
            _gridLots.Columns.Add(new DataGridTextColumn { Header = "Выручка (-5%)", Binding = new Binding("NetRevenueText"), Width = new DataGridLength(0.95, DataGridLengthUnitType.Star) });
            _gridLots.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Чистая выгода и ROI",
                CellTemplate = WpfTheme.CreateProfitCellTemplate(),
                Width = new DataGridLength(1.35, DataGridLengthUnitType.Star)
            });
            _gridLots.Columns.Add(new DataGridTextColumn { Header = "Осталось", Binding = new Binding("EndTimeText"), Width = new DataGridLength(0.7, DataGridLengthUnitType.Star) });

            _gridLots.SelectionChanged += (s, e) =>
            {
                var row = _gridLots.SelectedItem as LotDisplayRow;
                if (row != null && row.Source != null) ShowMathForAnalysis(row.Source);
            };

            _tableCard = WpfTheme.CreateCard(_gridLots, 10);
            _tableCard.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(_tableCard, 2);
            page.Children.Add(_tableCard);

            // Full Catalog Browser Card (toggled by 📦 Каталог)
            var catGrid = new Grid();
            catGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            catGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var catTop = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            catTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });

            _cmbCatalogCategory = new ComboBox { Height = 32 };
            _cmbCatalogCategory.Items.Add("Все");
            _cmbCatalogCategory.Items.Add("Артефакты");
            _cmbCatalogCategory.Items.Add("Оружие");
            _cmbCatalogCategory.Items.Add("Броня");
            _cmbCatalogCategory.Items.Add("Контейнеры");
            _cmbCatalogCategory.Items.Add("Обвесы");
            _cmbCatalogCategory.Items.Add("Расходники");
            _cmbCatalogCategory.Items.Add("Убежище");
            _cmbCatalogCategory.Items.Add("Разное");
            _cmbCatalogCategory.SelectedIndex = 0;
            _cmbCatalogCategory.SelectionChanged += async (s, e) => await RefreshCatalogBrowserAsync();

            _cmbCatalogRank = new ComboBox { Height = 32 };
            _cmbCatalogRank.Items.Add("Все цвета");
            _cmbCatalogRank.Items.Add("Обычный");
            _cmbCatalogRank.Items.Add("Зелёный");
            _cmbCatalogRank.Items.Add("Синий");
            _cmbCatalogRank.Items.Add("Фиолет.");
            _cmbCatalogRank.Items.Add("Красный");
            _cmbCatalogRank.Items.Add("Золотой");
            _cmbCatalogRank.SelectedIndex = 0;
            _cmbCatalogRank.SelectionChanged += async (s, e) => await RefreshCatalogBrowserAsync();

            _lblCatalogCount = new TextBlock
            {
                Text = "Кликните на любой товар для выбора и поиска лотов",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };

            var btnCloseCatalog = new Button { Content = "← К лотам", Height = 32 };
            btnCloseCatalog.Click += (s, e) => ToggleCatalogView(false);

            Grid.SetColumn(_cmbCatalogCategory, 0);
            Grid.SetColumn(_cmbCatalogRank, 2);
            Grid.SetColumn(_lblCatalogCount, 4);
            Grid.SetColumn(btnCloseCatalog, 5);
            catTop.Children.Add(_cmbCatalogCategory);
            catTop.Children.Add(_cmbCatalogRank);
            catTop.Children.Add(_lblCatalogCount);
            catTop.Children.Add(btnCloseCatalog);

            _lstCatalog = new ListBox
            {
                Background = WpfTheme.BgInput,
                Foreground = WpfTheme.TextPrimary,
                BorderThickness = new Thickness(0),
                ItemTemplate = WpfTheme.CreateSearchItemTemplate()
            };
            VirtualizingPanel.SetIsVirtualizing(_lstCatalog, true);
            VirtualizingPanel.SetVirtualizationMode(_lstCatalog, VirtualizationMode.Recycling);
            _lstCatalog.PreviewMouseLeftButtonUp += async (s, e) =>
            {
                var lbi = FindAncestorListBoxItem(e.OriginalSource as DependencyObject);
                if (lbi != null && lbi.DataContext is CatalogItem)
                    await SelectCatalogItemAndScanAsync((CatalogItem)lbi.DataContext);
            };
            _lstCatalog.KeyDown += async (s, e) =>
            {
                if (e.Key == Key.Enter && _lstCatalog.SelectedItem is CatalogItem)
                    await SelectCatalogItemAndScanAsync((CatalogItem)_lstCatalog.SelectedItem);
            };

            Grid.SetRow(catTop, 0);
            Grid.SetRow(_lstCatalog, 1);
            catGrid.Children.Add(catTop);
            catGrid.Children.Add(_lstCatalog);

            _catalogCard = WpfTheme.CreateCard(catGrid, 12);
            _catalogCard.Margin = new Thickness(0, 0, 0, 12);
            _catalogCard.Visibility = Visibility.Collapsed;
            Grid.SetRow(_catalogCard, 2);
            page.Children.Add(_catalogCard);

            // Math summary bar
            _lblLotMathBar = new TextBlock
            {
                Text = "Формула выгоды...",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            var mathCard = WpfTheme.CreateCard(_lblLotMathBar, 14, "#13221C", "#2A6B4A");
            Grid.SetRow(mathCard, 3);
            page.Children.Add(mathCard);

            return page;
        }

        private TextBlock CreateKpiTile(Grid parent, int col, string caption, string initial, Brush accent)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = caption, Foreground = WpfTheme.TextSecondary, FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
            var val = new TextBlock { Text = initial, Foreground = accent, FontSize = 18, FontWeight = FontWeights.Bold };
            sp.Children.Add(val);
            var card = WpfTheme.CreateCard(sp, 14);
            Grid.SetColumn(card, col);
            parent.Children.Add(card);
            return val;
        }

        private Grid BuildAutoPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Status Card
            var stStack = new StackPanel();
            var stTop = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblStatusPill = new TextBlock { Text = "ОСТАНОВЛЕН", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.Bold };
            _statusPillBorder = new Border { Background = WpfTheme.BgCardAlt, CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 5, 12, 5), Child = _lblStatusPill };
            _lblStatusDesc = new TextBlock { Text = "Готов к авто-выставлению лотов", Foreground = WpfTheme.TextPrimary, FontSize = 13, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblCounter = new TextBlock { Text = "Циклов: 0", Foreground = WpfTheme.Amber, FontSize = 14, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(_statusPillBorder, 0); Grid.SetColumn(_lblStatusDesc, 1); Grid.SetColumn(_lblCounter, 2);
            stTop.Children.Add(_statusPillBorder); stTop.Children.Add(_lblStatusDesc); stTop.Children.Add(_lblCounter);

            var stepsGrid = CreateEqual4ColumnGrid();
            stepsGrid.Margin = new Thickness(0, 0, 0, 12);
            string[] stepTitles = { "1. Клик «Отправить»", "2. Пауза перед «Ок»", "3. Клик «Ок»", "4. Ожидание 6.0с" };
            _stepBorders = new Border[4];
            _stepLabels = new TextBlock[4];
            for (int i = 0; i < 4; i++)
            {
                var lbl = new TextBlock { Text = stepTitles[i], Foreground = WpfTheme.TextMuted, FontSize = 12, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
                var bd = new Border { Background = WpfTheme.BgInput, BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(8), Child = lbl };
                _stepBorders[i] = bd; _stepLabels[i] = lbl;
                Grid.SetColumn(bd, i * 2);
                stepsGrid.Children.Add(bd);
            }

            _progressBar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 0 };
            stStack.Children.Add(stTop); stStack.Children.Add(stepsGrid); stStack.Children.Add(_progressBar);

            var cardStatus = WpfTheme.CreateCard(stStack, 16);
            cardStatus.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardStatus, 0);
            page.Children.Add(cardStatus);

            // Coordinates Card
            var coordStack = new StackPanel();
            var coordTop = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            coordTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            coordTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            coordTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            coordTop.Children.Add(new TextBlock { Text = "КООРДИНАТЫ КНОПОК В ИГРЕ", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            _lblCursor = new TextBlock { Text = "Курсор: X=0, Y=0", Foreground = WpfTheme.Amber, FontFamily = new FontFamily("Consolas"), FontSize = 12.5, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            var btnReset = new Button { Content = "Сброс под 16:9", Width = 140, Height = 30 };
            btnReset.Click += (s, e) =>
            {
                _config.ResetCoordsToPrimaryScreen();
                BindConfigToUi();
                _config.Save();
                AppendLog(string.Format("Координаты сброшены: Отправить=({0},{1}), Ок=({2},{3})", _config.SendX, _config.SendY, _config.OkX, _config.OkY));
            };
            Grid.SetColumn(_lblCursor, 1); Grid.SetColumn(btnReset, 2);
            coordTop.Children.Add(_lblCursor); coordTop.Children.Add(btnReset);

            var coordGrid = new Grid();
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            coordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            coordGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            coordGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            coordGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _txtSendX = new TextBox(); _txtSendY = new TextBox();
            _txtOkX = new TextBox(); _txtOkY = new TextBox();
            TextChangedEventHandler saveCoord = (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _txtSendX.TextChanged += saveCoord; _txtSendY.TextChanged += saveCoord;
            _txtOkX.TextChanged += saveCoord; _txtOkY.TextChanged += saveCoord;

            var btnCapSend = new Button { Content = "F7 Захватить" }; btnCapSend.Style = (Style)Application.Current.Resources["BtnBlue"]; btnCapSend.Click += (s, e) => CaptureSendCoords();
            var btnHoverSend = new Button { Content = "Навести мышь" }; btnHoverSend.Click += (s, e) => MoveCursorPreview(ParseInt(_txtSendX.Text, _config.SendX), ParseInt(_txtSendY.Text, _config.SendY), "«Отправить»");

            var btnCapOk = new Button { Content = "F8 Захватить" }; btnCapOk.Style = (Style)Application.Current.Resources["BtnBlue"]; btnCapOk.Click += (s, e) => CaptureOkCoords();
            var btnHoverOk = new Button { Content = "Навести мышь" }; btnHoverOk.Click += (s, e) => MoveCursorPreview(ParseInt(_txtOkX.Text, _config.OkX), ParseInt(_txtOkY.Text, _config.OkY), "«Ок»");

            AddCoordRow(coordGrid, 0, "Кнопка «Отправить» (Фото 1)", _txtSendX, _txtSendY, btnCapSend, btnHoverSend);
            AddCoordRow(coordGrid, 2, "Кнопка «Ок» (Фото 2)", _txtOkX, _txtOkY, btnCapOk, btnHoverOk);

            coordStack.Children.Add(coordTop);
            coordStack.Children.Add(coordGrid);
            var cardCoords = WpfTheme.CreateCard(coordStack, 16);
            cardCoords.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardCoords, 1);
            page.Children.Add(cardCoords);

            // Timings Card
            var timStack = new StackPanel();
            var timRow1 = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            timRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            timRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            timRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            timRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            timRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _txtOkDelaySec = new TextBox(); _txtCycleDelaySec = new TextBox(); _txtMaxCycles = new TextBox();
            _txtOkDelaySec.TextChanged += saveCoord; _txtCycleDelaySec.TextChanged += saveCoord; _txtMaxCycles.TextChanged += saveCoord;

            var t1 = WpfTheme.CreateField("Пауза до «Ок» (сек)", _txtOkDelaySec); Grid.SetColumn(t1, 0);
            var t2 = WpfTheme.CreateField("Ожидание повтора (сек)", _txtCycleDelaySec); Grid.SetColumn(t2, 2);
            var t3 = WpfTheme.CreateField("Лимит циклов (0 = ∞)", _txtMaxCycles); Grid.SetColumn(t3, 4);
            timRow1.Children.Add(t1); timRow1.Children.Add(t2); timRow1.Children.Add(t3);

            var timRow2 = new Grid();
            timRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            timRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            timRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            timRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            timRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _chkTopMost = new CheckBox { Content = "Окно поверх всех" };
            _chkHotkeys = new CheckBox { Content = "Горячие клавиши F6–F11" };
            _chkJitter = new CheckBox { Content = "Микро-разброс клика" };
            _chkTopMost.Click += (s, e) => { Topmost = _chkTopMost.IsChecked == true; SaveUiToConfig(); };
            _chkHotkeys.Click += (s, e) => { if (_chkHotkeys.IsChecked == true) RegisterGlobalHotkeys(); else UnregisterGlobalHotkeys(); SaveUiToConfig(); };
            _chkJitter.Click += (s, e) => SaveUiToConfig();

            Grid.SetColumn(_chkTopMost, 0); Grid.SetColumn(_chkHotkeys, 2); Grid.SetColumn(_chkJitter, 4);
            timRow2.Children.Add(_chkTopMost); timRow2.Children.Add(_chkHotkeys); timRow2.Children.Add(_chkJitter);

            timStack.Children.Add(timRow1); timStack.Children.Add(timRow2);
            var cardTim = WpfTheme.CreateCard(timStack, 16);
            cardTim.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardTim, 2);
            page.Children.Add(cardTim);

            _btnStartStop = new Button { Content = "▶   ЗАПУСТИТЬ АВТО-ВЫСТАВЛЕНИЕ (F6)", Height = 46, FontSize = 14, Margin = new Thickness(0, 0, 0, 12) };
            _btnStartStop.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnStartStop.Click += (s, e) => ToggleAutoRun(fromHotkey: false);
            Grid.SetRow(_btnStartStop, 3);
            page.Children.Add(_btnStartStop);

            _txtLog = new TextBox
            {
                Height = double.NaN,
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(10),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                Foreground = WpfTheme.TextSecondary
            };
            var cardLog = WpfTheme.CreateCard(_txtLog, 12);
            Grid.SetRow(cardLog, 4);
            page.Children.Add(cardLog);

            AppendLog("Модуль авто-выставления готов. F6 Старт/Стоп, F7/F8 Захват, F10 Оверлей.");
            return page;
        }

        private void AddCoordRow(Grid g, int row, string label, TextBox tbX, TextBox tbY, Button cap, Button hov)
        {
            var lbl = new TextBlock { Text = label, Foreground = WpfTheme.TextPrimary, FontWeight = FontWeights.SemiBold, FontSize = 13, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8) };
            var fx = WpfTheme.CreateField("X (пикс.)", tbX);
            var fy = WpfTheme.CreateField("Y (пикс.)", tbY);
            var fc = WpfTheme.CreateField("Захват", cap);
            var fh = WpfTheme.CreateField("Проверка", hov);

            Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
            Grid.SetRow(fx, row); Grid.SetColumn(fx, 2);
            Grid.SetRow(fy, row); Grid.SetColumn(fy, 4);
            Grid.SetRow(fc, row); Grid.SetColumn(fc, 6);
            Grid.SetRow(fh, row); Grid.SetColumn(fh, 8);
            g.Children.Add(lbl); g.Children.Add(fx); g.Children.Add(fy); g.Children.Add(fc); g.Children.Add(fh);
        }

        private Grid BuildChatAdPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Status + Pipeline
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Message text
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Timings & Options
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Start/Stop button
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Log

            // 1. Status & 4-Step Pipeline
            var stStack = new StackPanel();
            var stTop = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblChatStatusPill = new TextBlock { Text = "ОСТАНОВЛЕН", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.Bold };
            _chatStatusPillBorder = new Border { Background = WpfTheme.BgCardAlt, CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 5, 12, 5), Child = _lblChatStatusPill };
            _lblChatStatusDesc = new TextBlock { Text = "Готов к автопиару скупки в чате", Foreground = WpfTheme.TextPrimary, FontSize = 13, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblChatCounter = new TextBlock { Text = "Отправлено: 0", Foreground = WpfTheme.Amber, FontSize = 14, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(_chatStatusPillBorder, 0); Grid.SetColumn(_lblChatStatusDesc, 1); Grid.SetColumn(_lblChatCounter, 2);
            stTop.Children.Add(_chatStatusPillBorder); stTop.Children.Add(_lblChatStatusDesc); stTop.Children.Add(_lblChatCounter);

            var stepsGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            string[] chatStepTitles = { "1. Enter чат", "2. Текст (абзацы)", "3. TAB + Отряд", "4. Enter отправка", "5. КД 32.0с" };
            _chatStepBorders = new Border[5];
            _chatStepLabels = new TextBlock[5];
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) stepsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                stepsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var lbl = new TextBlock { Text = chatStepTitles[i], Foreground = WpfTheme.TextMuted, FontSize = 11.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
                var bd = new Border { Background = WpfTheme.BgInput, BorderBrush = WpfTheme.BorderSubtle, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(6, 8, 6, 8), Child = lbl };
                _chatStepBorders[i] = bd; _chatStepLabels[i] = lbl;
                Grid.SetColumn(bd, i * 2);
                stepsGrid.Children.Add(bd);
            }

            _chatProgressBar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 0, Foreground = WpfTheme.Blue };
            stStack.Children.Add(stTop); stStack.Children.Add(stepsGrid); stStack.Children.Add(_chatProgressBar);

            var cardStatus = WpfTheme.CreateCard(stStack, 16);
            cardStatus.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardStatus, 0);
            page.Children.Add(cardStatus);

            // 2. Prepared Ad Message
            var msgStack = new StackPanel();
            var msgHead = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            msgHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            msgHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            msgHead.Children.Add(new TextBlock
            {
                Text = "ТЕКСТ ОБЪЯВЛЕНИЯ ДЛЯ ЧАТА",
                Foreground = WpfTheme.Amber,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            msgHead.Children.Add(new TextBlock
            {
                Text = "Enter переносит строку с сохранением абзацев (буфер обмена или Shift+Enter)",
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn((UIElement)msgHead.Children[1], 1);

            var presetBar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            presetBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lblPres = new TextBlock { Text = "Заготовки:", Foreground = WpfTheme.TextSecondary, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            _cmbChatPresets = new ComboBox { Height = 32 };
            _cmbChatPresets.SelectionChanged += (s, e) =>
            {
                if (_loadingChatPreset) return;
                SelectChatPresetAt(_cmbChatPresets.SelectedIndex);
            };

            _txtChatPresetName = new TextBox { Height = 32, Padding = new Thickness(8, 0, 8, 0) };
            var phName = new TextBlock
            {
                Text = "Название новой/текущей заготовки...",
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _txtChatPresetName.TextChanged += (s, e) => { phName.Visibility = string.IsNullOrEmpty(_txtChatPresetName.Text) ? Visibility.Visible : Visibility.Collapsed; };
            var presetNameBox = new Grid();
            presetNameBox.Children.Add(_txtChatPresetName);
            presetNameBox.Children.Add(phName);

            var btnSavePreset = new Button { Content = "Сохранить", Height = 32, Padding = new Thickness(12, 0, 12, 0) };
            btnSavePreset.Style = (Style)Application.Current.Resources["BtnBlue"];
            btnSavePreset.Click += (s, e) => SaveCurrentChatPreset();

            var btnDelPreset = new Button { Content = "✕", Width = 32, Height = 32, Padding = new Thickness(0), Foreground = WpfTheme.TextMuted, ToolTip = "Удалить выбранную заготовку" };
            btnDelPreset.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnDelPreset.Click += (s, e) => DeleteSelectedChatPreset();

            Grid.SetColumn(lblPres, 0);
            Grid.SetColumn(_cmbChatPresets, 2);
            Grid.SetColumn(presetNameBox, 4);
            Grid.SetColumn(btnSavePreset, 6);
            Grid.SetColumn(btnDelPreset, 8);
            presetBar.Children.Add(lblPres);
            presetBar.Children.Add(_cmbChatPresets);
            presetBar.Children.Add(presetNameBox);
            presetBar.Children.Add(btnSavePreset);
            presetBar.Children.Add(btnDelPreset);

            _txtChatMessage = new TextBox
            {
                Height = 82,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(12, 10, 12, 10),
                FontSize = 13.5
            };
            _txtChatMessage.TextChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };

            msgStack.Children.Add(msgHead);
            msgStack.Children.Add(presetBar);
            msgStack.Children.Add(_txtChatMessage);
            var cardMsg = WpfTheme.CreateCard(msgStack, 16);
            cardMsg.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardMsg, 1);
            page.Children.Add(cardMsg);

            // 3. Timings & Options
            var optStack = new StackPanel();
            var optRow1 = CreateEqual4ColumnGrid();
            optRow1.Margin = new Thickness(0, 0, 0, 12);

            _txtChatCooldownSec = new TextBox();
            _txtChatOpenDelayMs = new TextBox();
            _txtChatPasteDelayMs = new TextBox();
            _txtChatMaxMessages = new TextBox();

            TextChangedEventHandler saveChat = (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _txtChatCooldownSec.TextChanged += saveChat;
            _txtChatOpenDelayMs.TextChanged += saveChat;
            _txtChatPasteDelayMs.TextChanged += saveChat;
            _txtChatMaxMessages.TextChanged += saveChat;

            var co1 = WpfTheme.CreateField("КД между отправками (сек)", _txtChatCooldownSec); Grid.SetColumn(co1, 0);
            var co2 = WpfTheme.CreateField("Пауза после Enter (мс)", _txtChatOpenDelayMs); Grid.SetColumn(co2, 2);
            var co3 = WpfTheme.CreateField("Пауза перед отправкой (мс)", _txtChatPasteDelayMs); Grid.SetColumn(co3, 4);
            var co4 = WpfTheme.CreateField("Лимит отправок (0 = ∞)", _txtChatMaxMessages); Grid.SetColumn(co4, 6);
            optRow1.Children.Add(co1); optRow1.Children.Add(co2); optRow1.Children.Add(co3); optRow1.Children.Add(co4);

            var optRow2 = new Grid();
            optRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            optRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            optRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _chkChatUseClipboard = new CheckBox { Content = "Вставка через буфер (Ctrl+V)" };
            _chkChatRotateLines = new CheckBox { Content = "Чередовать строки по очереди" };
            _chkChatJitter = new CheckBox { Content = "Случайная задержка (+0..1.5с)" };
            _chkChatUseClipboard.Click += (s, e) => SaveUiToConfig();
            _chkChatRotateLines.Click += (s, e) => SaveUiToConfig();
            _chkChatJitter.Click += (s, e) => SaveUiToConfig();

            Grid.SetColumn(_chkChatUseClipboard, 0);
            Grid.SetColumn(_chkChatRotateLines, 2);
            Grid.SetColumn(_chkChatJitter, 4);
            optRow2.Children.Add(_chkChatUseClipboard);
            optRow2.Children.Add(_chkChatRotateLines);
            optRow2.Children.Add(_chkChatJitter);

            var squadSep = new Border
            {
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 12, 0, 10),
                Padding = new Thickness(0, 10, 0, 0)
            };

            var squadGrid = new Grid();
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            squadGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _chkChatAttachSquad = new CheckBox
            {
                Content = "Отряд (TAB + клик)",
                VerticalAlignment = VerticalAlignment.Center
            };
            _chkChatAttachSquad.Click += (s, e) => SaveUiToConfig();

            _txtChatSquadSpaces = new TextBox();
            _txtSquadX = new TextBox();
            _txtSquadY = new TextBox();
            _txtChatTabDelayMs = new TextBox();
            _txtChatSquadSpaces.TextChanged += saveChat;
            _txtSquadX.TextChanged += saveChat;
            _txtSquadY.TextChanged += saveChat;
            _txtChatTabDelayMs.TextChanged += saveChat;

            var sqSp = WpfTheme.CreateField("Пробелов", _txtChatSquadSpaces);
            var sqX = WpfTheme.CreateField("Отряд X", _txtSquadX);
            var sqY = WpfTheme.CreateField("Отряд Y", _txtSquadY);
            var sqTab = WpfTheme.CreateField("Пауза TAB", _txtChatTabDelayMs);

            var sqBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
            _btnCapSquad = new Button { Content = "F5 Захват", Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 8, 0) };
            _btnCapSquad.Style = (Style)Application.Current.Resources["BtnBlue"];
            _btnCapSquad.Click += (s, e) => CaptureSquadCoords();

            _btnTestSquad = new Button { Content = "Навести", Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 8, 0) };
            _btnTestSquad.Style = (Style)Application.Current.Resources["BtnGhost"];
            _btnTestSquad.Click += (s, e) =>
            {
                SaveUiToConfig();
                NativeMethods.SetCursorPos(_config.SquadBtnX, _config.SquadBtnY);
                AppendChatLog(string.Format("Курсор наведён на кнопку отряда ({0}, {1})", _config.SquadBtnX, _config.SquadBtnY));
            };

            _btnResetSquad = new Button { Content = "16:9", Padding = new Thickness(10, 8, 10, 8), ToolTip = "Сбросить координаты кнопки отряда под пропорции экрана (16:9)" };
            _btnResetSquad.Style = (Style)Application.Current.Resources["BtnGhost"];
            _btnResetSquad.Click += (s, e) =>
            {
                _config.ResetSquadCoordsToPrimaryScreen();
                BindConfigToUi();
                SaveUiToConfig();
                AppendChatLog(string.Format("Координаты отряда сброшены под экран: ({0}, {1})", _config.SquadBtnX, _config.SquadBtnY));
            };

            sqBtns.Children.Add(_btnCapSquad);
            sqBtns.Children.Add(_btnTestSquad);
            sqBtns.Children.Add(_btnResetSquad);

            Grid.SetColumn(_chkChatAttachSquad, 0);
            Grid.SetColumn(sqSp, 2);
            Grid.SetColumn(sqX, 4);
            Grid.SetColumn(sqY, 6);
            Grid.SetColumn(sqTab, 8);
            Grid.SetColumn(sqBtns, 10);
            squadGrid.Children.Add(_chkChatAttachSquad);
            squadGrid.Children.Add(sqSp);
            squadGrid.Children.Add(sqX);
            squadGrid.Children.Add(sqY);
            squadGrid.Children.Add(sqTab);
            squadGrid.Children.Add(sqBtns);
            squadSep.Child = squadGrid;

            optStack.Children.Add(optRow1);
            optStack.Children.Add(optRow2);
            optStack.Children.Add(squadSep);
            var cardOpt = WpfTheme.CreateCard(optStack, 16);
            cardOpt.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardOpt, 2);
            page.Children.Add(cardOpt);

            // 4. Start / Stop Button
            _btnChatStartStop = new Button { Content = "▶   ЗАПУСТИТЬ АВТОПИАР В ЧАТЕ (F4)", Height = 46, FontSize = 14, Margin = new Thickness(0, 0, 0, 12) };
            _btnChatStartStop.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnChatStartStop.Click += (s, e) => ToggleChatRun(fromHotkey: false);
            Grid.SetRow(_btnChatStartStop, 3);
            page.Children.Add(_btnChatStartStop);

            // 5. Log
            _txtChatLog = new TextBox
            {
                Height = double.NaN,
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(10),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                Foreground = WpfTheme.TextSecondary
            };
            var cardChatLog = WpfTheme.CreateCard(_txtChatLog, 12);
            Grid.SetRow(cardChatLog, 4);
            page.Children.Add(cardChatLog);

            AppendChatLog("Автопиар готов. Откройте чат в игре, зажмите TAB для F5 захвата кнопки отряда, и жмите F4.");
            return page;
        }

        private Grid BuildTradePage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Hero Banner + KPI
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2-col Workspace
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Primary Actions

            // 1. Top Hero Banner
            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var heroLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var heroTags = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            string[] flowSteps = { "1. Скан «Вы получите»", "2. Ввод в «0 руб.»", "3. Клик ✓ (без Предложить)" };
            for (int i = 0; i < flowSteps.Length; i++)
            {
                heroTags.Children.Add(new Border
                {
                    Background = WpfTheme.BgInput,
                    BorderBrush = WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(8, 3, 8, 3),
                    Margin = new Thickness(0, 0, 6, 0),
                    Child = new TextBlock
                    {
                        Text = flowSteps[i],
                        Foreground = i == 2 ? WpfTheme.Green : WpfTheme.TextSecondary,
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold
                    }
                });
            }

            heroLeft.Children.Add(heroTags);
            _lblTradeStatusTitle = new TextBlock
            {
                Text = "Откройте обмен в игре и нажмите F3 — бот оценит вещи партнёра, впишет сумму и нажмёт ✓",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            };
            heroLeft.Children.Add(_lblTradeStatusTitle);

            var totalStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            totalStack.Children.Add(new TextBlock
            {
                Text = "ИТОГО К ОПЛАТЕ",
                Foreground = WpfTheme.TextMuted,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right
            });
            _lblTradeTotalBanner = new TextBlock
            {
                Text = "0 ₽",
                Foreground = WpfTheme.Amber,
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 1, 0, 2)
            };
            _lblTradeStatsBadge = new TextBlock
            {
                Text = "Совпало: 0  •  Без цены: 0",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            totalStack.Children.Add(_lblTradeTotalBanner);
            totalStack.Children.Add(_lblTradeStatsBadge);

            _tradeTotalCard = new Border
            {
                Background = WpfTheme.BgInput,
                BorderBrush = WpfTheme.Amber,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 10, 18, 10),
                MinWidth = 220,
                Child = totalStack
            };

            Grid.SetColumn(heroLeft, 0);
            Grid.SetColumn(_tradeTotalCard, 2);
            heroGrid.Children.Add(heroLeft);
            heroGrid.Children.Add(_tradeTotalCard);

            var cardHero = WpfTheme.CreateCard(heroGrid, 14);
            cardHero.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardHero, 0);
            page.Children.Add(cardHero);

            // 2. Main 2-Column Workspace
            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });

            // LEFT COLUMN: Price Book with Icons & Rarity Colors
            var priceGrid = new Grid();
            priceGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            priceGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            priceGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var pHeader = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            pHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            pHeader.Children.Add(new TextBlock
            {
                Text = "ПРАЙС-ЛИСТ СКУПКИ (₽ ЗА 1 ШТ.)",
                Foreground = WpfTheme.Amber,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            _lblTradeRulesCount = new TextBlock
            {
                Text = "(0)",
                Foreground = WpfTheme.TextMuted,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            var btnAddGifts = new Button { Content = "+ 5 подарков", Height = 28, Padding = new Thickness(12, 0, 12, 0) };
            btnAddGifts.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnAddGifts.Click += (s, e) =>
            {
                int added = TradePriceBook.AddDefaultGiftRules(_tradeRules);
                TradePriceBook.Save(_tradeRules);
                RebuildTradeRulesUi();
                _lblTradeStatusTitle.Text = added > 0
                    ? string.Format("Добавлено подарков: {0}. Укажите ваши цены скупки за 1 шт.", added)
                    : "Все 5 подарков уже есть в прайс-листе.";
            };
            Grid.SetColumn(_lblTradeRulesCount, 1);
            Grid.SetColumn(btnAddGifts, 2);
            pHeader.Children.Add(_lblTradeRulesCount);
            pHeader.Children.Add(btnAddGifts);

            var addBar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            addBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            addBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
            addBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            addBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

            _txtTradeNewItem = new TextBox { Height = 36, Padding = new Thickness(10, 0, 10, 0) };
            _lblTradeSearchPh = new TextBlock
            {
                Text = "Поиск предмета (название или свой)...",
                Foreground = WpfTheme.TextMuted,
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 12, 0)
            };
            var tradeSearchBox = new Grid();
            tradeSearchBox.Children.Add(_txtTradeNewItem);
            tradeSearchBox.Children.Add(_lblTradeSearchPh);

            _lstTradeSuggest = new ListBox
            {
                Background = WpfTheme.BgCardAlt,
                Foreground = WpfTheme.TextPrimary,
                BorderBrush = WpfTheme.Amber,
                BorderThickness = new Thickness(1),
                MaxHeight = 250,
                ItemTemplate = WpfTheme.CreateSearchItemTemplate()
            };
            _lstTradeSuggest.SelectionChanged += (s, e) =>
            {
                var item = _lstTradeSuggest.SelectedItem as CatalogItem;
                if (item != null)
                {
                    _txtTradeNewItem.Text = item.PrimaryName;
                    _tradeSuggestPopup.IsOpen = false;
                    _lstTradeSuggest.SelectedIndex = -1;
                }
            };
            _tradeSuggestPopup = new Popup
            {
                PlacementTarget = _txtTradeNewItem,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = new Border { Background = WpfTheme.BgCardAlt, CornerRadius = new CornerRadius(8), Width = 440, Child = _lstTradeSuggest }
            };
            _txtTradeNewItem.TextChanged += (s, e) =>
            {
                string q = _txtTradeNewItem.Text.Trim();
                _lblTradeSearchPh.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;
                if (q.Length < 2) { _tradeSuggestPopup.IsOpen = false; return; }
                List<CatalogItem> matches = _itemDb.Search(q, 25);
                if (matches.Count == 0) { _tradeSuggestPopup.IsOpen = false; return; }
                _lstTradeSuggest.ItemsSource = matches;
                _tradeSuggestPopup.IsOpen = true;
            };

            _txtTradeNewPrice = new TextBox { Height = 36, Text = "10000", TextAlignment = TextAlignment.Right, Padding = new Thickness(8, 0, 10, 0) };
            var fNewItem = WpfTheme.CreateField("Новый предмет", tradeSearchBox);
            var fNewPrice = WpfTheme.CreateField("Цена за 1 шт (₽)", _txtTradeNewPrice);

            var btnAddRule = new Button { Content = "+ Добавить", Height = 36, VerticalAlignment = VerticalAlignment.Bottom };
            btnAddRule.Style = (Style)Application.Current.Resources["BtnBlue"];
            btnAddRule.Click += (s, e) =>
            {
                string name = _txtTradeNewItem.Text.Trim();
                if (string.IsNullOrEmpty(name)) return;
                long p = Math.Max(0, ParseLong(_txtTradeNewPrice.Text, 0));
                AddOrUpdateTradeRule(name, p);
                _txtTradeNewItem.Text = "";
                _tradeSuggestPopup.IsOpen = false;
            };

            Grid.SetColumn(fNewItem, 0);
            Grid.SetColumn(fNewPrice, 2);
            Grid.SetColumn(btnAddRule, 4);
            addBar.Children.Add(fNewItem);
            addBar.Children.Add(fNewPrice);
            addBar.Children.Add(btnAddRule);

            _tradeRulesPanel = new StackPanel();
            var rulesScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0),
                Content = _tradeRulesPanel
            };

            Grid.SetRow(pHeader, 0);
            Grid.SetRow(addBar, 1);
            Grid.SetRow(rulesScroll, 2);
            priceGrid.Children.Add(pHeader);
            priceGrid.Children.Add(addBar);
            priceGrid.Children.Add(rulesScroll);

            var cardPrice = WpfTheme.CreateCard(priceGrid, 14);
            Grid.SetColumn(cardPrice, 0);
            split.Children.Add(cardPrice);

            // RIGHT COLUMN: Scan Breakdown Cards (top) + Calibration (bottom)
            var rightCol = new Grid();
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Card A: Scan Breakdown & Trade History (switched by clean pill buttons)
            var brGrid = new Grid();
            brGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            brGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var brHead = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            brHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            brHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            brHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            brHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            brHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnTabTradeCurrent = new Button { Content = "Расшифровка", Height = 28, Padding = new Thickness(12, 0, 12, 0), FontSize = 11.5 };
            _btnTabTradeCurrent.Style = (Style)Application.Current.Resources["BtnAmber"];
            _btnTabTradeCurrent.Click += (s, e) => SwitchTradeRightTab(false);

            _btnTabTradeHistory = new Button { Content = string.Format("История ({0})", _tradeHistory.Count), Height = 28, Padding = new Thickness(12, 0, 12, 0), FontSize = 11.5 };
            _btnTabTradeHistory.Style = (Style)Application.Current.Resources["BtnGhost"];
            _btnTabTradeHistory.Click += (s, e) => SwitchTradeRightTab(true);

            _lblTradeScrollWarn = new TextBlock
            {
                Text = "",
                Foreground = WpfTheme.Amber,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _btnClearTradeHistory = new Button
            {
                Content = "Очистить",
                Height = 26,
                Padding = new Thickness(10, 0, 10, 0),
                FontSize = 11,
                Visibility = Visibility.Collapsed
            };
            _btnClearTradeHistory.Style = (Style)Application.Current.Resources["BtnGhost"];
            _btnClearTradeHistory.Click += (s, e) =>
            {
                _tradeHistory.Clear();
                TradeHistoryStorage.Save(_tradeHistory);
                RebuildTradeHistoryUi();
            };

            Grid.SetColumn(_btnTabTradeCurrent, 0);
            Grid.SetColumn(_btnTabTradeHistory, 2);
            Grid.SetColumn(_lblTradeScrollWarn, 4);
            Grid.SetColumn(_btnClearTradeHistory, 4);
            brHead.Children.Add(_btnTabTradeCurrent);
            brHead.Children.Add(_btnTabTradeHistory);
            brHead.Children.Add(_lblTradeScrollWarn);
            brHead.Children.Add(_btnClearTradeHistory);

            _tradeBreakdownPanel = new StackPanel();
            _tradeBreakdownScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0),
                Content = _tradeBreakdownPanel
            };
            RenderTradeBreakdownPlaceholder("После нажатия F3 (или «Только посчитать») здесь появятся все предметы из левого блока «Вы получите» с иконками, ценами и кнопкой быстрого добавления.");

            _tradeHistoryContainer = new Grid { Visibility = Visibility.Collapsed };
            _tradeHistoryContainer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _tradeHistoryContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _lblTradeHistoryStats = new TextBlock
            {
                Text = "Сделок: 0  •  Общая сумма: 0 ₽",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(2, 0, 0, 8)
            };
            _tradeHistoryPanel = new StackPanel();
            var histScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0),
                Content = _tradeHistoryPanel
            };
            Grid.SetRow(_lblTradeHistoryStats, 0);
            Grid.SetRow(histScroll, 1);
            _tradeHistoryContainer.Children.Add(_lblTradeHistoryStats);
            _tradeHistoryContainer.Children.Add(histScroll);

            Grid.SetRow(brHead, 0);
            Grid.SetRow(_tradeBreakdownScroll, 1);
            Grid.SetRow(_tradeHistoryContainer, 1);
            brGrid.Children.Add(brHead);
            brGrid.Children.Add(_tradeBreakdownScroll);
            brGrid.Children.Add(_tradeHistoryContainer);

            var cardBreakdown = WpfTheme.CreateCard(brGrid, 14);
            Grid.SetRow(cardBreakdown, 0);
            rightCol.Children.Add(cardBreakdown);

            // Card B: Clean 2-Row Coordinates & Options
            var calStack = new StackPanel();
            var calHead = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            calHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            calHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            calHead.Children.Add(new TextBlock
            {
                Text = "ТОЧКИ КЛИКА В ОКНЕ ОБМЕНА",
                Foreground = WpfTheme.Amber,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            var btnResetTrade = new Button { Content = "Сброс 16:9", Height = 26, Padding = new Thickness(10, 0, 10, 0) };
            btnResetTrade.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnResetTrade.Click += (s, e) =>
            {
                _config.ResetTradeCoordsToPrimaryScreen();
                BindConfigToUi();
                SaveUiToConfig();
                _lblTradeStatusTitle.Text = "Координаты поля суммы и галочки ✓ сброшены под экран 16:9.";
            };
            Grid.SetColumn(btnResetTrade, 1);
            calHead.Children.Add(btnResetTrade);

            TextChangedEventHandler saveTrade = (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _txtTradeAmountX = new TextBox { Height = 32, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 0, 4, 0) }; _txtTradeAmountX.TextChanged += saveTrade;
            _txtTradeAmountY = new TextBox { Height = 32, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 0, 4, 0) }; _txtTradeAmountY.TextChanged += saveTrade;
            _txtTradeConfirmX = new TextBox { Height = 32, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 0, 4, 0) }; _txtTradeConfirmX.TextChanged += saveTrade;
            _txtTradeConfirmY = new TextBox { Height = 32, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 0, 4, 0) }; _txtTradeConfirmY.TextChanged += saveTrade;
            _txtTradeStepDelayMs = new TextBox { Height = 30, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 0, 4, 0) }; _txtTradeStepDelayMs.TextChanged += saveTrade;

            var ptTable = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            ptTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            ptTable.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ptTable.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
            ptTable.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var lblRowA = new TextBlock { Text = "Поле суммы", Foreground = WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var btnCapAmt = new Button { Content = "Захват 3с", Height = 32, Padding = new Thickness(6, 0, 6, 0), ToolTip = "Наведите на поле «0 руб.» в игре за 3 секунды" };
            btnCapAmt.Style = (Style)Application.Current.Resources["BtnBlue"];
            btnCapAmt.Click += async (s, e) => await CaptureCoordDelayedAsync(true, (Button)s);
            var btnTestAmt = new Button { Content = "Навести", Height = 32, Padding = new Thickness(6, 0, 6, 0) };
            btnTestAmt.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnTestAmt.Click += (s, e) => { SaveUiToConfig(); NativeMethods.SetCursorPos(_config.TradeAmountX, _config.TradeAmountY); };

            Grid.SetRow(lblRowA, 0); Grid.SetColumn(lblRowA, 0);
            Grid.SetRow(_txtTradeAmountX, 0); Grid.SetColumn(_txtTradeAmountX, 2);
            Grid.SetRow(_txtTradeAmountY, 0); Grid.SetColumn(_txtTradeAmountY, 4);
            Grid.SetRow(btnCapAmt, 0); Grid.SetColumn(btnCapAmt, 6);
            Grid.SetRow(btnTestAmt, 0); Grid.SetColumn(btnTestAmt, 8);
            ptTable.Children.Add(lblRowA); ptTable.Children.Add(_txtTradeAmountX); ptTable.Children.Add(_txtTradeAmountY); ptTable.Children.Add(btnCapAmt); ptTable.Children.Add(btnTestAmt);

            var lblRowB = new TextBlock { Text = "Галочка ✓", Foreground = WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var btnCapConf = new Button { Content = "Захват 3с", Height = 32, ToolTip = "Наведите на галочку ✓ в игре за 3 секунды" };
            btnCapConf.Style = (Style)Application.Current.Resources["BtnBlue"];
            btnCapConf.Click += async (s, e) => await CaptureCoordDelayedAsync(false, (Button)s);
            var btnTestConf = new Button { Content = "Навести", Height = 32 };
            btnTestConf.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnTestConf.Click += (s, e) => { SaveUiToConfig(); NativeMethods.SetCursorPos(_config.TradeConfirmX, _config.TradeConfirmY); };

            Grid.SetRow(lblRowB, 2); Grid.SetColumn(lblRowB, 0);
            Grid.SetRow(_txtTradeConfirmX, 2); Grid.SetColumn(_txtTradeConfirmX, 2);
            Grid.SetRow(_txtTradeConfirmY, 2); Grid.SetColumn(_txtTradeConfirmY, 4);
            Grid.SetRow(btnCapConf, 2); Grid.SetColumn(btnCapConf, 6);
            Grid.SetRow(btnTestConf, 2); Grid.SetColumn(btnTestConf, 8);
            ptTable.Children.Add(lblRowB); ptTable.Children.Add(_txtTradeConfirmX); ptTable.Children.Add(_txtTradeConfirmY); ptTable.Children.Add(btnCapConf); ptTable.Children.Add(btnTestConf);

            var optSep = new Border
            {
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 10, 0, 0)
            };
            var optRow = new Grid();
            optRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            optRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            optRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var fDelay = WpfTheme.CreateField("Пауза (мс)", _txtTradeStepDelayMs);
            var chkStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _chkTradeAutoApply = new CheckBox { Content = "Сразу вписывать сумму и нажимать ✓", Margin = new Thickness(0, 0, 0, 5) };
            _chkTradeScrollLong = new CheckBox { Content = "Прокрутка длинного списка (>12)" };
            _chkTradeAutoApply.Click += (s, e) => SaveUiToConfig();
            _chkTradeScrollLong.Click += (s, e) => SaveUiToConfig();
            chkStack.Children.Add(_chkTradeAutoApply);
            chkStack.Children.Add(_chkTradeScrollLong);

            Grid.SetColumn(fDelay, 0);
            Grid.SetColumn(chkStack, 2);
            optRow.Children.Add(fDelay);
            optRow.Children.Add(chkStack);
            optSep.Child = optRow;

            calStack.Children.Add(calHead);
            calStack.Children.Add(ptTable);
            calStack.Children.Add(optSep);

            var cardCal = WpfTheme.CreateCard(calStack, 14);
            Grid.SetRow(cardCal, 2);
            rightCol.Children.Add(cardCal);

            Grid.SetColumn(rightCol, 2);
            split.Children.Add(rightCol);
            Grid.SetRow(split, 1);
            page.Children.Add(split);

            // 3. Bottom Action Bar
            var actRow = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            actRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
            actRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            actRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var btnCalcOnly = new Button { Content = "Только посчитать (тест)", Height = 44 };
            btnCalcOnly.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnCalcOnly.Click += async (s, e) => await ExecuteTradeScanAsync(false);

            _btnTradeScanNow = new Button { Content = "▶   ОЦЕНИТЬ ОБМЕН И ВПИСАТЬ СУММУ (F3)", Height = 44, FontSize = 14 };
            _btnTradeScanNow.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnTradeScanNow.Click += async (s, e) => await ExecuteTradeScanAsync(_config.TradeAutoApplySum);

            Grid.SetColumn(btnCalcOnly, 0);
            Grid.SetColumn(_btnTradeScanNow, 2);
            actRow.Children.Add(btnCalcOnly);
            actRow.Children.Add(_btnTradeScanNow);

            Grid.SetRow(actRow, 2);
            page.Children.Add(actRow);

            return page;
        }

        private void AddOrUpdateTradeRule(string name, long price)
        {
            string norm = TradePriceBook.NormalizeText(name);
            foreach (TradePriceRule r in _tradeRules)
            {
                if (string.Equals(TradePriceBook.NormalizeText(r.ItemName), norm, StringComparison.Ordinal))
                {
                    r.PricePerUnit = price;
                    r.Enabled = true;
                    TradePriceBook.Save(_tradeRules);
                    RebuildTradeRulesUi();
                    return;
                }
            }
            _tradeRules.Add(new TradePriceRule { ItemName = name, PricePerUnit = price, Enabled = true });
            TradePriceBook.Save(_tradeRules);
            RebuildTradeRulesUi();
        }

        private void RebuildTradeRulesUi()
        {
            if (_tradeRulesPanel == null) return;
            _tradeRulesPanel.Children.Clear();
            if (_lblTradeRulesCount != null)
                _lblTradeRulesCount.Text = string.Format("({0} поз.)", _tradeRules.Count);

            if (_tradeRules.Count == 0)
            {
                _tradeRulesPanel.Children.Add(new TextBlock
                {
                    Text = "Прайс-лист пуст. Нажмите «+ 5 подарков» или найдите нужный предмет через поиск выше.",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(6, 18, 6, 0)
                });
                return;
            }

            for (int i = 0; i < _tradeRules.Count; i++)
            {
                TradePriceRule rule = _tradeRules[i];
                CatalogItem ci = _itemDb.FindByName(rule.ItemName);
                SolidColorBrush rarityBrush = ci != null ? ci.RarityBrush : WpfTheme.BorderSubtle;
                SolidColorBrush rarityTint = ci != null ? ci.RarityTintBrush : WpfTheme.BgCardAlt;

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(98) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });

                var chk = new CheckBox { IsChecked = rule.Enabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
                chk.Click += (s, e) => { rule.Enabled = chk.IsChecked == true; TradePriceBook.Save(_tradeRules); };

                var iconImg = new Image { Width = 30, Height = 30, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(iconImg, BitmapScalingMode.HighQuality);
                var iconBox = new Border
                {
                    Width = 38,
                    Height = 38,
                    CornerRadius = new CornerRadius(7),
                    Background = rarityTint,
                    BorderBrush = rarityBrush,
                    BorderThickness = new Thickness(1.2),
                    Child = iconImg
                };
                SolidColorBrush fallbackBrush = ApplyTradeIconVisual(iconBox, iconImg, rule.ItemName, ci, 17);

                var nameStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                nameStack.Children.Add(new TextBlock
                {
                    Text = rule.ItemName,
                    Foreground = fallbackBrush,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                nameStack.Children.Add(new TextBlock
                {
                    Text = ci != null
                        ? (string.IsNullOrEmpty(ci.RankLabelRu) ? ci.CategoryRu : (ci.CategoryRu + " • " + ci.RankLabelRu))
                        : (TradePriceBook.NormalizeText(rule.ItemName).Contains("подарок") ? "Ивент • Подарок" : "Пользовательский предмет"),
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 10.5
                });

                var txtPrice = new TextBox
                {
                    Height = 32,
                    Text = rule.PricePerUnit.ToString(CultureInfo.InvariantCulture),
                    TextAlignment = TextAlignment.Right,
                    FontWeight = FontWeights.Bold,
                    Foreground = rule.PricePerUnit > 0 ? WpfTheme.Amber : WpfTheme.TextMuted,
                    Padding = new Thickness(6, 0, 8, 0)
                };
                txtPrice.TextChanged += (s, e) =>
                {
                    long val;
                    if (long.TryParse(txtPrice.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out val) && val >= 0)
                    {
                        rule.PricePerUnit = val;
                        txtPrice.Foreground = val > 0 ? WpfTheme.Amber : WpfTheme.TextMuted;
                        TradePriceBook.Save(_tradeRules);
                    }
                };

                var lblRub = new TextBlock
                {
                    Text = "₽",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var btnDel = new Button { Content = "✕", Height = 32, Width = 32, Padding = new Thickness(0), Foreground = WpfTheme.TextMuted, ToolTip = "Удалить из прайса" };
                btnDel.Style = (Style)Application.Current.Resources["BtnGhost"];
                btnDel.Click += (s, e) =>
                {
                    _tradeRules.Remove(rule);
                    TradePriceBook.Save(_tradeRules);
                    RebuildTradeRulesUi();
                };

                var bd = new Border
                {
                    Background = WpfTheme.BgInput,
                    BorderBrush = WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(10, 7, 8, 7),
                    Margin = new Thickness(0, 0, 0, 7),
                    Child = row
                };

                Grid.SetColumn(chk, 0);
                Grid.SetColumn(iconBox, 1);
                Grid.SetColumn(nameStack, 3);
                Grid.SetColumn(txtPrice, 5);
                Grid.SetColumn(lblRub, 6);
                Grid.SetColumn(btnDel, 7);
                row.Children.Add(chk);
                row.Children.Add(iconBox);
                row.Children.Add(nameStack);
                row.Children.Add(txtPrice);
                row.Children.Add(lblRub);
                row.Children.Add(btnDel);

                _tradeRulesPanel.Children.Add(bd);
            }
        }

        private SolidColorBrush ApplyTradeIconVisual(Border iconBox, Image iconImg, string itemName, CatalogItem ci, double iconSize)
        {
            if (ci != null)
            {
                var _ = LoadIconIntoImageAsync(iconImg, ci);
                return ci.RarityBrush;
            }

            string low = TradePriceBook.NormalizeText(itemName);
            bool isGift = low.Contains("подарок");
            SolidColorBrush bBrush = WpfTheme.TextSecondary;
            SolidColorBrush bTint = WpfTheme.BgCardAlt;
            SolidColorBrush fgBrush = WpfTheme.TextPrimary;

            if (low.Contains("огромный подарок")) { bBrush = WpfTheme.Red; bTint = new SolidColorBrush(Color.FromArgb(40, 231, 76, 60)); fgBrush = WpfTheme.Red; }
            else if (low.Contains("большой подарок")) { bBrush = WpfTheme.Green; bTint = new SolidColorBrush(Color.FromArgb(40, 46, 204, 113)); fgBrush = WpfTheme.Green; }
            else if (low.Contains("обычный подарок")) { bBrush = WpfTheme.Blue; bTint = new SolidColorBrush(Color.FromArgb(40, 74, 163, 255)); fgBrush = WpfTheme.Blue; }
            else if (low.Contains("маленький подарок")) { bBrush = WpfTheme.Amber; bTint = WpfTheme.AmberDark; fgBrush = WpfTheme.Amber; }
            else if (low.Contains("скромный подарок")) { bBrush = WpfTheme.TextSecondary; bTint = WpfTheme.BgCardAlt; fgBrush = WpfTheme.TextSecondary; }

            // Crisp vector icon inside the rarity frame
            string pathData = isGift
                ? "M20 12v10H4V12M2 7h20v5H2V7zM12 22V7M12 7H7.5a2.5 2.5 0 0 1 0-5C11 2 12 7 12 7zM12 7h4.5a2.5 2.5 0 0 0 0-5C13 2 12 7 12 7z"
                : "M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z M3.27 6.96L12 12.01l8.73-5.05 M12 22.08V12";

            iconBox.BorderBrush = bBrush;
            iconBox.Background = bTint;
            iconBox.Child = new Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = bBrush,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = iconSize,
                Height = iconSize,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return fgBrush;
        }

        private async Task LoadIconIntoImageAsync(Image target, CatalogItem ci)
        {
            if (target == null || ci == null) return;
            try
            {
                BitmapImage bmp = await _iconCache.GetIconAsync(ci.Id, ci.IconPath, ci.FallbackIconPath);
                if (bmp != null) target.Source = bmp;
            }
            catch
            {
            }
        }

        private void RenderTradeBreakdownPlaceholder(string text)
        {
            if (_tradeBreakdownPanel == null) return;
            _tradeBreakdownPanel.Children.Clear();
            _tradeBreakdownPanel.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = WpfTheme.TextMuted,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 10, 4, 4)
            });
        }

        private void RenderTradeBreakdownRows(TradeScanResult scan)
        {
            if (_tradeBreakdownPanel == null) return;
            _tradeBreakdownPanel.Children.Clear();
            if (scan.Lines.Count == 0)
            {
                RenderTradeBreakdownPlaceholder("В блоке «Вы получите» пока нет распознанных предметов.");
                return;
            }

            foreach (TradeLineResult l in scan.Lines)
            {
                TradeLineResult lineItem = l;
                CatalogItem ci = _itemDb.FindByName(lineItem.ItemName);
                SolidColorBrush accent = lineItem.IsMatched ? WpfTheme.Green : WpfTheme.TextMuted;

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var iconImg = new Image { Width = 26, Height = 26, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(iconImg, BitmapScalingMode.HighQuality);
                var iconBox = new Border
                {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(7),
                    Background = ci != null ? ci.RarityTintBrush : WpfTheme.BgCardAlt,
                    BorderBrush = ci != null ? ci.RarityBrush : WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    Child = iconImg
                };
                ApplyTradeIconVisual(iconBox, iconImg, lineItem.ItemName, ci, 15);

                var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                infoStack.Children.Add(new TextBlock
                {
                    Text = string.Format("{0} × {1} шт.", lineItem.ItemName, lineItem.Quantity),
                    Foreground = lineItem.IsMatched ? WpfTheme.TextPrimary : WpfTheme.TextSecondary,
                    FontSize = 12.5,
                    FontWeight = lineItem.IsMatched ? FontWeights.SemiBold : FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                infoStack.Children.Add(new TextBlock
                {
                    Text = lineItem.IsMatched
                        ? string.Format("По прайсу: {0} / шт.", ProfitCalculator.FormatRub(lineItem.UnitPrice))
                        : "Нет в прайс-листе",
                    Foreground = accent,
                    FontSize = 10.5
                });

                FrameworkElement rightEl;
                if (lineItem.IsMatched)
                {
                    rightEl = new TextBlock
                    {
                        Text = ProfitCalculator.FormatRub(lineItem.LineTotal),
                        Foreground = lineItem.LineTotal > 0 ? WpfTheme.Green : WpfTheme.Amber,
                        FontSize = 13.5,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                else
                {
                    var btnQuickAdd = new Button
                    {
                        Content = "+ В прайс",
                        Height = 26,
                        Padding = new Thickness(10, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    btnQuickAdd.Style = (Style)Application.Current.Resources["BtnGhost"];
                    btnQuickAdd.Click += (s, e) =>
                    {
                        _txtTradeNewItem.Text = lineItem.ItemName;
                        _tradeSuggestPopup.IsOpen = false;
                        _txtTradeNewPrice.Focus();
                        _txtTradeNewPrice.SelectAll();
                    };
                    rightEl = btnQuickAdd;
                }

                var bd = new Border
                {
                    Background = lineItem.IsMatched ? new SolidColorBrush(Color.FromArgb(26, 46, 204, 113)) : WpfTheme.BgInput,
                    BorderBrush = lineItem.IsMatched ? new SolidColorBrush(Color.FromArgb(90, 46, 204, 113)) : WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 6, 10, 6),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = row
                };

                Grid.SetColumn(iconBox, 0);
                Grid.SetColumn(infoStack, 2);
                Grid.SetColumn(rightEl, 4);
                row.Children.Add(iconBox);
                row.Children.Add(infoStack);
                row.Children.Add(rightEl);
                _tradeBreakdownPanel.Children.Add(bd);
            }
        }

        private async Task CaptureCoordDelayedAsync(bool isAmountField, Button triggerBtn)
        {
            string orig = triggerBtn.Content.ToString();
            triggerBtn.IsEnabled = false;
            try
            {
                for (int sec = 3; sec >= 1; sec--)
                {
                    triggerBtn.Content = sec + "с...";
                    await Task.Delay(1000);
                }
                NativeMethods.POINT pt;
                if (NativeMethods.GetCursorPos(out pt))
                {
                    if (isAmountField)
                    {
                        _txtTradeAmountX.Text = pt.X.ToString(CultureInfo.InvariantCulture);
                        _txtTradeAmountY.Text = pt.Y.ToString(CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        _txtTradeConfirmX.Text = pt.X.ToString(CultureInfo.InvariantCulture);
                        _txtTradeConfirmY.Text = pt.Y.ToString(CultureInfo.InvariantCulture);
                    }
                    SaveUiToConfig();
                    _lblTradeStatusTitle.Text = string.Format("Координаты «{0}» сохранены: ({1}, {2})",
                        isAmountField ? "Поле суммы" : "Галочка ✓", pt.X, pt.Y);
                }
            }
            finally
            {
                triggerBtn.Content = orig;
                triggerBtn.IsEnabled = true;
            }
        }

        private async Task ExecuteTradeScanAsync(bool applyToGame)
        {
            if (_isTradeScanning) return;
            _isTradeScanning = true;
            SaveUiToConfig();
            _lblTradeStatusTitle.Text = "Сканирую список «Вы получите»...";
            _lblTradeScrollWarn.Text = "";
            _overlayWindow.UpdateTradeStatus("Трейд: распознавание списка...", false);

            try
            {
                var rulesSnapshot = new List<TradePriceRule>(_tradeRules);
                bool scrollLong = _config.TradeScrollLongList;

                TradeScanResult scan = await Task.Run(() => TradeOcrEngine.ScanPrimaryScreen(rulesSnapshot, scrollLong));

                if (!scan.SectionFound)
                {
                    _lblTradeStatusTitle.Text = "Блок «Вы получите» не найден на экране (откройте обмен и убедитесь, что игрок положил предмет).";
                    _lblTradeTotalBanner.Text = "0 ₽";
                    _lblTradeTotalBanner.Foreground = WpfTheme.Amber;
                    _tradeTotalCard.BorderBrush = WpfTheme.Amber;
                    _lblTradeStatsBadge.Text = "Совпало: 0  •  Без цены: 0";
                    RenderTradeBreakdownPlaceholder(scan.RawOcrLines.Count > 0
                        ? "Распознано слева (блок «Вы получите» не найден):\r\n" + string.Join("\r\n", scan.RawOcrLines.ToArray())
                        : "Текст в левой зоне экрана не обнаружен.");
                    _overlayWindow.UpdateTradeStatus("Трейд: блок «Вы получите» не найден", false);
                    _overlayWindow.UpdateTradeScanResult(scan, false);
                    return;
                }

                string totalStr = ProfitCalculator.FormatRub(scan.TotalSum);
                _lblTradeTotalBanner.Text = totalStr;
                _lblTradeTotalBanner.Foreground = scan.TotalSum > 0 ? WpfTheme.Green : WpfTheme.Amber;
                _tradeTotalCard.BorderBrush = scan.TotalSum > 0 ? WpfTheme.Green : WpfTheme.Amber;
                _lblTradeStatsBadge.Text = string.Format("Совпало: {0}  •  Без цены: {1}", scan.MatchedCount, scan.UnmatchedCount);
                _lblTradeScrollWarn.Text = (scan.HasScrollbar && !scrollLong) ? "⚠ Есть скроллбар (>12)" : "";

                RenderTradeBreakdownRows(scan);
                _overlayWindow.UpdateTradeScanResult(scan, applyToGame);

                if (scan.TotalSum > 0 && applyToGame)
                {
                    _lblTradeStatusTitle.Text = string.Format("Посчитано: {0} ({1} поз.). Вписываю сумму и нажимаю ✓...", totalStr, scan.MatchedCount);
                    AppConfig cfgCopy = _config;
                    long total = scan.TotalSum;
                    await Task.Run(() => TradeAutomator.ApplyTradeAmount(total, cfgCopy));
                    _lblTradeStatusTitle.Text = string.Format("Сумма {0} вписана и закреплена ✓ (проверьте предметы и нажмите «Предложить» вручную).", totalStr);
                    _overlayWindow.UpdateTradeStatus(string.Format("Трейд ✓ {0} ({1} поз.{2})",
                        totalStr, scan.MatchedCount, scan.UnmatchedCount > 0 ? ", +" + scan.UnmatchedCount + " без цены" : ""), true);
                    TradeHistoryStorage.RecordScan(_tradeHistory, scan, true);
                    RebuildTradeHistoryUi();
                }
                else
                {
                    _lblTradeStatusTitle.Text = string.Format("Расчёт завершён: {0} (совпало: {1}, без цены: {2}).", totalStr, scan.MatchedCount, scan.UnmatchedCount);
                    _overlayWindow.UpdateTradeStatus(string.Format("Трейд: {0} ({1} поз.{2})",
                        totalStr, scan.MatchedCount, scan.UnmatchedCount > 0 ? ", +" + scan.UnmatchedCount + " без цены" : ""), scan.TotalSum > 0);
                    if (scan.TotalSum > 0)
                    {
                        TradeHistoryStorage.RecordScan(_tradeHistory, scan, false);
                        RebuildTradeHistoryUi();
                    }
                }
            }
            catch (Exception ex)
            {
                _lblTradeStatusTitle.Text = "Ошибка оценки обмена: " + ex.Message;
                _overlayWindow.UpdateTradeStatus("Трейд ошибка: " + ex.Message, false);
            }
            finally
            {
                _isTradeScanning = false;
            }
        }

        private void SwitchTradeRightTab(bool showHistory)
        {
            if (_tradeBreakdownScroll == null || _tradeHistoryContainer == null) return;
            _tradeBreakdownScroll.Visibility = showHistory ? Visibility.Collapsed : Visibility.Visible;
            _tradeHistoryContainer.Visibility = showHistory ? Visibility.Visible : Visibility.Collapsed;
            _lblTradeScrollWarn.Visibility = showHistory ? Visibility.Collapsed : Visibility.Visible;
            _btnClearTradeHistory.Visibility = showHistory ? Visibility.Visible : Visibility.Collapsed;

            _btnTabTradeCurrent.Style = (Style)Application.Current.Resources[showHistory ? "BtnGhost" : "BtnAmber"];
            _btnTabTradeHistory.Style = (Style)Application.Current.Resources[showHistory ? "BtnAmber" : "BtnGhost"];
        }

        private void RebuildTradeHistoryUi()
        {
            if (_tradeHistoryPanel == null) return;
            _tradeHistoryPanel.Children.Clear();
            if (_btnTabTradeHistory != null)
                _btnTabTradeHistory.Content = string.Format("История ({0})", _tradeHistory.Count);

            long grandTotal = 0;
            int appliedCount = 0;
            foreach (TradeHistoryEntry e in _tradeHistory)
            {
                grandTotal += e.TotalSum;
                if (e.AppliedToGame) appliedCount++;
            }
            if (_lblTradeHistoryStats != null)
            {
                _lblTradeHistoryStats.Text = string.Format("Сделок: {0} (вписано ✓: {1})  •  Сумма: {2}",
                    _tradeHistory.Count, appliedCount, ProfitCalculator.FormatRub(grandTotal));
            }

            if (_tradeHistory.Count == 0)
            {
                _tradeHistoryPanel.Children.Add(new TextBlock
                {
                    Text = "История обменов пока пуста. Каждая оценка по F3 (или кнопке расчёта) с ненулевой суммой автоматически сохраняется сюда.",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 10, 4, 4)
                });
                return;
            }

            foreach (TradeHistoryEntry item in _tradeHistory)
            {
                TradeHistoryEntry entry = item;
                var cardStack = new StackPanel();

                var topRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var lblTime = new TextBlock
                {
                    Text = entry.Timestamp.ToString("dd.MM HH:mm:ss", CultureInfo.InvariantCulture),
                    Foreground = WpfTheme.TextMuted,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11.5,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var badge = new Border
                {
                    Background = entry.AppliedToGame ? new SolidColorBrush(Color.FromArgb(40, 46, 204, 113)) : WpfTheme.BgCardAlt,
                    BorderBrush = entry.AppliedToGame ? WpfTheme.Green : WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 1, 6, 1),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = entry.AppliedToGame ? "✓ Вписано" : "Расчёт",
                        Foreground = entry.AppliedToGame ? WpfTheme.Green : WpfTheme.TextSecondary,
                        FontSize = 10,
                        FontWeight = FontWeights.Bold
                    }
                };
                var lblSum = new TextBlock
                {
                    Text = ProfitCalculator.FormatRub(entry.TotalSum),
                    Foreground = entry.AppliedToGame ? WpfTheme.Green : WpfTheme.Amber,
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var btnDel = new Button
                {
                    Content = "✕",
                    Width = 22,
                    Height = 22,
                    Padding = new Thickness(0),
                    FontSize = 10.5,
                    Foreground = WpfTheme.TextMuted
                };
                btnDel.Style = (Style)Application.Current.Resources["BtnGhost"];
                btnDel.Click += (s, e) =>
                {
                    _tradeHistory.Remove(entry);
                    TradeHistoryStorage.Save(_tradeHistory);
                    RebuildTradeHistoryUi();
                };

                Grid.SetColumn(lblTime, 0);
                Grid.SetColumn(badge, 2);
                Grid.SetColumn(lblSum, 4);
                Grid.SetColumn(btnDel, 6);
                topRow.Children.Add(lblTime);
                topRow.Children.Add(badge);
                topRow.Children.Add(lblSum);
                topRow.Children.Add(btnDel);

                var lblItems = new TextBlock
                {
                    Text = entry.ItemsSummary,
                    Foreground = WpfTheme.TextPrimary,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap
                };

                cardStack.Children.Add(topRow);
                cardStack.Children.Add(lblItems);

                _tradeHistoryPanel.Children.Add(new Border
                {
                    Background = WpfTheme.BgInput,
                    BorderBrush = WpfTheme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 7, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = cardStack
                });
            }
        }

        private Grid BuildSettingsCalcPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Calc
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Overlay & Hotkeys
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // API & DB

            // 1. Offline Calculator
            var calcStack = new StackPanel();
            calcStack.Children.Add(new TextBlock { Text = "КАЛЬКУЛЯТОР ОПТОВОЙ СДЕЛКИ", Foreground = WpfTheme.Amber, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });

            var calcIn = CreateEqual4ColumnGrid();
            calcIn.Margin = new Thickness(0, 0, 0, 12);
            _txtCalcAmt = new TextBox { Text = "50" };
            _txtCalcLotPrice = new TextBox { Text = "1433333" };
            _txtCalcRetail = new TextBox { Text = "37000" };
            _txtCalcComm = new TextBox { Text = "5.0" };
            TextChangedEventHandler calcChanged = (s, e) => UpdateStandaloneCalculator();
            _txtCalcAmt.TextChanged += calcChanged; _txtCalcLotPrice.TextChanged += calcChanged;
            _txtCalcRetail.TextChanged += calcChanged; _txtCalcComm.TextChanged += calcChanged;

            var c1 = WpfTheme.CreateField("Кол-во в лоте (шт)", _txtCalcAmt); Grid.SetColumn(c1, 0);
            var c2 = WpfTheme.CreateField("Цена лота (₽)", _txtCalcLotPrice); Grid.SetColumn(c2, 2);
            var c3 = WpfTheme.CreateField("Продажа 1 шт (₽)", _txtCalcRetail); Grid.SetColumn(c3, 4);
            var c4 = WpfTheme.CreateField("Комиссия (%)", _txtCalcComm); Grid.SetColumn(c4, 6);
            calcIn.Children.Add(c1); calcIn.Children.Add(c2); calcIn.Children.Add(c3); calcIn.Children.Add(c4);

            var tiles = new Grid();
            for (int i = 0; i < 3; i++)
            {
                tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 2) tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            }
            tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            tiles.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _lblCalcBuyUnit = AddCalcTile(tiles, 0, 0, "ЗАКУПКА ЗА 1 ШТ", WpfTheme.TextPrimary);
            _lblCalcGross = AddCalcTile(tiles, 2, 0, "ГРЯЗНАЯ ВЫРУЧКА", WpfTheme.TextPrimary);
            _lblCalcFee = AddCalcTile(tiles, 4, 0, "КОМИССИЯ АУКЦИОНА", WpfTheme.Amber);
            _lblCalcNetRev = AddCalcTile(tiles, 0, 2, "ЧИСТАЯ ВЫРУЧКА", WpfTheme.TextPrimary);
            _lblCalcProfit = AddCalcTile(tiles, 2, 2, "ЧИСТАЯ ВЫГОДА И ROI", WpfTheme.Green);
            _lblCalcBreakEven = AddCalcTile(tiles, 4, 2, "БЕЗУБЫТОК (МИН. ПРОДАЖА)", WpfTheme.Blue);

            calcStack.Children.Add(calcIn); calcStack.Children.Add(tiles);
            var cardCalc = WpfTheme.CreateCard(calcStack, 16);
            cardCalc.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardCalc, 0);
            page.Children.Add(cardCalc);

            // 2. Overlay & Hotkeys
            var ovlStack = new StackPanel();
            ovlStack.Children.Add(new TextBlock { Text = "ИГРОВОЙ ОВЕРЛЕЙ И ГОРЯЧИЕ КЛАВИШИ", Foreground = WpfTheme.Amber, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });

            var ovlRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            ovlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(175) });
            ovlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ovlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            ovlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });

            var lblOp = new TextBlock { Text = "Прозрачность HUD:", Foreground = WpfTheme.TextPrimary, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            _sliderOpacity = new Slider { Minimum = 45, Maximum = 100, TickFrequency = 5, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            _lblOpacityValue = new TextBlock { Text = "88%", Foreground = WpfTheme.Amber, FontSize = 15, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _sliderOpacity.ValueChanged += (s, e) =>
            {
                int v = (int)Math.Round(_sliderOpacity.Value);
                _lblOpacityValue.Text = v + "%";
                if (!_loadingUi) { _config.OverlayOpacityPct = v; _config.Save(); _overlayWindow.ApplyOpacity(); }
            };
            var btnOvl = new Button { Content = "◱  Открыть оверлей (F10)", Height = 34 };
            btnOvl.Style = (Style)Application.Current.Resources["BtnAmber"];
            btnOvl.Click += (s, e) => EnterOverlayMode();

            Grid.SetColumn(lblOp, 0); Grid.SetColumn(_sliderOpacity, 1); Grid.SetColumn(_lblOpacityValue, 2); Grid.SetColumn(btnOvl, 3);
            ovlRow.Children.Add(lblOp); ovlRow.Children.Add(_sliderOpacity); ovlRow.Children.Add(_lblOpacityValue); ovlRow.Children.Add(btnOvl);
            ovlStack.Children.Add(ovlRow);
            ovlStack.Children.Add(new TextBlock
            {
                Text = "F4 Автопиар в чате  •  F6 Авто-выставление  •  F7 / F8 Точки  •  F9 Стоп всего  •  F10 Оверлей  •  F11 Сквозь клики",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12
            });
            var cardOvl = WpfTheme.CreateCard(ovlStack, 16);
            cardOvl.Margin = new Thickness(0, 0, 0, 12);
            Grid.SetRow(cardOvl, 1);
            page.Children.Add(cardOvl);

            // 3. Technical API & DB Settings (cleanly tucked here)
            var apiStack = new StackPanel();
            apiStack.Children.Add(new TextBlock { Text = "ТЕХНИЧЕСКИЕ НАСТРОЙКИ (API, ТОКЕН, КОМИССИЯ, БАЗА ПРЕДМЕТОВ)", Foreground = WpfTheme.TextSecondary, FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });

            var r1 = CreateEqual4ColumnGrid();
            r1.Margin = new Thickness(0, 0, 0, 12);
            _cmbApiEnv = new ComboBox();
            _cmbApiEnv.Items.Add("Production (eapi.stalcraft.net)");
            _cmbApiEnv.Items.Add("Demo (dapi.stalcraft.net)");
            _cmbApiEnv.SelectionChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };

            _cmbApiRegion = new ComboBox();
            _cmbApiRegion.Items.Add("RU"); _cmbApiRegion.Items.Add("EU"); _cmbApiRegion.Items.Add("NA"); _cmbApiRegion.Items.Add("SEA");
            _cmbApiRegion.SelectionChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };

            _txtScanCommission = new TextBox();
            _txtScanCommission.TextChanged += (s, e) => { if (!_loadingUi) { SaveUiToConfig(); UpdateMathBarFromConfig(); } };

            _txtScanMinProfit = new TextBox();
            _txtScanMinProfit.TextChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };

            var a1 = WpfTheme.CreateField("Сервер API", _cmbApiEnv); Grid.SetColumn(a1, 0);
            var a2 = WpfTheme.CreateField("Регион", _cmbApiRegion); Grid.SetColumn(a2, 2);
            var a3 = WpfTheme.CreateField("Комиссия аукциона (%)", _txtScanCommission); Grid.SetColumn(a3, 4);
            var a4 = WpfTheme.CreateField("Мин. выгода фильтр (₽)", _txtScanMinProfit); Grid.SetColumn(a4, 6);
            r1.Children.Add(a1); r1.Children.Add(a2); r1.Children.Add(a3); r1.Children.Add(a4);

            var r2 = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            _txtBearerToken = new TextBox(); _txtBearerToken.TextChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _txtClientId = new TextBox(); _txtClientId.TextChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _txtClientSecret = new PasswordBox(); _txtClientSecret.PasswordChanged += (s, e) => { if (!_loadingUi) SaveUiToConfig(); };
            _btnGetToken = new Button { Content = "Обновить токен" };
            _btnGetToken.Click += async (s, e) => await ExecuteOAuthTokenAsync();
            _btnUpdateDb = new Button { Content = string.Format("Обновить базу ({0})", _itemDb.Count) };
            _btnUpdateDb.Style = (Style)Application.Current.Resources["BtnBlue"];
            _btnUpdateDb.Click += async (s, e) => await DownloadItemDatabaseAsync();

            var b1 = WpfTheme.CreateField("Bearer Token", _txtBearerToken); Grid.SetColumn(b1, 0);
            var b2 = WpfTheme.CreateField("Client ID", _txtClientId); Grid.SetColumn(b2, 2);
            var b3 = WpfTheme.CreateField("Client Secret", _txtClientSecret); Grid.SetColumn(b3, 4);
            var b4 = WpfTheme.CreateField("Токен", _btnGetToken); Grid.SetColumn(b4, 6);
            var b5 = WpfTheme.CreateField("База предметов", _btnUpdateDb); Grid.SetColumn(b5, 8);
            r2.Children.Add(b1); r2.Children.Add(b2); r2.Children.Add(b3); r2.Children.Add(b4); r2.Children.Add(b5);

            var r3 = new Grid();
            r3.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            r3.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            r3.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _txtManualItemId = new TextBox();
            _txtManualItemId.TextChanged += (s, e) =>
            {
                if (_loadingUi) return;
                SaveUiToConfig();
                RefreshSelectedItemPreview();
            };
            _lblApiStatus = new TextBlock
            {
                Text = "Токен уже подключён. Сезонные подарки EXBO пока не добавило в публичную БД (Issue #38), но при наличии ID их можно добавить через «+ Свой ID».",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 4)
            };
            var m1 = WpfTheme.CreateField("Текущий Item ID (вручную)", _txtManualItemId); Grid.SetColumn(m1, 0);
            Grid.SetColumn(_lblApiStatus, 2);
            r3.Children.Add(m1); r3.Children.Add(_lblApiStatus);

            apiStack.Children.Add(r1); apiStack.Children.Add(r2); apiStack.Children.Add(r3);
            var cardApi = WpfTheme.CreateCard(apiStack, 16);
            Grid.SetRow(cardApi, 2);
            page.Children.Add(cardApi);

            return page;
        }

        private TextBlock AddCalcTile(Grid parent, int col, int row, string caption, Brush accent)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = caption, Foreground = WpfTheme.TextMuted, FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var val = new TextBlock { Text = "—", Foreground = accent, FontSize = 16, FontWeight = FontWeights.Bold };
            sp.Children.Add(val);
            var bd = WpfTheme.CreateCard(sp, 11, "#0B0E14", "#222B3B");
            Grid.SetColumn(bd, col); Grid.SetRow(bd, row);
            parent.Children.Add(bd);
            return val;
        }

        private static Grid CreateEqual4ColumnGrid()
        {
            var g = new Grid();
            for (int i = 0; i < 4; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 3) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            }
            return g;
        }

        private void SwitchPage(int idx)
        {
            if (idx < 0 || idx >= _pages.Length) return;
            for (int i = 0; i < _pages.Length; i++)
            {
                bool active = i == idx;
                _navBorders[i].Background = active ? WpfTheme.AmberDark : Brushes.Transparent;
                _navBorders[i].BorderBrush = active ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4D3B18")) : Brushes.Transparent;
                _navIndicators[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                _navLabels[i].Foreground = active ? WpfTheme.Gold : WpfTheme.TextSecondary;
                _pages[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_suggestPopup != null) _suggestPopup.IsOpen = false;
        }

        private void BindConfigToUi()
        {
            _loadingUi = true;
            try
            {
                _txtSearchItem.Text = "";
                _lblSearchPlaceholder.Visibility = Visibility.Visible;
                _txtManualItemId.Text = _config.ScanItemId ?? "dm6l2";
                int qIdx = _config.ScanQualityFilter + 1;
                _cmbQualityFilter.SelectedIndex = (qIdx >= 0 && qIdx < _cmbQualityFilter.Items.Count) ? qIdx : 0;

                _txtScanMinAmount.Text = _config.ScanMinAmount.ToString(CultureInfo.InvariantCulture);
                _txtScanMinUnitPrice.Text = _config.ScanMinUnitPrice.ToString("0", CultureInfo.InvariantCulture);
                _txtScanRetail.Text = _config.ScanRetailPrice.ToString("0", CultureInfo.InvariantCulture);
                _txtScanCommission.Text = _config.ScanCommissionPct.ToString("0.0", CultureInfo.InvariantCulture);
                _txtScanMinProfit.Text = _config.ScanMinProfit.ToString("0", CultureInfo.InvariantCulture);
                _chkAutoRetail.IsChecked = _config.ScanAutoRetail;
                _txtScanRetail.IsEnabled = !_config.ScanAutoRetail;
                _chkOnlyBuyout.IsChecked = _config.ScanOnlyBuyout;
                _txtScanInterval.Text = _config.ScanIntervalSec.ToString(CultureInfo.InvariantCulture);
                _chkScanSound.IsChecked = _config.ScanSoundAlert;

                _txtSendX.Text = _config.SendX.ToString(CultureInfo.InvariantCulture);
                _txtSendY.Text = _config.SendY.ToString(CultureInfo.InvariantCulture);
                _txtOkX.Text = _config.OkX.ToString(CultureInfo.InvariantCulture);
                _txtOkY.Text = _config.OkY.ToString(CultureInfo.InvariantCulture);
                _txtOkDelaySec.Text = _config.OkDelaySec.ToString("0.0", CultureInfo.InvariantCulture);
                _txtCycleDelaySec.Text = _config.CycleDelaySec.ToString("0.0", CultureInfo.InvariantCulture);
                _txtMaxCycles.Text = _config.MaxCycles.ToString(CultureInfo.InvariantCulture);

                _chkTopMost.IsChecked = _config.TopMost;
                _chkHotkeys.IsChecked = _config.HotkeysEnabled;
                _chkJitter.IsChecked = _config.UseJitter;
                Topmost = _config.TopMost;

                _cmbApiEnv.SelectedIndex = _config.ApiUseProduction ? 0 : 1;
                int rIdx = _cmbApiRegion.Items.IndexOf(_config.ApiRegion);
                _cmbApiRegion.SelectedIndex = rIdx >= 0 ? rIdx : 0;
                _txtBearerToken.Text = _config.ApiBearerToken ?? "";
                _txtClientId.Text = _config.ApiClientId ?? "";
                _txtClientSecret.Password = _config.ApiClientSecret ?? "";

                _txtChatMessage.Text = _config.ChatMessageText ?? "";
                _txtChatCooldownSec.Text = _config.ChatCooldownSec.ToString("0.0", CultureInfo.InvariantCulture);
                _txtChatOpenDelayMs.Text = _config.ChatOpenDelayMs.ToString(CultureInfo.InvariantCulture);
                _txtChatPasteDelayMs.Text = _config.ChatPasteDelayMs.ToString(CultureInfo.InvariantCulture);
                _txtChatMaxMessages.Text = _config.ChatMaxMessages.ToString(CultureInfo.InvariantCulture);
                _chkChatUseClipboard.IsChecked = _config.ChatUseClipboard;
                _chkChatRotateLines.IsChecked = _config.ChatRotateLines;
                _chkChatJitter.IsChecked = _config.ChatJitter;
                _chkChatAttachSquad.IsChecked = _config.ChatAttachSquad;
                _txtChatSquadSpaces.Text = _config.ChatSquadSpaces.ToString(CultureInfo.InvariantCulture);
                _txtChatTabDelayMs.Text = _config.ChatTabDelayMs.ToString(CultureInfo.InvariantCulture);
                _txtSquadX.Text = _config.SquadBtnX.ToString(CultureInfo.InvariantCulture);
                _txtSquadY.Text = _config.SquadBtnY.ToString(CultureInfo.InvariantCulture);

                _txtTradeAmountX.Text = _config.TradeAmountX.ToString(CultureInfo.InvariantCulture);
                _txtTradeAmountY.Text = _config.TradeAmountY.ToString(CultureInfo.InvariantCulture);
                _txtTradeConfirmX.Text = _config.TradeConfirmX.ToString(CultureInfo.InvariantCulture);
                _txtTradeConfirmY.Text = _config.TradeConfirmY.ToString(CultureInfo.InvariantCulture);
                _txtTradeStepDelayMs.Text = _config.TradeStepDelayMs.ToString(CultureInfo.InvariantCulture);
                _chkTradeAutoApply.IsChecked = _config.TradeAutoApplySum;
                _chkTradeScrollLong.IsChecked = _config.TradeScrollLongList;

                _sliderOpacity.Value = Math.Max(45, Math.Min(100, _config.OverlayOpacityPct));
                _lblOpacityValue.Text = ((int)_sliderOpacity.Value) + "%";
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private void SaveUiToConfig()
        {
            _config.ScanItemId = _txtManualItemId.Text.Trim();
            CatalogItem curCi = _itemDb.FindById(_config.ScanItemId);
            if (curCi != null) _config.ScanItemName = curCi.PrimaryName;
            _config.ScanQualityFilter = _cmbQualityFilter.SelectedIndex - 1;
            _config.ScanMinAmount = Math.Max(1, ParseInt(_txtScanMinAmount.Text, _config.ScanMinAmount));
            _config.ScanMinUnitPrice = Math.Max(0, ParseDec(_txtScanMinUnitPrice.Text, _config.ScanMinUnitPrice));
            _config.ScanRetailPrice = Math.Max(0, ParseDec(_txtScanRetail.Text, _config.ScanRetailPrice));
            _config.ScanCommissionPct = Math.Max(0, Math.Min(50m, ParseDec(_txtScanCommission.Text, _config.ScanCommissionPct)));
            _config.ScanMinProfit = ParseDec(_txtScanMinProfit.Text, _config.ScanMinProfit);
            _config.ScanAutoRetail = _chkAutoRetail.IsChecked == true;
            _config.ScanOnlyBuyout = _chkOnlyBuyout.IsChecked == true;
            _config.ScanIntervalSec = Math.Max(5, ParseInt(_txtScanInterval.Text, _config.ScanIntervalSec));
            _config.ScanSoundAlert = _chkScanSound.IsChecked == true;

            _config.SendX = Math.Max(0, ParseInt(_txtSendX.Text, _config.SendX));
            _config.SendY = Math.Max(0, ParseInt(_txtSendY.Text, _config.SendY));
            _config.OkX = Math.Max(0, ParseInt(_txtOkX.Text, _config.OkX));
            _config.OkY = Math.Max(0, ParseInt(_txtOkY.Text, _config.OkY));
            _config.OkDelaySec = Math.Max(0.1m, ParseDec(_txtOkDelaySec.Text, _config.OkDelaySec));
            _config.CycleDelaySec = Math.Max(0.5m, ParseDec(_txtCycleDelaySec.Text, _config.CycleDelaySec));
            _config.MaxCycles = Math.Max(0, ParseInt(_txtMaxCycles.Text, _config.MaxCycles));
            _config.TopMost = _chkTopMost.IsChecked == true;
            _config.HotkeysEnabled = _chkHotkeys.IsChecked == true;
            _config.UseJitter = _chkJitter.IsChecked == true;

            _config.ApiUseProduction = _cmbApiEnv.SelectedIndex == 0;
            _config.ApiRegion = _cmbApiRegion.SelectedItem != null ? _cmbApiRegion.SelectedItem.ToString() : "RU";
            _config.ApiBearerToken = _txtBearerToken.Text.Trim();
            _config.ApiClientId = _txtClientId.Text.Trim();
            _config.ApiClientSecret = _txtClientSecret.Password.Trim();

            _config.ChatMessageText = _txtChatMessage.Text;
            _config.ChatCooldownSec = Math.Max(1.0m, ParseDec(_txtChatCooldownSec.Text, _config.ChatCooldownSec));
            _config.ChatOpenDelayMs = Math.Max(30, ParseInt(_txtChatOpenDelayMs.Text, _config.ChatOpenDelayMs));
            _config.ChatPasteDelayMs = Math.Max(30, ParseInt(_txtChatPasteDelayMs.Text, _config.ChatPasteDelayMs));
            _config.ChatMaxMessages = Math.Max(0, ParseInt(_txtChatMaxMessages.Text, _config.ChatMaxMessages));
            _config.ChatUseClipboard = _chkChatUseClipboard.IsChecked == true;
            _config.ChatRotateLines = _chkChatRotateLines.IsChecked == true;
            _config.ChatJitter = _chkChatJitter.IsChecked == true;
            _config.ChatAttachSquad = _chkChatAttachSquad.IsChecked == true;
            _config.ChatSquadSpaces = Math.Max(0, Math.Min(50, ParseInt(_txtChatSquadSpaces.Text, _config.ChatSquadSpaces)));
            _config.ChatTabDelayMs = Math.Max(50, ParseInt(_txtChatTabDelayMs.Text, _config.ChatTabDelayMs));
            _config.SquadBtnX = Math.Max(0, ParseInt(_txtSquadX.Text, _config.SquadBtnX));
            _config.SquadBtnY = Math.Max(0, ParseInt(_txtSquadY.Text, _config.SquadBtnY));

            _config.TradeAmountX = Math.Max(0, ParseInt(_txtTradeAmountX.Text, _config.TradeAmountX));
            _config.TradeAmountY = Math.Max(0, ParseInt(_txtTradeAmountY.Text, _config.TradeAmountY));
            _config.TradeConfirmX = Math.Max(0, ParseInt(_txtTradeConfirmX.Text, _config.TradeConfirmX));
            _config.TradeConfirmY = Math.Max(0, ParseInt(_txtTradeConfirmY.Text, _config.TradeConfirmY));
            _config.TradeStepDelayMs = Math.Max(40, ParseInt(_txtTradeStepDelayMs.Text, _config.TradeStepDelayMs));
            _config.TradeAutoApplySum = _chkTradeAutoApply.IsChecked == true;
            _config.TradeScrollLongList = _chkTradeScrollLong.IsChecked == true;

            _config.Save();
        }

        private async void RefreshSelectedItemPreview()
        {
            string id = _config.ScanItemId;
            CatalogItem ci = _itemDb.FindById(id);
            string displayTitle = ci != null ? ci.PrimaryName : (string.IsNullOrEmpty(_config.ScanItemName) ? id : _config.ScanItemName);

            int? qlt = _config.ScanQualityFilter >= 0 ? (int?)_config.ScanQualityFilter : null;
            string rankColor = ci != null ? ci.RankColor : "";
            SolidColorBrush brush = RarityPalette.GetBrush(qlt, rankColor);
            SolidColorBrush tint = RarityPalette.GetTintBrush(qlt, rankColor);

            _lblSelectedItemName.Text = displayTitle;
            _lblSelectedItemName.Foreground = brush;
            _selectedItemIconBorder.BorderBrush = brush;
            _selectedItemIconBorder.Background = tint;
            _selectedRarityBadge.Background = tint;
            _lblSelectedRarity.Foreground = brush;
            _lblSelectedRarity.Text = qlt.HasValue ? ProfitCalculator.FormatQuality(qlt) : (ci != null && !string.IsNullOrEmpty(ci.RankLabelRu) ? ci.RankLabelRu : "Любая редкость");
            _lblSelectedItemIdTag.Text = "ID: " + id;

            BitmapImage cached = _iconCache.TryGetMemoryOrDisk(id);
            _selectedItemIcon.Source = cached;
            if (cached == null && ci != null)
            {
                BitmapImage loaded = await _iconCache.GetIconAsync(ci.Id, ci.IconPath, ci.FallbackIconPath);
                if (loaded != null && string.Equals(_config.ScanItemId, ci.Id, StringComparison.OrdinalIgnoreCase))
                    _selectedItemIcon.Source = loaded;
            }
        }

        private void AddCustomUserItem()
        {
            string cid = _txtCustomId.Text.Trim();
            string cname = _txtCustomName.Text.Trim();
            if (string.IsNullOrEmpty(cid)) return;

            string[] colors = { "DEFAULT", "RANK_NEWBIE", "RANK_STALKER", "RANK_VETERAN", "RANK_MASTER", "RANK_LEGEND" };
            int idx = Math.Max(0, Math.Min(colors.Length - 1, _cmbCustomRarity.SelectedIndex));
            _itemDb.AddCustomItem(cid, cname, colors[idx]);
            _lblSideDb.Text = string.Format("Предметов в базе: {0}", _itemDb.Count);

            _loadingUi = true;
            _txtManualItemId.Text = cid;
            _txtSearchItem.Text = string.IsNullOrEmpty(cname) ? cid : cname;
            _loadingUi = false;
            _customIdBar.Visibility = Visibility.Collapsed;
            SaveUiToConfig();
            RefreshSelectedItemPreview();
        }

        private async void OnSearchTextChanged(object sender, EventArgs e)
        {
            if (_lblSearchPlaceholder != null)
                _lblSearchPlaceholder.Visibility = string.IsNullOrEmpty(_txtSearchItem.Text) ? Visibility.Visible : Visibility.Collapsed;

            if (_catalogOpen)
            {
                await RefreshCatalogBrowserAsync();
                return;
            }

            if (_loadingUi || _suggestPopup == null) return;
            string q = _txtSearchItem.Text.Trim();
            if (!_txtSearchItem.IsKeyboardFocused || _itemDb.Count == 0 || q.Length < 1)
            {
                _suggestPopup.IsOpen = false;
                return;
            }

            List<CatalogItem> hits = _itemDb.Search(q, 120);
            if (hits.Count == 0)
            {
                _suggestPopup.IsOpen = false;
                return;
            }

            foreach (CatalogItem item in hits)
            {
                if (item.IconImage == null)
                    item.IconImage = _iconCache.TryGetMemoryOrDisk(item.Id);
            }

            _lstSuggest.ItemsSource = hits;
            _lstSuggest.Width = Math.Max(520, _txtSearchItem.ActualWidth + 90);
            _suggestPopup.IsOpen = true;

            // Load first 30 missing dropdown icons in parallel
            var iconTasks = new List<Task<bool>>();
            for (int i = 0; i < hits.Count && i < 30; i++)
            {
                CatalogItem item = hits[i];
                if (item.IconImage == null)
                    iconTasks.Add(LoadCatalogItemIconAsync(item));
            }
            if (iconTasks.Count > 0)
            {
                bool[] res = await Task.WhenAll(iconTasks);
                if (_suggestPopup.IsOpen && Array.Exists(res, x => x))
                    _lstSuggest.Items.Refresh();
            }
        }

        private async void OnSuggestChosen(object sender, EventArgs e)
        {
            var chosen = _lstSuggest.SelectedItem as CatalogItem;
            if (chosen == null) return;
            _suggestPopup.IsOpen = false;
            await SelectCatalogItemAndScanAsync(chosen);
        }

        private async void ToggleCatalogView(bool open)
        {
            _catalogOpen = open;
            _suggestPopup.IsOpen = false;
            _tableCard.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
            _catalogCard.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (open) _btnCatalogToggle.Style = (Style)Application.Current.Resources["BtnAmber"];
            else _btnCatalogToggle.ClearValue(StyleProperty);
            if (open) await RefreshCatalogBrowserAsync();
        }

        private async Task RefreshCatalogBrowserAsync()
        {
            if (!_catalogOpen) return;
            string q = _txtSearchItem.Text.Trim();
            string cat = _cmbCatalogCategory.SelectedItem != null ? _cmbCatalogCategory.SelectedItem.ToString() : "Все";
            string rank = _cmbCatalogRank.SelectedItem != null ? _cmbCatalogRank.SelectedItem.ToString() : "Все цвета";

            List<CatalogItem> items = _itemDb.Search(q, 2500, cat, rank);
            foreach (CatalogItem item in items)
            {
                if (item.IconImage == null)
                    item.IconImage = _iconCache.TryGetMemoryOrDisk(item.Id);
            }
            _lstCatalog.ItemsSource = items;
            _lblCatalogCount.Text = string.Format("Показано: {0} из {1} товаров (нажмите на любой товар)", items.Count, _itemDb.Count);

            var iconTasks = new List<Task<bool>>();
            for (int i = 0; i < items.Count && i < 40; i++)
            {
                CatalogItem item = items[i];
                if (item.IconImage == null)
                    iconTasks.Add(LoadCatalogItemIconAsync(item));
            }
            if (iconTasks.Count > 0)
            {
                bool[] res = await Task.WhenAll(iconTasks);
                if (_catalogOpen && Array.Exists(res, x => x))
                    _lstCatalog.Items.Refresh();
            }
        }

        private async Task<bool> LoadCatalogItemIconAsync(CatalogItem item)
        {
            BitmapImage bmp = await _iconCache.GetIconAsync(item.Id, item.IconPath, item.FallbackIconPath);
            if (bmp != null)
            {
                item.IconImage = bmp;
                return true;
            }
            return false;
        }

        private static ListBoxItem FindAncestorListBoxItem(DependencyObject current)
        {
            while (current != null)
            {
                var lbi = current as ListBoxItem;
                if (lbi != null) return lbi;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private async Task SelectCatalogItemAndScanAsync(CatalogItem chosen)
        {
            _loadingUi = true;
            _txtManualItemId.Text = chosen.Id;
            _txtSearchItem.Text = "";
            _lblSearchPlaceholder.Visibility = Visibility.Visible;
            if (!string.Equals(chosen.Id, "dm6l2", StringComparison.OrdinalIgnoreCase))
            {
                if (_txtScanMinUnitPrice.Text.Trim() == "20000")
                    _txtScanMinUnitPrice.Text = "0";
                _txtScanMinAmount.Text = "1";
                _chkAutoRetail.IsChecked = true;
                _txtScanRetail.IsEnabled = false;
                _cmbQualityFilter.SelectedIndex = 0;
            }
            else
            {
                if (_txtScanMinUnitPrice.Text.Trim() == "0")
                    _txtScanMinUnitPrice.Text = "20000";
                _txtScanMinAmount.Text = "50";
                _chkAutoRetail.IsChecked = false;
                _txtScanRetail.IsEnabled = true;
            }
            _config.ScanItemName = chosen.PrimaryName;
            _loadingUi = false;

            if (_catalogOpen) ToggleCatalogView(false);
            SaveUiToConfig();
            RefreshSelectedItemPreview();
            UpdateMathBarFromConfig();
            await ExecuteSingleScanAsync();
        }

        private async Task ExecuteSingleScanAsync()
        {
            if (_isScanning) return;
            SaveUiToConfig();

            string itemId = _config.ScanItemId;
            if (string.IsNullOrEmpty(itemId))
            {
                List<CatalogItem> found = _itemDb.Search(_config.ScanItemName, 1);
                if (found.Count > 0)
                {
                    itemId = found[0].Id;
                    _txtManualItemId.Text = itemId;
                }
            }

            if (string.IsNullOrEmpty(itemId))
            {
                _lblLotMathBar.Text = "Выберите товар в поиске (напр. Протоартефакт) перед сканированием.";
                _lblLotMathBar.Foreground = WpfTheme.Amber;
                return;
            }

            _isScanning = true;
            _btnScanNow.IsEnabled = false;
            _btnScanNow.Content = "Поиск лотов...";
            _suggestPopup.IsOpen = false;

            try
            {
                CatalogItem ci = _itemDb.FindById(itemId);
                string itemName = ci != null ? ci.PrimaryName : (string.IsNullOrEmpty(_config.ScanItemName) ? itemId : _config.ScanItemName);

                List<ProfitAnalysis> results = await ScanItemInternalAsync(
                    itemId, itemName, _config.ScanMinAmount, _config.ScanMinUnitPrice, _config.ScanRetailPrice,
                    _config.ScanCommissionPct, _config.ScanAutoRetail, _config.ScanOnlyBuyout, _config.ScanQualityFilter);

                RenderScanResults(results, _config.ScanMinProfit, itemName);
            }
            catch (Exception ex)
            {
                _lblLotMathBar.Text = "Ошибка сканирования: " + ex.Message;
                _lblLotMathBar.Foreground = WpfTheme.Red;
            }
            finally
            {
                _isScanning = false;
                _btnScanNow.IsEnabled = true;
                _btnScanNow.Content = "🔍  Найти лоты";
            }
        }

        private async Task ExecuteWatchlistScanAsync()
        {
            if (_isScanning || _watchlist.Count == 0) return;

            _isScanning = true;
            _btnScanWatchlist.IsEnabled = false;
            var aggregated = new List<ProfitAnalysis>();

            try
            {
                using (var gate = new SemaphoreSlim(4))
                {
                    var tasks = new List<Task<List<ProfitAnalysis>>>();
                    foreach (WatchlistEntry entry in _watchlist)
                    {
                        WatchlistEntry localEntry = entry;
                        tasks.Add(Task.Run(async () =>
                        {
                            await gate.WaitAsync().ConfigureAwait(false);
                            try
                            {
                                return await ScanItemInternalAsync(
                                    localEntry.ItemId, localEntry.ItemName, localEntry.MinAmount, localEntry.MinUnitPrice,
                                    localEntry.RetailPrice, localEntry.CommissionPercent,
                                    localEntry.AutoRetailFrom1x, _config.ScanOnlyBuyout, localEntry.QualityFilter).ConfigureAwait(false);
                            }
                            finally
                            {
                                gate.Release();
                            }
                        }));
                    }

                    List<ProfitAnalysis>[] parts = await Task.WhenAll(tasks);
                    foreach (List<ProfitAnalysis> part in parts)
                    {
                        if (part != null) aggregated.AddRange(part);
                    }
                }

                aggregated.Sort((a, b) => b.NetProfit.CompareTo(a.NetProfit));
                RenderScanResults(aggregated, _config.ScanMinProfit, "Сохранённые (" + _watchlist.Count + ")");
            }
            catch (Exception ex)
            {
                _lblLotMathBar.Text = "Ошибка проверки списка: " + ex.Message;
                _lblLotMathBar.Foreground = WpfTheme.Red;
            }
            finally
            {
                _isScanning = false;
                _btnScanWatchlist.IsEnabled = true;
            }
        }

        private async Task<List<ProfitAnalysis>> ScanItemInternalAsync(
            string itemId, string itemName, int minAmount, decimal minUnitPrice,
            decimal manualRetail, decimal commissionPct,
            bool autoRetailFrom1x, bool onlyBuyout, int qualityFilter)
        {
            LotsFetchResult fetched = await _apiClient.FetchAuctionLotsAsync(
                _config.ApiUseProduction, _config.ApiRegion, itemId, _config.ApiBearerToken, 2000,
                (loadedNow, totalExp) => Dispatcher.BeginInvoke((Action)(() =>
                {
                    _lblLotMathBar.Text = string.Format("Загрузка лотов {0}: {1} из ~{2}...", itemName, loadedNow, totalExp);
                    _lblLotMathBar.Foreground = WpfTheme.Amber;
                })));

            if (!fetched.Success)
            {
                if (fetched.StatusCode == 401)
                    throw new InvalidOperationException("HTTP 401: проверьте Bearer Token во вкладке «Калькулятор и Настройки».");
                throw new InvalidOperationException(fetched.ErrorMessage ?? "Ошибка запроса API");
            }

            bool anyHasQuality = false;
            foreach (AuctionLot lot in fetched.Lots)
            {
                if (lot.Quality.HasValue) { anyHasQuality = true; break; }
            }

            decimal effectiveRetail = manualRetail;
            if (autoRetailFrom1x)
            {
                decimal best1x = decimal.MaxValue;
                foreach (AuctionLot lot in fetched.Lots)
                {
                    if (lot.BuyoutPrice <= 0) continue;
                    if (anyHasQuality && qualityFilter >= 0 && (!lot.Quality.HasValue || lot.Quality.Value != qualityFilter)) continue;
                    decimal perUnit = (decimal)lot.BuyoutPrice / Math.Max(1L, lot.Amount);
                    if (minUnitPrice > 0 && perUnit < minUnitPrice) continue;
                    if (lot.Amount == 1 && perUnit < best1x) best1x = perUnit;
                }
                effectiveRetail = best1x < decimal.MaxValue ? best1x : manualRetail;
            }

            var list = new List<ProfitAnalysis>();
            foreach (AuctionLot lot in fetched.Lots)
            {
                if (lot.Amount < minAmount) continue;
                if (onlyBuyout && lot.BuyoutPrice <= 0) continue;
                if (anyHasQuality && qualityFilter >= 0 && (!lot.Quality.HasValue || lot.Quality.Value != qualityFilter)) continue;
                long priceToUse = lot.BuyoutPrice > 0 ? lot.BuyoutPrice : lot.CurrentPrice;
                decimal unitBuy = (decimal)priceToUse / Math.Max(1L, lot.Amount);
                if (minUnitPrice > 0 && unitBuy < minUnitPrice) continue;

                list.Add(ProfitCalculator.Analyze(
                    itemId, itemName, lot.Amount, priceToUse, lot.CurrentPrice,
                    effectiveRetail, commissionPct, lot.EndTime, lot.Quality));
            }

            list.Sort((a, b) => b.NetProfit.CompareTo(a.NetProfit));
            int totalFetched = fetched.Lots.Count;
            int optCount = list.Count;
            Dispatcher.BeginInvoke((Action)(() =>
            {
                _kpiTotalVal.Text = string.Format("{0} / опт: {1}", totalFetched, optCount);
            }));
            return list;
        }

        private void RenderScanResults(List<ProfitAnalysis> allMatching, decimal minProfitFilter, string title)
        {
            _currentRows = new List<LotDisplayRow>();
            int profitableCount = 0;

            foreach (ProfitAnalysis a in allMatching)
            {
                if (a.NetProfit > 0) profitableCount++;
                if (a.NetProfit < minProfitFilter) continue;

                CatalogItem ci = _itemDb.FindById(a.ItemId);
                string rankColor = ci != null ? ci.RankColor : "";
                int? visualQlt = a.Quality;
                string qltLabel;
                if (a.Quality.HasValue)
                {
                    qltLabel = ProfitCalculator.FormatQuality(a.Quality);
                }
                else if (ci != null && !string.IsNullOrEmpty(ci.RankLabelRu) && ci.RankLabelRu != "Разные редкости")
                {
                    qltLabel = ci.RankLabelRu;
                }
                else if (_config.ScanQualityFilter >= 0)
                {
                    visualQlt = _config.ScanQualityFilter;
                    qltLabel = ProfitCalculator.FormatQuality(visualQlt) + " (по цене)";
                }
                else
                {
                    qltLabel = "По цене (API без qlt)";
                }

                bool isProfit = a.NetProfit >= 0;
                SolidColorBrush profitBrush = isProfit ? WpfTheme.Green : WpfTheme.Red;
                SolidColorBrush profitTint = new SolidColorBrush(Color.FromArgb(30, isProfit ? (byte)46 : (byte)217, isProfit ? (byte)184 : (byte)72, isProfit ? (byte)108 : (byte)78));
                profitTint.Freeze();

                _currentRows.Add(new LotDisplayRow
                {
                    ItemName = a.ItemName,
                    QualityName = qltLabel,
                    AmountText = a.Amount + " шт",
                    LotPriceText = ProfitCalculator.FormatRub(a.LotBuyoutPrice),
                    PerUnitText = ProfitCalculator.FormatRub(a.BuyPricePerUnit),
                    NetRevenueText = ProfitCalculator.FormatRub(a.NetRevenue),
                    ProfitText = ProfitCalculator.FormatSignedRub(a.NetProfit),
                    RoiText = string.Format("{0:+0.0;-0.0;0.0}%", a.RoiPercent),
                    RoiBadgeText = string.Format("({0:+0.0;-0.0;0.0}%)", a.RoiPercent),
                    EndTimeText = ShortTime(a.EndTime),
                    RarityBrush = RarityPalette.GetBrush(visualQlt, rankColor),
                    RarityTintBrush = RarityPalette.GetTintBrush(visualQlt, rankColor),
                    ProfitBrush = profitBrush,
                    ProfitTintBrush = profitTint,
                    IconSource = _iconCache.TryGetMemoryOrDisk(a.ItemId),
                    Source = a
                });
            }

            _gridLots.ItemsSource = _currentRows;
            _kpiProfitCountVal.Text = profitableCount.ToString(CultureInfo.InvariantCulture);

            if (_currentRows.Count > 0 && _currentRows[0].Source != null)
            {
                ProfitAnalysis best = _currentRows[0].Source;
                _kpiNetRetailVal.Text = ProfitCalculator.FormatRub(best.NetRevenuePerUnit) + " / шт";
                _kpiBestProfitVal.Text = string.Format("{0} ({1:+0.0;-0.0;0.0}%)", ProfitCalculator.FormatSignedRub(best.NetProfit), best.RoiPercent);
                _kpiBestProfitVal.Foreground = best.NetProfit > 0 ? WpfTheme.Green : WpfTheme.Red;
                ShowMathForAnalysis(best);
            }
            else
            {
                _kpiBestProfitVal.Text = "Нет выгодных";
                _kpiBestProfitVal.Foreground = WpfTheme.TextMuted;
                _lblLotMathBar.Text = "Подходящие лоты не найдены. Проверьте «Мин. цена 1 шт» или «Опт от».";
                _lblLotMathBar.Foreground = WpfTheme.TextSecondary;
            }

            _overlayWindow.UpdateDeals(string.Format("{0}: {1} выгодн.", title, profitableCount), _currentRows);

            if (_config.ScanSoundAlert && profitableCount > 0)
            {
                try { SystemSounds.Exclamation.Play(); } catch { }
            }

            // Load missing unique icons in parallel without blocking the scan UI
            Forget(PopulateMissingRowIconsAsync(_currentRows));
        }

        private static void Forget(Task t)
        {
            if (t == null) return;
            t.ContinueWith(x => { var _ = x.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        }

        private async Task PopulateMissingRowIconsAsync(List<LotDisplayRow> rows)
        {
            var byId = new Dictionary<string, List<LotDisplayRow>>(StringComparer.OrdinalIgnoreCase);
            foreach (LotDisplayRow row in rows)
            {
                if (row.IconSource != null || row.Source == null) continue;
                string id = row.Source.ItemId;
                List<LotDisplayRow> group;
                if (!byId.TryGetValue(id, out group))
                {
                    group = new List<LotDisplayRow>();
                    byId[id] = group;
                }
                group.Add(row);
            }
            if (byId.Count == 0) return;

            var tasks = new List<Task>();
            foreach (KeyValuePair<string, List<LotDisplayRow>> kv in byId)
            {
                string id = kv.Key;
                List<LotDisplayRow> targets = kv.Value;
                CatalogItem ci = _itemDb.FindById(id);
                tasks.Add(Task.Run(async () =>
                {
                    BitmapImage bmp = await _iconCache.GetIconAsync(id, ci != null ? ci.IconPath : null, ci != null ? ci.FallbackIconPath : null).ConfigureAwait(false);
                    if (bmp != null)
                    {
                        await Dispatcher.BeginInvoke((Action)(() =>
                        {
                            foreach (LotDisplayRow r in targets) r.IconSource = bmp;
                        }));
                    }
                }));
            }
            await Task.WhenAll(tasks);
        }

        private void ShowMathForAnalysis(ProfitAnalysis a)
        {
            _lblLotMathBar.Text = string.Format(
                "{0}: {1} шт × {2} − {3:0.#}% ({4}) = {5} выручки − {6} закуп = {7} выгоды ({8:+0.0;-0.0;0.0}%)",
                a.ItemName, a.Amount,
                ProfitCalculator.FormatRub(a.RetailPricePerUnit),
                a.CommissionPercent, ProfitCalculator.FormatRub(a.CommissionFee),
                ProfitCalculator.FormatRub(a.NetRevenue), ProfitCalculator.FormatRub(a.LotBuyoutPrice),
                ProfitCalculator.FormatSignedRub(a.NetProfit), a.RoiPercent);
            _lblLotMathBar.Foreground = a.NetProfit >= 0 ? WpfTheme.Green : WpfTheme.Red;
        }

        private void UpdateStandaloneCalculator()
        {
            if (_txtCalcAmt == null) return;
            long amt = Math.Max(1, ParseInt(_txtCalcAmt.Text, 50));
            long lot = Math.Max(0, ParseLong(_txtCalcLotPrice.Text, 1433333));
            decimal ret = Math.Max(0, ParseDec(_txtCalcRetail.Text, 37000));
            decimal comm = Math.Max(0, Math.Min(99m, ParseDec(_txtCalcComm.Text, 5m)));

            ProfitAnalysis a = ProfitCalculator.Analyze("", "", amt, lot, 0, ret, comm, "");
            _lblCalcBuyUnit.Text = ProfitCalculator.FormatRub(a.BuyPricePerUnit);
            _lblCalcGross.Text = ProfitCalculator.FormatRub(a.GrossRevenue);
            _lblCalcFee.Text = string.Format("-{0} ({1:0.#}%)", ProfitCalculator.FormatRub(a.CommissionFee), a.CommissionPercent);
            _lblCalcNetRev.Text = ProfitCalculator.FormatRub(a.NetRevenue);
            _lblCalcProfit.Text = string.Format("{0} ({1:+0.00;-0.00;0.00}%)", ProfitCalculator.FormatSignedRub(a.NetProfit), a.RoiPercent);
            _lblCalcProfit.Foreground = a.NetProfit >= 0 ? WpfTheme.Green : WpfTheme.Red;
            _lblCalcBreakEven.Text = ProfitCalculator.FormatRub(a.BreakEvenPricePerUnit);
        }

        private void UpdateMathBarFromConfig()
        {
            if (_lblLotMathBar == null) return;
            decimal retail = Math.Max(0, ParseDec(_txtScanRetail.Text, 37000));
            decimal comm = Math.Max(0, Math.Min(99m, ParseDec(_txtScanCommission.Text, 5m)));
            int minAmt = Math.Max(1, ParseInt(_txtScanMinAmount.Text, 50));
            decimal netPerUnit = retail * (1m - comm / 100m);

            _kpiNetRetailVal.Text = _chkAutoRetail.IsChecked == true ? "Авто (по 1x)" : string.Format("{0} / шт", ProfitCalculator.FormatRub(netPerUnit));

            ProfitAnalysis sample = ProfitCalculator.Analyze("", "", minAmt, 1433333, 0, retail, comm, "");
            _lblLotMathBar.Text = string.Format(
                "Расчёт: {0} шт × {1} − {2:0.#}% = {3} выручки  |  При лоте 1 433 333 ₽ → выгода {4} ({5:+0.0;-0.0;0.0}%)",
                minAmt, ProfitCalculator.FormatRub(retail), comm,
                ProfitCalculator.FormatRub(sample.NetRevenue),
                ProfitCalculator.FormatSignedRub(sample.NetProfit),
                sample.RoiPercent);
            _lblLotMathBar.Foreground = WpfTheme.TextPrimary;
        }

        private void AddCurrentToWatchlist()
        {
            SaveUiToConfig();
            if (string.IsNullOrEmpty(_config.ScanItemId)) return;

            _watchlist.Add(new WatchlistEntry
            {
                ItemId = _config.ScanItemId,
                ItemName = string.IsNullOrEmpty(_config.ScanItemName) ? _config.ScanItemId : _config.ScanItemName,
                MinAmount = _config.ScanMinAmount,
                MinUnitPrice = _config.ScanMinUnitPrice,
                RetailPrice = _config.ScanRetailPrice,
                CommissionPercent = _config.ScanCommissionPct,
                AutoRetailFrom1x = _config.ScanAutoRetail,
                QualityFilter = _config.ScanQualityFilter
            });
            WatchlistStorage.Save(_watchlist);
            RefreshWatchlistCombo();
            _cmbWatchlist.SelectedIndex = _watchlist.Count - 1;
        }

        private void RemoveSelectedFromWatchlist()
        {
            int idx = _cmbWatchlist.SelectedIndex;
            if (idx < 0 || idx >= _watchlist.Count) return;
            _watchlist.RemoveAt(idx);
            WatchlistStorage.Save(_watchlist);
            RefreshWatchlistCombo();
        }

        private void RefreshWatchlistCombo()
        {
            _cmbWatchlist.Items.Clear();
            foreach (WatchlistEntry entry in _watchlist)
                _cmbWatchlist.Items.Add(entry.DisplayText);
            if (_watchlist.Count > 0 && _cmbWatchlist.SelectedIndex < 0)
                _cmbWatchlist.SelectedIndex = 0;

            _overlayWindow.UpdateWatchlist(_watchlist, _cmbWatchlist.SelectedIndex);
        }

        private void OnWatchlistSelected(object sender, SelectionChangedEventArgs e)
        {
            int idx = _cmbWatchlist.SelectedIndex;
            if (idx >= 0 && idx < _watchlist.Count) ApplyWatchlistEntry(_watchlist[idx]);
        }

        private void SelectWatchlistAt(int idx)
        {
            if (idx < 0 || idx >= _watchlist.Count) return;
            if (_cmbWatchlist.SelectedIndex != idx) _cmbWatchlist.SelectedIndex = idx;
            ApplyWatchlistEntry(_watchlist[idx]);
        }

        private void ApplyWatchlistEntry(WatchlistEntry entry)
        {
            _loadingUi = true;
            _txtManualItemId.Text = entry.ItemId;
            _txtSearchItem.Text = entry.ItemName;
            int qIdx = entry.QualityFilter + 1;
            _cmbQualityFilter.SelectedIndex = (qIdx >= 0 && qIdx < _cmbQualityFilter.Items.Count) ? qIdx : 0;
            _txtScanMinAmount.Text = entry.MinAmount.ToString(CultureInfo.InvariantCulture);
            _txtScanMinUnitPrice.Text = entry.MinUnitPrice.ToString("0", CultureInfo.InvariantCulture);
            _txtScanRetail.Text = entry.RetailPrice.ToString("0", CultureInfo.InvariantCulture);
            _txtScanCommission.Text = entry.CommissionPercent.ToString("0.0", CultureInfo.InvariantCulture);
            _chkAutoRetail.IsChecked = entry.AutoRetailFrom1x;
            _txtScanRetail.IsEnabled = !entry.AutoRetailFrom1x;
            _loadingUi = false;
            SaveUiToConfig();
            RefreshSelectedItemPreview();
            UpdateMathBarFromConfig();
        }

        private async Task DownloadItemDatabaseAsync()
        {
            _btnUpdateDb.IsEnabled = false;
            _lblApiStatus.Text = "Загрузка базы предметов с GitHub...";
            _lblApiStatus.Foreground = WpfTheme.Amber;

            try
            {
                int count = await _itemDb.DownloadAndCacheAsync();
                _lblSideDb.Text = string.Format("Предметов в базе: {0}", count);
                _btnUpdateDb.Content = string.Format("Обновить базу ({0})", count);
                _lblApiStatus.Text = string.Format("База успешно обновлена: {0} позиций.", count);
                _lblApiStatus.Foreground = WpfTheme.Green;
            }
            catch (Exception ex)
            {
                _lblApiStatus.Text = "Ошибка обновления базы: " + ex.Message;
                _lblApiStatus.Foreground = WpfTheme.Red;
            }
            finally
            {
                _btnUpdateDb.IsEnabled = true;
            }
        }

        private async Task ExecuteOAuthTokenAsync()
        {
            string cid = _txtClientId.Text.Trim();
            string sec = _txtClientSecret.Password.Trim();
            if (string.IsNullOrEmpty(cid) || string.IsNullOrEmpty(sec))
            {
                _lblApiStatus.Text = "Укажите Client ID и Client Secret.";
                _lblApiStatus.Foreground = WpfTheme.Amber;
                return;
            }

            _btnGetToken.IsEnabled = false;
            try
            {
                string tok = await _apiClient.RequestOAuthTokenAsync(cid, sec);
                _txtBearerToken.Text = tok;
                SaveUiToConfig();
                _lblApiStatus.Text = "Новый Bearer Token успешно получен и сохранён!";
                _lblApiStatus.Foreground = WpfTheme.Green;
            }
            catch (Exception ex)
            {
                _lblApiStatus.Text = "Ошибка OAuth2: " + ex.Message;
                _lblApiStatus.Foreground = WpfTheme.Red;
            }
            finally
            {
                _btnGetToken.IsEnabled = true;
            }
        }

        private void WireEngineEvents()
        {
            _engine.StepChanged += (step, text) => Dispatcher.BeginInvoke((Action)(() =>
            {
                _lastAutoStatus = text;
                if (IsVisible && !_isOverlayMode)
                {
                    _lblStatusDesc.Text = text;
                    UpdateStepHighlights(step);
                }
                if (_isOverlayMode) _overlayWindow.UpdateAutoStatus(_engine.IsRunning, text, _lastAutoProgress, _cyclesCompleted);
            }));

            _engine.ExactProgressChanged += pct => Dispatcher.BeginInvoke((Action)(() =>
            {
                _lastAutoProgress = pct;
                if (IsVisible && !_isOverlayMode) WpfTheme.SetProgressSmooth(_progressBar, pct);
                if (_isOverlayMode) _overlayWindow.UpdateAutoStatus(_engine.IsRunning, _lastAutoStatus, pct, _cyclesCompleted);
            }));

            _engine.CycleCompleted += count => Dispatcher.BeginInvoke((Action)(() =>
            {
                _cyclesCompleted = count;
                _lblCounter.Text = string.Format("Циклов: {0}", count);
                if (_isOverlayMode) _overlayWindow.UpdateAutoStatus(_engine.IsRunning, _lastAutoStatus, _lastAutoProgress, count);
            }));

            _engine.LogMessage += msg => Dispatcher.BeginInvoke((Action)(() => AppendLog(msg)));

            _engine.Stopped += (completed, reason) => Dispatcher.BeginInvoke((Action)(() =>
            {
                SetRunningUiState(false, completed ? "ЗАВЕРШЕНО" : "ОСТАНОВЛЕН", completed ? WpfTheme.Green : WpfTheme.TextSecondary);
                if (IsVisible && !_isOverlayMode) WpfTheme.SetProgressSmooth(_progressBar, completed ? 100 : 0);
                if (_isOverlayMode) _overlayWindow.UpdateAutoStatus(false, reason, completed ? 100 : 0, _cyclesCompleted);
            }));

            _chatEngine.StepChanged += (step, text) => Dispatcher.BeginInvoke((Action)(() =>
            {
                _lastChatStatus = text;
                if (IsVisible && !_isOverlayMode)
                {
                    _lblChatStatusDesc.Text = text;
                    UpdateChatStepHighlights(step);
                }
                if (_isOverlayMode) _overlayWindow.UpdateChatStatus(_chatEngine.IsRunning, text, _lastChatProgress, _chatSentCount);
            }));

            _chatEngine.ExactProgressChanged += pct => Dispatcher.BeginInvoke((Action)(() =>
            {
                _lastChatProgress = pct;
                if (IsVisible && !_isOverlayMode) WpfTheme.SetProgressSmooth(_chatProgressBar, pct);
                if (_isOverlayMode) _overlayWindow.UpdateChatStatus(_chatEngine.IsRunning, _lastChatStatus, pct, _chatSentCount);
            }));

            _chatEngine.SentCountChanged += count => Dispatcher.BeginInvoke((Action)(() =>
            {
                _chatSentCount = count;
                _lblChatCounter.Text = string.Format("Отправлено: {0}", count);
                if (_isOverlayMode) _overlayWindow.UpdateChatStatus(_chatEngine.IsRunning, _lastChatStatus, _lastChatProgress, count);
            }));

            _chatEngine.LogMessage += msg => Dispatcher.BeginInvoke((Action)(() => AppendChatLog(msg)));

            _chatEngine.Stopped += (completed, reason) => Dispatcher.BeginInvoke((Action)(() =>
            {
                SetChatRunningUiState(false, completed ? "ЗАВЕРШЕНО" : "ОСТАНОВЛЕН", completed ? WpfTheme.Green : WpfTheme.TextSecondary);
                if (IsVisible && !_isOverlayMode) WpfTheme.SetProgressSmooth(_chatProgressBar, completed ? 100 : 0);
                if (_isOverlayMode) _overlayWindow.UpdateChatStatus(false, reason, completed ? 100 : 0, _chatSentCount);
            }));
        }

        private void WireOverlayEvents()
        {
            _overlayWindow.RequestExpand += () => ExitOverlayMode();
            _overlayWindow.RequestToggleXtraBot += () =>
            {
                if (_xtraHost != null) _xtraHost.ToggleAuctionBotFromOverlay();
            };
            _overlayWindow.RequestToggleXtraWorkMode += () =>
            {
                if (_xtraHost != null) _xtraHost.ToggleWorkModeFromOverlay();
            };
            _overlayWindow.RequestToggleXtraBid += () =>
            {
                if (_xtraHost != null) _xtraHost.ToggleBidMonitorFromOverlay();
            };
            _overlayWindow.RequestToggleAuto += () => ToggleAutoRun(fromHotkey: true);
            _overlayWindow.RequestToggleChat += () => ToggleChatRun(fromHotkey: true);
            _overlayWindow.RequestTradeScan += async () => await ExecuteTradeScanAsync(_config.TradeAutoApplySum);
            _overlayWindow.RequestScanNow += async () => await ExecuteSingleScanAsync();
            _overlayWindow.RequestScanWatchlist += async () => await ExecuteWatchlistScanAsync();
            _overlayWindow.RequestSelectWatchlist += idx => SelectWatchlistAt(idx);
            _overlayWindow.RequestSelectChatPreset += idx => SelectChatPresetAt(idx);
            _overlayWindow.RequestToggleClickThrough += () => _overlayWindow.SetClickThrough(!_overlayWindow.IsClickThrough);

            if (_xtraHost != null)
            {
                _xtraHost.BotStatusUpdated += (st, run) => _xtraHost.PushOverlaySnapshot(_overlayWindow);
                _xtraHost.BotCountersUpdated += (m, p, e) => _xtraHost.PushOverlaySnapshot(_overlayWindow);
                _xtraHost.JournalUpdated += () => _xtraHost.PushOverlaySnapshot(_overlayWindow);
                _xtraHost.BidSessionSyncUpdated += s => _xtraHost.PushOverlaySnapshot(_overlayWindow);
            }
        }

        private void RefreshChatPresetsCombo(int selectIdx = -1)
        {
            if (_cmbChatPresets == null) return;
            _loadingChatPreset = true;
            try
            {
                _cmbChatPresets.Items.Clear();
                foreach (ChatPreset p in _chatPresets)
                    _cmbChatPresets.Items.Add(p.Name);

                int idx = selectIdx;
                if (idx < 0)
                {
                    string cur = (_config.ChatMessageText ?? "").Trim();
                    for (int i = 0; i < _chatPresets.Count; i++)
                    {
                        if (string.Equals((_chatPresets[i].Text ?? "").Trim(), cur, StringComparison.Ordinal))
                        {
                            idx = i;
                            break;
                        }
                    }
                }
                if (idx >= 0 && idx < _cmbChatPresets.Items.Count)
                {
                    _cmbChatPresets.SelectedIndex = idx;
                    _txtChatPresetName.Text = _chatPresets[idx].Name;
                }
                _overlayWindow.UpdateChatPresets(_chatPresets, _cmbChatPresets.SelectedIndex);
            }
            finally
            {
                _loadingChatPreset = false;
            }
        }

        private void SelectChatPresetAt(int idx)
        {
            if (idx < 0 || idx >= _chatPresets.Count) return;
            ChatPreset p = _chatPresets[idx];
            _loadingChatPreset = true;
            _loadingUi = true;
            try
            {
                if (_cmbChatPresets.SelectedIndex != idx) _cmbChatPresets.SelectedIndex = idx;
                _txtChatPresetName.Text = p.Name;
                _txtChatMessage.Text = p.Text ?? "";
            }
            finally
            {
                _loadingUi = false;
                _loadingChatPreset = false;
            }
            SaveUiToConfig();
            _overlayWindow.UpdateChatPresets(_chatPresets, idx);
            AppendChatLog(string.Format("Загружена заготовка: «{0}»", p.Name));
        }

        private void SaveCurrentChatPreset()
        {
            string name = (_txtChatPresetName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                int sel = _cmbChatPresets.SelectedIndex;
                name = (sel >= 0 && sel < _chatPresets.Count)
                    ? _chatPresets[sel].Name
                    : ("Заготовка #" + (_chatPresets.Count + 1));
            }
            string text = _txtChatMessage.Text ?? "";
            int found = -1;
            for (int i = 0; i < _chatPresets.Count; i++)
            {
                if (string.Equals(_chatPresets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    found = i;
                    break;
                }
            }
            if (found >= 0)
            {
                _chatPresets[found].Text = text;
            }
            else
            {
                _chatPresets.Add(new ChatPreset { Name = name, Text = text });
                found = _chatPresets.Count - 1;
            }
            ChatPresetStorage.Save(_chatPresets);
            RefreshChatPresetsCombo(found);
            AppendChatLog(string.Format("Сохранена заготовка: «{0}»", name));
        }

        private void DeleteSelectedChatPreset()
        {
            int idx = _cmbChatPresets.SelectedIndex;
            if (idx < 0 || idx >= _chatPresets.Count) return;
            string removedName = _chatPresets[idx].Name;
            _chatPresets.RemoveAt(idx);
            ChatPresetStorage.Save(_chatPresets);
            _txtChatPresetName.Text = "";
            RefreshChatPresetsCombo(_chatPresets.Count > 0 ? Math.Min(idx, _chatPresets.Count - 1) : -1);
            AppendChatLog(string.Format("Удалена заготовка: «{0}»", removedName));
        }

        private void EnterOverlayMode()
        {
            if (_isOverlayMode) return;
            _isOverlayMode = true;
            SaveUiToConfig();
            _overlayWindow.ApplyOpacity();
            _overlayWindow.UpdateWatchlist(_watchlist, _cmbWatchlist.SelectedIndex);
            _overlayWindow.UpdateChatPresets(_chatPresets, _cmbChatPresets.SelectedIndex);
            Hide();
            _overlayWindow.Show();
            _overlayWindow.SetClickThrough(false);
            if (_xtraHost != null) _xtraHost.PushOverlaySnapshot(_overlayWindow);
            _overlayWindow.UpdateAutoStatus(_engine.IsRunning, _lastAutoStatus, _lastAutoProgress, _cyclesCompleted);
            _overlayWindow.UpdateChatStatus(_chatEngine.IsRunning, _lastChatStatus, _lastChatProgress, _chatSentCount);
        }

        private void ExitOverlayMode()
        {
            if (!_isOverlayMode) return;
            _isOverlayMode = false;
            _overlayWindow.SetClickThrough(false);
            _overlayWindow.Hide();
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            bool restoreTop = _config.TopMost;
            Topmost = true;
            Activate();
            Focus();
            Topmost = restoreTop;
        }

        private void ToggleOverlayMode()
        {
            if (_isOverlayMode) ExitOverlayMode();
            else EnterOverlayMode();
        }

        private void ToggleAutoRun(bool fromHotkey)
        {
            if (_engine.IsRunning)
            {
                _engine.Stop();
            }
            else
            {
                SaveUiToConfig();
                _cyclesCompleted = 0;
                _lblCounter.Text = "Циклов: 0";
                SetRunningUiState(true, "РАБОТАЕТ", WpfTheme.Green);
                _engine.Start(_config, fromHotkey);
            }
        }

        private void UpdateStepHighlights(AuctionStep step)
        {
            int activeIdx = -1;
            if (step == AuctionStep.ClickSend) activeIdx = 0;
            else if (step == AuctionStep.WaitOk) activeIdx = 1;
            else if (step == AuctionStep.ClickOk) activeIdx = 2;
            else if (step == AuctionStep.Cooldown) activeIdx = 3;

            for (int i = 0; i < 4; i++)
            {
                bool active = i == activeIdx;
                _stepBorders[i].Background = active ? WpfTheme.AmberDark : WpfTheme.BgInput;
                _stepBorders[i].BorderBrush = active ? WpfTheme.Amber : WpfTheme.BorderSubtle;
                _stepLabels[i].Foreground = active ? WpfTheme.Amber : WpfTheme.TextMuted;
            }
        }

        private void SetRunningUiState(bool running, string pillText, Brush pillColor)
        {
            _lblStatusPill.Text = pillText;
            _lblStatusPill.Foreground = pillColor;
            _lblSideAuto.Text = running ? "Авто-лот: Работает" : "Авто-лот: Ожидает";
            _sideAutoDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;

            _btnStartStop.Content = running ? "■   ОСТАНОВИТЬ (F6 / F9)" : "▶   ЗАПУСТИТЬ АВТО-ВЫСТАВЛЕНИЕ (F6)";
            _btnStartStop.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGreen"];

            _txtSendX.IsEnabled = !running;
            _txtSendY.IsEnabled = !running;
            _txtOkX.IsEnabled = !running;
            _txtOkY.IsEnabled = !running;
            _txtOkDelaySec.IsEnabled = !running;
            _txtCycleDelaySec.IsEnabled = !running;
            _txtMaxCycles.IsEnabled = !running;
            _chkJitter.IsEnabled = !running;
        }

        private void ToggleChatRun(bool fromHotkey)
        {
            if (_chatEngine.IsRunning)
            {
                _chatEngine.Stop();
            }
            else
            {
                SaveUiToConfig();
                _chatSentCount = 0;
                _lblChatCounter.Text = "Отправлено: 0";
                SetChatRunningUiState(true, "РАБОТАЕТ", WpfTheme.Green);
                _chatEngine.Start(_config, fromHotkey);
            }
        }

        private void UpdateChatStepHighlights(ChatStep step)
        {
            int activeIdx = -1;
            if (step == ChatStep.OpenChat) activeIdx = 0;
            else if (step == ChatStep.PasteText) activeIdx = 1;
            else if (step == ChatStep.AttachSquad) activeIdx = 2;
            else if (step == ChatStep.SendMessage) activeIdx = 3;
            else if (step == ChatStep.Cooldown) activeIdx = 4;

            for (int i = 0; i < 5; i++)
            {
                bool active = i == activeIdx;
                _chatStepBorders[i].Background = active ? WpfTheme.AmberDark : WpfTheme.BgInput;
                _chatStepBorders[i].BorderBrush = active ? WpfTheme.Amber : WpfTheme.BorderSubtle;
                _chatStepLabels[i].Foreground = active ? WpfTheme.Amber : WpfTheme.TextMuted;
            }
        }

        private void SetChatRunningUiState(bool running, string pillText, Brush pillColor)
        {
            _lblChatStatusPill.Text = pillText;
            _lblChatStatusPill.Foreground = pillColor;
            _lblSideChat.Text = running ? "Автопиар: Работает" : "Автопиар: Ожидает";
            _sideChatDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;

            _btnChatStartStop.Content = running ? "■   ОСТАНОВИТЬ АВТОПИАР (F4 / F9)" : "▶   ЗАПУСТИТЬ АВТОПИАР В ЧАТЕ (F4)";
            _btnChatStartStop.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGreen"];

            _txtChatMessage.IsEnabled = !running;
            _txtChatCooldownSec.IsEnabled = !running;
            _txtChatOpenDelayMs.IsEnabled = !running;
            _txtChatPasteDelayMs.IsEnabled = !running;
            _txtChatMaxMessages.IsEnabled = !running;
            _chkChatUseClipboard.IsEnabled = !running;
            _chkChatRotateLines.IsEnabled = !running;
            _chkChatJitter.IsEnabled = !running;
            _chkChatAttachSquad.IsEnabled = !running;
            _txtChatSquadSpaces.IsEnabled = !running;
            _txtChatTabDelayMs.IsEnabled = !running;
            _txtSquadX.IsEnabled = !running;
            _txtSquadY.IsEnabled = !running;
            _btnCapSquad.IsEnabled = !running;
            _btnTestSquad.IsEnabled = !running;
            _btnResetSquad.IsEnabled = !running;
        }

        private void AppendChatLog(string message)
        {
            if (_txtChatLog == null) return;
            _txtChatLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, message, Environment.NewLine));
            _txtChatLog.ScrollToEnd();
        }

        private void UpdateCursorDisplay()
        {
            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
                _lblCursor.Text = string.Format("Курсор: X={0}, Y={1}", pt.X, pt.Y);
        }

        private void CaptureSquadCoords()
        {
            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                _txtSquadX.Text = pt.X.ToString(CultureInfo.InvariantCulture);
                _txtSquadY.Text = pt.Y.ToString(CultureInfo.InvariantCulture);
                SaveUiToConfig();
                AppendChatLog(string.Format("Захвачена кнопка «Прикрепить отряд»: X={0}, Y={1}", pt.X, pt.Y));
            }
        }

        private void CaptureSendCoords()
        {
            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                _txtSendX.Text = pt.X.ToString(CultureInfo.InvariantCulture);
                _txtSendY.Text = pt.Y.ToString(CultureInfo.InvariantCulture);
                SaveUiToConfig();
                AppendLog(string.Format("Захвачена кнопка «Отправить»: X={0}, Y={1}", pt.X, pt.Y));
            }
        }

        private void CaptureOkCoords()
        {
            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                _txtOkX.Text = pt.X.ToString(CultureInfo.InvariantCulture);
                _txtOkY.Text = pt.Y.ToString(CultureInfo.InvariantCulture);
                SaveUiToConfig();
                AppendLog(string.Format("Захвачена кнопка «Ок»: X={0}, Y={1}", pt.X, pt.Y));
            }
        }

        private void MoveCursorPreview(int x, int y, string label)
        {
            NativeMethods.SetCursorPos(x, y);
            AppendLog(string.Format("Курсор наведён на {0} ({1}, {2})", label, x, y));
        }

        private void ToggleMaximize()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                _btnMaxRestore.Content = "□";
            }
            else
            {
                WindowState = WindowState.Maximized;
                _btnMaxRestore.Content = "❐";
            }
        }

        private void RegisterGlobalHotkeys()
        {
            UnregisterGlobalHotkeys();
            if (_chkHotkeys.IsChecked != true) return;
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            NativeMethods.RegisterHotKey(hwnd, HOTKEY_TRADE_SCAN, NativeMethods.MOD_NONE, NativeMethods.VK_F3);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_TOGGLE_CHAT, NativeMethods.MOD_NONE, NativeMethods.VK_F4);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_CAPTURE_SQUAD, NativeMethods.MOD_NONE, NativeMethods.VK_F5);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_TOGGLE_AUTO, NativeMethods.MOD_NONE, NativeMethods.VK_F6);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_CAPTURE_SEND, NativeMethods.MOD_NONE, NativeMethods.VK_F7);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_STOP_AUTO, NativeMethods.MOD_NONE, NativeMethods.VK_F8);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_CAPTURE_OK, NativeMethods.MOD_NONE, NativeMethods.VK_F9);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_TOGGLE_OVERLAY, NativeMethods.MOD_NONE, NativeMethods.VK_F10);
            NativeMethods.RegisterHotKey(hwnd, HOTKEY_TOGGLE_CLICKTHROUGH, NativeMethods.MOD_NONE, NativeMethods.VK_F11);
        }

        private void UnregisterGlobalHotkeys()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            for (int id = 1; id <= 9; id++) NativeMethods.UnregisterHotKey(hwnd, id);
        }

        private IntPtr WndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_TRADE_SCAN) { var _t = ExecuteTradeScanAsync(_config.TradeAutoApplySum); }
                else if (id == HOTKEY_TOGGLE_CHAT) ToggleChatRun(fromHotkey: true);
                else if (id == HOTKEY_CAPTURE_SQUAD) CaptureSquadCoords();
                else if (id == HOTKEY_TOGGLE_AUTO) ToggleAutoRun(fromHotkey: true);
                else if (id == HOTKEY_CAPTURE_SEND) CaptureSendCoords();
                else if (id == HOTKEY_CAPTURE_OK) CaptureOkCoords();
                else if (id == HOTKEY_STOP_AUTO)
                {
                    TriggerEmergencyStop();
                }
                else if (id == HOTKEY_TOGGLE_OVERLAY) ToggleOverlayMode();
                else if (id == HOTKEY_TOGGLE_CLICKTHROUGH && _isOverlayMode)
                    _overlayWindow.SetClickThrough(!_overlayWindow.IsClickThrough);
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void AppendLog(string message)
        {
            if (_txtLog == null) return;
            _txtLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, message, Environment.NewLine));
            _txtLog.ScrollToEnd();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _cursorTimer.Stop();
            _autoScanTimer.Stop();
            TriggerEmergencyStop();
            UnregisterGlobalHotkeys();
            SaveUiToConfig();
            _overlayWindow.ForceClose();
        }

        private static string ShortTime(string iso)
        {
            DateTime dt;
            if (DateTime.TryParse(iso, null, DateTimeStyles.RoundtripKind, out dt))
            {
                TimeSpan left = dt.ToLocalTime() - DateTime.Now;
                if (left.TotalMinutes <= 0) return "истёк";
                if (left.TotalHours >= 1) return string.Format("{0:0}ч {1:00}м", Math.Floor(left.TotalHours), left.Minutes);
                return string.Format("{0:0}м", Math.Ceiling(left.TotalMinutes));
            }
            return string.IsNullOrEmpty(iso) ? "—" : iso;
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        private static int ParseInt(string s, int def)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), out v) ? v : def;
        }

        private static long ParseLong(string s, long def)
        {
            long v;
            return long.TryParse((s ?? "").Trim(), out v) ? v : def;
        }

        private static decimal ParseDec(string s, decimal def)
        {
            decimal v;
            string clean = (s ?? "").Trim().Replace(',', '.');
            return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : def;
        }
    }
}
