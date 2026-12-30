using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace StalcraftAuctionHelper
{
    public sealed class LotDisplayRow : INotifyPropertyChanged
    {
        private ImageSource _iconSource;
        public event PropertyChangedEventHandler PropertyChanged;

        public string ItemName { get; set; }
        public string QualityName { get; set; }
        public string AmountText { get; set; }
        public string LotPriceText { get; set; }
        public string PerUnitText { get; set; }
        public string NetRevenueText { get; set; }
        public string ProfitText { get; set; }
        public string RoiText { get; set; }
        public string RoiBadgeText { get; set; }
        public string EndTimeText { get; set; }

        public Brush RarityBrush { get; set; }
        public Brush RarityTintBrush { get; set; }
        public Brush ProfitBrush { get; set; }
        public Brush ProfitTintBrush { get; set; }
        public ProfitAnalysis Source { get; set; }

        public ImageSource IconSource
        {
            get { return _iconSource; }
            set
            {
                _iconSource = value;
                if (PropertyChanged != null)
                    PropertyChanged(this, new PropertyChangedEventArgs("IconSource"));
            }
        }
    }

    public enum OverlaySizeMode
    {
        Full,
        Mini,
        Micro
    }

    public sealed class OverlayWindow : Window
    {
        private readonly AppConfig _config;
        private bool _clickThrough;
        private bool _allowClose;
        private OverlaySizeMode _sizeMode = OverlaySizeMode.Full;
        private int _activeTab;

        private bool _lastAutoRunning;
        private bool _lastChatRunning;
        private bool _lastXtraRunning;
        private string _lastAutoText = "";
        private string _lastChatText = "";
        private string _lastXtraText = "Остановлен";
        private double _lastAutoPct = -1;
        private double _lastChatPct = -1;
        private int _lastAutoCycles;
        private int _lastChatSent;
        private int _lastXtraMatches;
        private string _microSummary = "Ожидание (F3/F4/F6)";

        // Containers for size modes
        private Border _rootBorder;
        private Grid _fullChromeGrid;
        private Grid _microBarGrid;

        // Micro bar controls
        private Ellipse _microDot;
        private TextBlock _lblMicroStatus;
        private Button _btnMicroXtra;
        private Button _btnMicroChat;
        private Button _btnMicroTrade;

        // Header controls
        private TextBlock _lblClickThrough;
        private Border _clickThroughBadge;
        private Button _btnModeMicro;
        private Button _btnModeMini;
        private Button _btnModeFull;

        // Top mini live strip + Tab bar
        private Ellipse _stripXtraDot;
        private TextBlock _lblStripXtra;
        private Ellipse _stripAutoDot;
        private TextBlock _lblStripAuto;
        private Ellipse _stripChatDot;
        private TextBlock _lblStripChat;
        private TextBlock _lblStripTrade;
        private Button[] _tabButtons;
        private Grid[] _tabPages;

        // Xtra Tab 0: Xtra Auction / Observer
        private Ellipse _ovXtraDot;
        private TextBlock _lblOvXtraStatus;
        private Button _btnOvXtraMode;
        private Button _btnOvXtraToggle;
        private TextBlock _lblOvXtraMatches;
        private TextBlock _lblOvXtraBought;
        private TextBlock _lblOvXtraSpent;
        private StackPanel _ovXtraQuickFeedPanel;

        // Xtra Tab 1: Bids Monitor
        private TextBlock _lblOvBidLot;
        private TextBlock _lblOvBidPos;
        private TextBlock _lblOvBidCurrent;
        private TextBlock _lblOvBidNext;
        private TextBlock _lblOvBidBuyout;
        private Button _btnOvBidToggle;

        // Xtra Tab 2: Observer History
        private TextBlock _lblOvHistCount;
        private StackPanel _ovHistPanel;

        // Tab 3: Lots Scanner
        private TextBlock _lblScanHeader;
        private ComboBox _cmbWatchlistQuick;
        private ListBox _lstDeals;
        private TextBlock _lblBestMath;

        // Tab 1: Auto-lister
        private TextBlock _lblAutoPhase;
        private TextBlock _lblAutoTimer;
        private TextBlock _lblAutoCounter;
        private ProgressBar _autoProgress;
        private Button _btnAutoToggle;

        // Tab 2: Chat Advertiser + Quick Presets
        private TextBlock _lblChatPhase;
        private TextBlock _lblChatTimer;
        private TextBlock _lblChatCounter;
        private ProgressBar _chatProgress;
        private Button _btnChatToggle;
        private ComboBox _cmbOverlayPresets;
        private bool _syncingPresets;

        // Tab 3: Trade Pricer
        private TextBlock _lblTradeStatus;
        private TextBlock _lblTradeTotal;
        private StackPanel _tradeItemsPanel;
        private Button _btnTradeScan;

        public event Action RequestExpand;
        public event Action RequestToggleXtraBot;
        public event Action RequestToggleXtraWorkMode;
        public event Action RequestToggleXtraBid;
        public event Action RequestToggleAuto;
        public event Action RequestToggleChat;
        public event Action RequestTradeScan;
        public event Action RequestScanNow;
        public event Action RequestScanWatchlist;
        public event Action<int> RequestSelectWatchlist;
        public event Action<int> RequestSelectChatPreset;
        public event Action RequestToggleClickThrough;

        public bool IsClickThrough { get { return _clickThrough; } }

        public OverlayWindow(AppConfig config)
        {
            _config = config;
            Title = "STALCRAFT Overlay HUD";
            Width = 820;
            Height = 510;
            MinWidth = 340;
            MinHeight = 52;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            Left = _config.OverlayX;
            Top = _config.OverlayY;

            BuildLayout();
            ApplyOpacity();
            SwitchOverlayTab(0);
            SetSizeMode(OverlaySizeMode.Full);

            LocationChanged += (s, e) =>
            {
                if (IsVisible)
                {
                    _config.OverlayX = (int)Left;
                    _config.OverlayY = (int)Top;
                }
            };

            Closing += (s, e) =>
            {
                if (!_allowClose)
                {
                    e.Cancel = true;
                    if (RequestExpand != null) RequestExpand();
                }
            };
        }

        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        private void BuildLayout()
        {
            _rootBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 11, 14, 21)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(48, 60, 84)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11)
            };

            var shell = new Grid();
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3) });
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var accentBar = new Border
            {
                Background = WpfTheme.Amber,
                CornerRadius = new CornerRadius(10, 10, 0, 0)
            };
            Grid.SetRow(accentBar, 0);
            shell.Children.Add(accentBar);

            var contentHost = new Grid();
            Grid.SetRow(contentHost, 1);

            BuildMicroBar();
            BuildFullChrome();

            contentHost.Children.Add(_microBarGrid);
            contentHost.Children.Add(_fullChromeGrid);
            shell.Children.Add(contentHost);

            _rootBorder.Child = shell;
            Content = _rootBorder;
        }

        private void BuildMicroBar()
        {
            _microBarGrid = new Grid
            {
                Margin = new Thickness(10, 4, 8, 4),
                Visibility = Visibility.Collapsed
            };
            _microBarGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (!_clickThrough && e.ButtonState == MouseButtonState.Pressed) DragMove();
            };

            _microBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _microBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            _microBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _microBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            _microBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _microDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = WpfTheme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            };

            _lblMicroStatus = new TextBlock
            {
                Text = "Ожидание (F3 / F4 / F6)",
                Foreground = WpfTheme.TextPrimary,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var microBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnMicroXtra = new Button { Content = "Xtra", Height = 26, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11, ToolTip = "Старт/Стоп Xtra Аукцион" };
            _btnMicroXtra.Style = (Style)Application.Current.Resources["BtnAmber"];
            _btnMicroXtra.Click += (s, e) => { if (RequestToggleXtraBot != null) RequestToggleXtraBot(); };

            _btnMicroChat = new Button { Content = "F4", Width = 32, Height = 26, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11, ToolTip = "Старт/Стоп автопиара (F4)" };
            _btnMicroChat.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnMicroChat.Click += (s, e) => { if (RequestToggleChat != null) RequestToggleChat(); };

            _btnMicroTrade = new Button { Content = "F3", Width = 32, Height = 26, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11, ToolTip = "Оценить обмен (F3)" };
            _btnMicroTrade.Style = (Style)Application.Current.Resources["BtnBlue"];
            _btnMicroTrade.Click += (s, e) => { if (RequestTradeScan != null) RequestTradeScan(); };

            var btnToMini = new Button { Content = "Мини", Height = 26, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            btnToMini.Style = (Style)Application.Current.Resources["BtnGhost"];
            btnToMini.Click += (s, e) => SetSizeMode(OverlaySizeMode.Mini);

            var btnToWin = new Button { Content = "Окно", Height = 26, Padding = new Thickness(8, 0, 8, 0), FontSize = 11 };
            btnToWin.Style = (Style)Application.Current.Resources["BtnAmber"];
            btnToWin.Click += (s, e) => { if (RequestExpand != null) RequestExpand(); };

            microBtns.Children.Add(_btnMicroXtra);
            microBtns.Children.Add(_btnMicroChat);
            microBtns.Children.Add(_btnMicroTrade);
            microBtns.Children.Add(btnToMini);
            microBtns.Children.Add(btnToWin);

            Grid.SetColumn(_microDot, 0);
            Grid.SetColumn(_lblMicroStatus, 2);
            Grid.SetColumn(microBtns, 4);
            _microBarGrid.Children.Add(_microDot);
            _microBarGrid.Children.Add(_lblMicroStatus);
            _microBarGrid.Children.Add(microBtns);
        }

        private void BuildFullChrome()
        {
            _fullChromeGrid = new Grid();
            _fullChromeGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) }); // Header
            _fullChromeGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });     // Status strip + Tabs
            _fullChromeGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Tab content

            // 1. Header
            var header = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(245, 16, 20, 29)),
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 0, 10, 0)
            };
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (!_clickThrough && e.ButtonState == MouseButtonState.Pressed) DragMove();
            };

            var hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new Border
            {
                Background = WpfTheme.AmberDark,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 0, 8, 0),
                Child = new TextBlock { Text = "SC HUD", Foreground = WpfTheme.Amber, FontWeight = FontWeights.Bold, FontSize = 10.5 }
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "OVERLAY",
                Foreground = WpfTheme.TextPrimary,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            });

            var rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _lblClickThrough = new TextBlock
            {
                Text = "F11: Клики",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            };
            _clickThroughBadge = new Border
            {
                Background = WpfTheme.BgCardAlt,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                Child = _lblClickThrough
            };
            _clickThroughBadge.MouseLeftButtonUp += (s, e) => { if (RequestToggleClickThrough != null) RequestToggleClickThrough(); };

            _btnModeMicro = new Button { Content = "Микро", Height = 26, Padding = new Thickness(9, 0, 9, 0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            _btnModeMicro.Click += (s, e) => SetSizeMode(OverlaySizeMode.Micro);

            _btnModeMini = new Button { Content = "Мини", Height = 26, Padding = new Thickness(9, 0, 9, 0), Margin = new Thickness(0, 0, 4, 0), FontSize = 11 };
            _btnModeMini.Click += (s, e) => SetSizeMode(OverlaySizeMode.Mini);

            _btnModeFull = new Button { Content = "Полный", Height = 26, Padding = new Thickness(9, 0, 9, 0), Margin = new Thickness(0, 0, 8, 0), FontSize = 11 };
            _btnModeFull.Click += (s, e) => SetSizeMode(OverlaySizeMode.Full);

            var btnExpand = new Button { Content = "Окно (F10)", Height = 26, Padding = new Thickness(10, 0, 10, 0), FontSize = 11 };
            btnExpand.Style = (Style)Application.Current.Resources["BtnAmber"];
            btnExpand.Click += (s, e) => { if (RequestExpand != null) RequestExpand(); };

            rightBtns.Children.Add(_clickThroughBadge);
            rightBtns.Children.Add(_btnModeMicro);
            rightBtns.Children.Add(_btnModeMini);
            rightBtns.Children.Add(_btnModeFull);
            rightBtns.Children.Add(btnExpand);

            Grid.SetColumn(titleStack, 0);
            Grid.SetColumn(rightBtns, 1);
            hGrid.Children.Add(titleStack);
            hGrid.Children.Add(rightBtns);
            header.Child = hGrid;
            Grid.SetRow(header, 0);
            _fullChromeGrid.Children.Add(header);

            // 2. Live Mini Status Strip + Wrapping Tab Bar (responsive across Mini & Full!)
            var subBar = new Grid { Margin = new Thickness(12, 8, 12, 0) };
            subBar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            subBar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var tabStrip = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            string[] tabTitles = { "Xtra Аукцион", "Ставки", "Находки", "Лоты (API)", "Авто-лот (F6)", "Автопиар (F4)", "Обмен (F3)" };
            _tabButtons = new Button[tabTitles.Length];
            for (int i = 0; i < tabTitles.Length; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Content = tabTitles[i],
                    Height = 26,
                    Padding = new Thickness(10, 0, 10, 0),
                    Margin = new Thickness(0, 0, 5, 5),
                    FontSize = 11.5
                };
                b.Click += (s, e) => SwitchOverlayTab(idx);
                _tabButtons[i] = b;
                tabStrip.Children.Add(b);
            }

            var liveStripGrid = new Grid();
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            liveStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _stripXtraDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblStripXtra = new TextBlock { Text = "Xtra: выкл", Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var xtraMini = new StackPanel { Orientation = Orientation.Horizontal };
            xtraMini.Children.Add(_stripXtraDot); xtraMini.Children.Add(_lblStripXtra);

            _stripAutoDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblStripAuto = new TextBlock { Text = "Лот: выкл", Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var autoMini = new StackPanel { Orientation = Orientation.Horizontal };
            autoMini.Children.Add(_stripAutoDot); autoMini.Children.Add(_lblStripAuto);

            _stripChatDot = new Ellipse { Width = 7, Height = 7, Fill = WpfTheme.TextMuted, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblStripChat = new TextBlock { Text = "Пиар: выкл", Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var chatMini = new StackPanel { Orientation = Orientation.Horizontal };
            chatMini.Children.Add(_stripChatDot); chatMini.Children.Add(_lblStripChat);

            _lblStripTrade = new TextBlock { Text = "Трейд: 0 ₽", Foreground = WpfTheme.TextSecondary, FontFamily = new FontFamily("Consolas"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(xtraMini, 0);
            Grid.SetColumn(autoMini, 2);
            Grid.SetColumn(chatMini, 4);
            Grid.SetColumn(_lblStripTrade, 6);
            liveStripGrid.Children.Add(xtraMini);
            liveStripGrid.Children.Add(autoMini);
            liveStripGrid.Children.Add(chatMini);
            liveStripGrid.Children.Add(_lblStripTrade);

            var liveCard = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(180, 20, 26, 36)),
                BorderBrush = WpfTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 5, 10, 5),
                Child = liveStripGrid
            };

            Grid.SetRow(tabStrip, 0);
            Grid.SetRow(liveCard, 1);
            subBar.Children.Add(tabStrip);
            subBar.Children.Add(liveCard);
            Grid.SetRow(subBar, 1);
            _fullChromeGrid.Children.Add(subBar);

            // 3. Tab Pages Host
            var tabHost = new Grid { Margin = new Thickness(12, 8, 12, 12) };
            _tabPages = new[]
            {
                BuildOverlayXtraAuctionTab(),
                BuildOverlayXtraBidTab(),
                BuildOverlayXtraHistoryTab(),
                BuildOverlayLotsTab(),
                BuildOverlayAutoTab(),
                BuildOverlayChatTab(),
                BuildOverlayTradeTab()
            };
            for (int i = 0; i < _tabPages.Length; i++)
                tabHost.Children.Add(_tabPages[i]);

            Grid.SetRow(tabHost, 2);
            _fullChromeGrid.Children.Add(tabHost);
        }

        private Grid BuildOverlayXtraAuctionTab()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var top = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stL = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _ovXtraDot = new Ellipse { Width = 8, Height = 8, Fill = WpfTheme.TextMuted, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
            _lblOvXtraStatus = new TextBlock { Text = "Остановлен", Foreground = WpfTheme.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            stL.Children.Add(_ovXtraDot);
            stL.Children.Add(_lblOvXtraStatus);

            var stR = new StackPanel { Orientation = Orientation.Horizontal };
            _btnOvXtraMode = new Button { Content = "Режим: Наблюдение", Height = 28, Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 11.5 };
            _btnOvXtraMode.Style = (Style)Application.Current.Resources["BtnGhost"];
            _btnOvXtraMode.Click += (s, e) => { if (RequestToggleXtraWorkMode != null) RequestToggleXtraWorkMode(); };

            _btnOvXtraToggle = new Button { Content = "▶ Старт Xtra", Height = 28, Padding = new Thickness(12, 0, 12, 0), FontSize = 11.5 };
            _btnOvXtraToggle.Style = (Style)Application.Current.Resources["BtnAmber"];
            _btnOvXtraToggle.Click += (s, e) => { if (RequestToggleXtraBot != null) RequestToggleXtraBot(); };
            stR.Children.Add(_btnOvXtraMode);
            stR.Children.Add(_btnOvXtraToggle);

            Grid.SetColumn(stL, 0); Grid.SetColumn(stR, 1);
            top.Children.Add(stL); top.Children.Add(stR);

            var kpis = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int c = 0; c < 3; c++) kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _lblOvXtraMatches = new TextBlock { Text = "0", Foreground = WpfTheme.Amber, FontSize = 16, FontWeight = FontWeights.Bold };
            _lblOvXtraBought = new TextBlock { Text = "0", Foreground = WpfTheme.Green, FontSize = 16, FontWeight = FontWeights.Bold };
            _lblOvXtraSpent = new TextBlock { Text = "0 ₽", Foreground = WpfTheme.TextPrimary, FontSize = 14, FontWeight = FontWeights.Bold };
            AddCompactKpi(kpis, 0, "Совпадения", _lblOvXtraMatches);
            AddCompactKpi(kpis, 1, "Куплено", _lblOvXtraBought);
            AddCompactKpi(kpis, 2, "Расходы", _lblOvXtraSpent);

            _ovXtraQuickFeedPanel = new StackPanel();
            var feedScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _ovXtraQuickFeedPanel };

            Grid.SetRow(top, 0); Grid.SetRow(kpis, 1); Grid.SetRow(feedScroll, 2);
            g.Children.Add(top); g.Children.Add(kpis); g.Children.Add(feedScroll);

            var card = WpfTheme.CreateCard(g, 12, "#121721", "#242E40");
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private Grid BuildOverlayXtraBidTab()
        {
            var st = new StackPanel();
            _lblOvBidLot = new TextBlock { Text = "Лот не выбран — выберите во вкладке «Ставки»", Foreground = WpfTheme.TextPrimary, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8), TextTrimming = TextTrimming.CharacterEllipsis };
            st.Children.Add(_lblOvBidLot);

            var kpis = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int c = 0; c < 4; c++) kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _lblOvBidPos = new TextBlock { Text = "—", Foreground = WpfTheme.TextSecondary, FontSize = 12.5, FontWeight = FontWeights.Bold };
            _lblOvBidCurrent = new TextBlock { Text = "—", Foreground = WpfTheme.TextPrimary, FontSize = 13.5, FontWeight = FontWeights.Bold };
            _lblOvBidNext = new TextBlock { Text = "—", Foreground = WpfTheme.Amber, FontSize = 13.5, FontWeight = FontWeights.Bold };
            _lblOvBidBuyout = new TextBlock { Text = "—", Foreground = WpfTheme.TextSecondary, FontSize = 13.5, FontWeight = FontWeights.Bold };
            AddCompactKpi(kpis, 0, "Позиция", _lblOvBidPos);
            AddCompactKpi(kpis, 1, "Ставка", _lblOvBidCurrent);
            AddCompactKpi(kpis, 2, "След.", _lblOvBidNext);
            AddCompactKpi(kpis, 3, "Выкуп", _lblOvBidBuyout);
            st.Children.Add(kpis);

            _btnOvBidToggle = new Button { Content = "▶ Наблюдать за ставкой", Height = 32 };
            _btnOvBidToggle.Style = (Style)Application.Current.Resources["BtnAmber"];
            _btnOvBidToggle.Click += (s, e) => { if (RequestToggleXtraBid != null) RequestToggleXtraBid(); };
            st.Children.Add(_btnOvBidToggle);

            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = st };
            var card = WpfTheme.CreateCard(sv, 12, "#121721", "#242E40");
            card.VerticalAlignment = VerticalAlignment.Top;
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private Grid BuildOverlayXtraHistoryTab()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var top = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.Children.Add(new TextBlock { Text = "История Наблюдателя (что бот счёл выгодным)", Foreground = WpfTheme.Amber, FontSize = 12, FontWeight = FontWeights.Bold });
            _lblOvHistCount = new TextBlock { Text = "0 шт.", Foreground = WpfTheme.TextSecondary, FontSize = 11.5 };
            Grid.SetColumn(_lblOvHistCount, 1);
            top.Children.Add(_lblOvHistCount);

            _ovHistPanel = new StackPanel();
            var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _ovHistPanel };

            Grid.SetRow(top, 0); Grid.SetRow(sv, 1);
            g.Children.Add(top); g.Children.Add(sv);

            var card = WpfTheme.CreateCard(g, 12, "#121721", "#242E40");
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private static void AddCompactKpi(Grid g, int col, string cap, TextBlock val)
        {
            var box = new Border
            {
                Background = WpfTheme.BgInput,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(col == 0 ? 0 : 6, 0, 0, 0)
            };
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = cap, Foreground = WpfTheme.TextMuted, FontSize = 10.5, Margin = new Thickness(0, 0, 0, 2) });
            st.Children.Add(val);
            box.Child = st;
            Grid.SetColumn(box, col);
            g.Children.Add(box);
        }

        private Grid BuildOverlayLotsTab()
        {
            var scanGrid = new Grid();
            scanGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            scanGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            scanGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var scanBar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            scanBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            scanBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            scanBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            scanBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });

            _lblScanHeader = new TextBlock
            {
                Text = "Выгодные лоты",
                Foreground = WpfTheme.Amber,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };

            _cmbWatchlistQuick = new ComboBox { Height = 28, Margin = new Thickness(8, 0, 8, 0) };
            _cmbWatchlistQuick.SelectionChanged += (s, e) =>
            {
                if (RequestSelectWatchlist != null && _cmbWatchlistQuick.SelectedIndex >= 0)
                    RequestSelectWatchlist(_cmbWatchlistQuick.SelectedIndex);
            };

            var btnScan = new Button { Content = "Обновить", Height = 28, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(0, 0, 6, 0), FontSize = 11.5 };
            btnScan.Style = (Style)Application.Current.Resources["BtnBlue"];
            btnScan.Click += (s, e) => { if (RequestScanNow != null) RequestScanNow(); };

            var btnScanList = new Button { Content = "Все сохран.", Height = 28, Padding = new Thickness(8, 0, 8, 0), FontSize = 11.5 };
            btnScanList.Style = (Style)Application.Current.Resources["BtnGreen"];
            btnScanList.Click += (s, e) => { if (RequestScanWatchlist != null) RequestScanWatchlist(); };

            Grid.SetColumn(_lblScanHeader, 0); Grid.SetColumn(_cmbWatchlistQuick, 1); Grid.SetColumn(btnScan, 2); Grid.SetColumn(btnScanList, 3);
            scanBar.Children.Add(_lblScanHeader); scanBar.Children.Add(_cmbWatchlistQuick); scanBar.Children.Add(btnScan); scanBar.Children.Add(btnScanList);

            _lstDeals = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                ItemTemplate = WpfTheme.CreateOverlayDealTemplate()
            };
            VirtualizingPanel.SetIsVirtualizing(_lstDeals, true);
            VirtualizingPanel.SetVirtualizationMode(_lstDeals, VirtualizationMode.Recycling);

            _lblBestMath = new TextBlock
            {
                Text = "Нажмите «Обновить» для поиска выгодных лотов...",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 11.5,
                Margin = new Thickness(0, 6, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            Grid.SetRow(scanBar, 0); Grid.SetRow(_lstDeals, 1); Grid.SetRow(_lblBestMath, 2);
            scanGrid.Children.Add(scanBar); scanGrid.Children.Add(_lstDeals); scanGrid.Children.Add(_lblBestMath);

            var card = WpfTheme.CreateCard(scanGrid, 12, "#121721", "#242E40");
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private Grid BuildOverlayAutoTab()
        {
            var stack = new StackPanel();

            var top = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblAutoPhase = new TextBlock
            {
                Text = "Ожидает запуска",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _lblAutoTimer = new TextBlock
            {
                Text = "0.0 с",
                Foreground = WpfTheme.Amber,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _lblAutoCounter = new TextBlock
            {
                Text = "Циклов: 0",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(_lblAutoPhase, 0);
            Grid.SetColumn(_lblAutoTimer, 1);
            Grid.SetColumn(_lblAutoCounter, 3);
            top.Children.Add(_lblAutoPhase);
            top.Children.Add(_lblAutoTimer);
            top.Children.Add(_lblAutoCounter);

            _autoProgress = new ProgressBar { Minimum = 0, Maximum = 100, Value = 0, Height = 10, Margin = new Thickness(0, 0, 0, 12) };

            _btnAutoToggle = new Button { Content = "▶  Запустить авто-лот (F6)", Height = 36 };
            _btnAutoToggle.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnAutoToggle.Click += (s, e) => { if (RequestToggleAuto != null) RequestToggleAuto(); };

            stack.Children.Add(top);
            stack.Children.Add(_autoProgress);
            stack.Children.Add(_btnAutoToggle);

            var card = WpfTheme.CreateCard(stack, 14, "#121721", "#242E40");
            card.VerticalAlignment = VerticalAlignment.Top;
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private Grid BuildOverlayChatTab()
        {
            var stack = new StackPanel();

            var top = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblChatPhase = new TextBlock
            {
                Text = "Готов к автопиару",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _lblChatTimer = new TextBlock
            {
                Text = "0.0 с",
                Foreground = WpfTheme.Blue,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _lblChatCounter = new TextBlock
            {
                Text = "Отправлено: 0",
                Foreground = WpfTheme.TextSecondary,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(_lblChatPhase, 0);
            Grid.SetColumn(_lblChatTimer, 1);
            Grid.SetColumn(_lblChatCounter, 3);
            top.Children.Add(_lblChatPhase);
            top.Children.Add(_lblChatTimer);
            top.Children.Add(_lblChatCounter);

            _chatProgress = new ProgressBar { Minimum = 0, Maximum = 100, Value = 0, Height = 10, Foreground = WpfTheme.Blue, Margin = new Thickness(0, 0, 0, 12) };

            var act = new Grid();
            act.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            act.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            act.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });

            _cmbOverlayPresets = new ComboBox { Height = 36 };
            _cmbOverlayPresets.SelectionChanged += (s, e) =>
            {
                if (!_syncingPresets && _cmbOverlayPresets.SelectedIndex >= 0 && RequestSelectChatPreset != null)
                    RequestSelectChatPreset(_cmbOverlayPresets.SelectedIndex);
            };

            _btnChatToggle = new Button { Content = "▶  Пиар (F4)", Height = 36 };
            _btnChatToggle.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnChatToggle.Click += (s, e) => { if (RequestToggleChat != null) RequestToggleChat(); };

            Grid.SetColumn(_cmbOverlayPresets, 0);
            Grid.SetColumn(_btnChatToggle, 2);
            act.Children.Add(_cmbOverlayPresets);
            act.Children.Add(_btnChatToggle);

            stack.Children.Add(top);
            stack.Children.Add(_chatProgress);
            stack.Children.Add(act);

            var card = WpfTheme.CreateCard(stack, 14, "#121721", "#242E40");
            card.VerticalAlignment = VerticalAlignment.Top;
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private Grid BuildOverlayTradeTab()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var head = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblTradeStatus = new TextBlock
            {
                Text = "Откройте обмен и нажмите F3",
                Foreground = WpfTheme.TextPrimary,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _lblTradeTotal = new TextBlock
            {
                Text = "0 ₽",
                Foreground = WpfTheme.Amber,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _btnTradeScan = new Button { Content = "▶ Оценка (F3)", Height = 32, Padding = new Thickness(14, 0, 14, 0) };
            _btnTradeScan.Style = (Style)Application.Current.Resources["BtnGreen"];
            _btnTradeScan.Click += (s, e) => { if (RequestTradeScan != null) RequestTradeScan(); };

            Grid.SetColumn(_lblTradeStatus, 0);
            Grid.SetColumn(_lblTradeTotal, 2);
            Grid.SetColumn(_btnTradeScan, 4);
            head.Children.Add(_lblTradeStatus);
            head.Children.Add(_lblTradeTotal);
            head.Children.Add(_btnTradeScan);

            _tradeItemsPanel = new StackPanel();
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _tradeItemsPanel
            };

            Grid.SetRow(head, 0);
            Grid.SetRow(scroll, 1);
            g.Children.Add(head);
            g.Children.Add(scroll);

            var card = WpfTheme.CreateCard(g, 12, "#121721", "#242E40");
            var wrap = new Grid();
            wrap.Children.Add(card);
            return wrap;
        }

        private void SwitchOverlayTab(int idx)
        {
            _activeTab = idx;
            for (int i = 0; i < _tabPages.Length; i++)
            {
                bool active = i == idx;
                _tabPages[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                _tabButtons[i].Style = (Style)Application.Current.Resources[active ? "BtnAmber" : "BtnGhost"];
            }
        }

        private void SetSizeMode(OverlaySizeMode mode)
        {
            _sizeMode = mode;
            if (mode == OverlaySizeMode.Micro)
            {
                _fullChromeGrid.Visibility = Visibility.Collapsed;
                _microBarGrid.Visibility = Visibility.Visible;
                ResizeMode = ResizeMode.NoResize;
                Width = 420;
                Height = 52;
            }
            else if (mode == OverlaySizeMode.Mini)
            {
                _microBarGrid.Visibility = Visibility.Collapsed;
                _fullChromeGrid.Visibility = Visibility.Visible;
                ResizeMode = ResizeMode.CanResizeWithGrip;
                Width = 560;
                Height = 305;
            }
            else
            {
                _microBarGrid.Visibility = Visibility.Collapsed;
                _fullChromeGrid.Visibility = Visibility.Visible;
                ResizeMode = ResizeMode.CanResizeWithGrip;
                Width = 820;
                Height = 510;
            }

            if (_btnModeMicro != null)
            {
                _btnModeMicro.Style = (Style)Application.Current.Resources[mode == OverlaySizeMode.Micro ? "BtnAmber" : "BtnGhost"];
                _btnModeMini.Style = (Style)Application.Current.Resources[mode == OverlaySizeMode.Mini ? "BtnAmber" : "BtnGhost"];
                _btnModeFull.Style = (Style)Application.Current.Resources[mode == OverlaySizeMode.Full ? "BtnAmber" : "BtnGhost"];
            }
        }

        public void ApplyOpacity()
        {
            int pct = Math.Max(45, Math.Min(100, _config.OverlayOpacityPct));
            Opacity = pct / 100.0;
        }

        public void SetClickThrough(bool enabled)
        {
            _clickThrough = enabled;
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) NativeMethods.SetClickThrough(hwnd, enabled);

            _lblClickThrough.Text = enabled ? "F11: Сквозь клики" : "F11: Клики";
            _clickThroughBadge.Background = enabled ? WpfTheme.AmberDark : WpfTheme.BgCardAlt;
            _lblClickThrough.Foreground = enabled ? WpfTheme.Amber : WpfTheme.TextSecondary;
        }

        public void UpdateWatchlist(IList<WatchlistEntry> items, int selectedIndex)
        {
            _cmbWatchlistQuick.Items.Clear();
            if (items != null)
            {
                foreach (WatchlistEntry e in items)
                    _cmbWatchlistQuick.Items.Add(e.ItemName + " (от " + e.MinAmount + ")");
                if (selectedIndex >= 0 && selectedIndex < _cmbWatchlistQuick.Items.Count)
                    _cmbWatchlistQuick.SelectedIndex = selectedIndex;
            }
        }

        public void UpdateChatPresets(IList<ChatPreset> presets, int selectedIndex)
        {
            if (_cmbOverlayPresets == null) return;
            _syncingPresets = true;
            try
            {
                _cmbOverlayPresets.Items.Clear();
                if (presets != null)
                {
                    foreach (ChatPreset p in presets)
                        _cmbOverlayPresets.Items.Add(p.Name);
                    if (selectedIndex >= 0 && selectedIndex < _cmbOverlayPresets.Items.Count)
                        _cmbOverlayPresets.SelectedIndex = selectedIndex;
                }
            }
            finally
            {
                _syncingPresets = false;
            }
        }

        public void UpdateAutoStatus(bool running, string text, double progressPct, int cycles)
        {
            if (!IsVisible) return;
            _lastAutoCycles = cycles;
            if (_lastAutoText != text)
            {
                _lastAutoText = text;
                string phase, timer;
                SplitPhaseAndTimer(text, out phase, out timer);
                _lblAutoPhase.Text = phase;
                _lblAutoTimer.Text = timer;
                _lblStripAuto.Text = running ? string.Format("Лот [{0}]: {1}", cycles, string.IsNullOrEmpty(timer) ? phase : timer) : "Лот: выкл";
                _lblStripAuto.Foreground = running ? WpfTheme.Green : WpfTheme.TextMuted;
                _stripAutoDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;
            }
            _lblAutoCounter.Text = string.Format("Циклов: {0}", cycles);

            if (Math.Abs(_lastAutoPct - progressPct) > 0.05)
            {
                _lastAutoPct = progressPct;
                WpfTheme.SetProgressSmooth(_autoProgress, progressPct);
            }
            if (_lastAutoRunning != running)
            {
                _lastAutoRunning = running;
                _btnAutoToggle.Content = running ? "■  Стоп авто-лот (F6)" : "▶  Запустить авто-лот (F6)";
                _btnAutoToggle.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGreen"];
            }
            RefreshMicroSummary();
        }

        public void UpdateChatStatus(bool running, string text, double progressPct, int sentCount)
        {
            if (!IsVisible) return;
            _lastChatSent = sentCount;
            if (_lastChatText != text)
            {
                _lastChatText = text;
                string phase, timer;
                SplitPhaseAndTimer(text, out phase, out timer);
                _lblChatPhase.Text = phase;
                _lblChatTimer.Text = timer;
                _lblStripChat.Text = running ? string.Format("Пиар [{0}]: {1}", sentCount, string.IsNullOrEmpty(timer) ? phase : timer) : "Пиар: выкл";
                _lblStripChat.Foreground = running ? WpfTheme.Blue : WpfTheme.TextMuted;
                _stripChatDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;
            }
            _lblChatCounter.Text = string.Format("Отправлено: {0}", sentCount);

            if (Math.Abs(_lastChatPct - progressPct) > 0.05)
            {
                _lastChatPct = progressPct;
                WpfTheme.SetProgressSmooth(_chatProgress, progressPct);
            }
            if (_lastChatRunning != running)
            {
                _lastChatRunning = running;
                _btnChatToggle.Content = running ? "■  Стоп пиар (F4)" : "▶  Пиар (F4)";
                _btnChatToggle.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGreen"];
                _btnMicroChat.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnGreen"];
            }
            RefreshMicroSummary();
        }

        public void UpdateXtraAuctionState(bool running, string statusText, bool observationMode, int matches, int purchases, long expenses, long budget)
        {
            _lastXtraRunning = running;
            _lastXtraText = string.IsNullOrEmpty(statusText) ? (running ? "Работает" : "Остановлен") : statusText;
            _lastXtraMatches = matches;

            if (_lblOvXtraStatus != null) _lblOvXtraStatus.Text = _lastXtraText;
            if (_ovXtraDot != null) _ovXtraDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;
            if (_btnOvXtraMode != null)
                _btnOvXtraMode.Content = observationMode ? "Режим: Наблюдение" : "Режим: Автовыкуп";
            if (_btnOvXtraToggle != null)
            {
                _btnOvXtraToggle.Content = running ? "■ Стоп Xtra" : "▶ Старт Xtra";
                _btnOvXtraToggle.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnAmber"];
            }
            if (_btnMicroXtra != null)
                _btnMicroXtra.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnAmber"];
            if (_lblOvXtraMatches != null) _lblOvXtraMatches.Text = matches.ToString();
            if (_lblOvXtraBought != null) _lblOvXtraBought.Text = purchases.ToString();
            if (_lblOvXtraSpent != null) _lblOvXtraSpent.Text = XtraCalculatorService.FormatRub(expenses);

            if (_lblStripXtra != null)
            {
                _lblStripXtra.Text = running
                    ? string.Format("Xtra ({0}): совп. {1}", observationMode ? "Набл" : "Выкуп", matches)
                    : "Xtra: выкл";
                _lblStripXtra.Foreground = running ? WpfTheme.Amber : WpfTheme.TextMuted;
            }
            if (_stripXtraDot != null) _stripXtraDot.Fill = running ? WpfTheme.Green : WpfTheme.TextMuted;

            RefreshMicroSummary();
        }

        public void UpdateXtraObserverHistory(IList<XtraJournalEntry> entries)
        {
            if (_ovHistPanel == null || _ovXtraQuickFeedPanel == null) return;
            _ovHistPanel.Children.Clear();
            _ovXtraQuickFeedPanel.Children.Clear();

            int shown = 0;
            if (entries != null)
            {
                foreach (XtraJournalEntry e in entries)
                {
                    if (e.Kind != "Совпадение" && e.Kind != "Покупка") continue;
                    shown++;
                    if (shown <= 35)
                        _ovHistPanel.Children.Add(CreateOvHistoryRow(e));
                    if (shown <= 5)
                        _ovXtraQuickFeedPanel.Children.Add(CreateOvHistoryRow(e));
                }
            }

            if (shown == 0)
            {
                _ovHistPanel.Children.Add(new TextBlock
                {
                    Text = "Пока нет находок. Запустите «Наблюдение» — здесь появятся все лоты, которые бот счёл выгодными.",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap
                });
                _ovXtraQuickFeedPanel.Children.Add(new TextBlock
                {
                    Text = "Находок пока нет — запустите Xtra в режиме Наблюдения или Автовыкупа.",
                    Foreground = WpfTheme.TextMuted,
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            if (_lblOvHistCount != null) _lblOvHistCount.Text = shown + " шт.";
        }

        private static Border CreateOvHistoryRow(XtraJournalEntry e)
        {
            bool isBuy = e.Kind == "Покупка";
            var st = new StackPanel();
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            top.Children.Add(new TextBlock { Text = e.Timestamp.ToString("HH:mm:ss"), Foreground = WpfTheme.TextMuted, FontFamily = new FontFamily("Consolas"), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center });

            var pill = new Border
            {
                Background = new SolidColorBrush(isBuy ? Color.FromRgb(25, 48, 34) : Color.FromRgb(38, 30, 18)),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = isBuy ? "КУПЛЕНО" : "ВЗЯЛ БЫ", Foreground = isBuy ? WpfTheme.Green : WpfTheme.Amber, FontSize = 9.5, FontWeight = FontWeights.Bold }
            };
            Grid.SetColumn(pill, 1); top.Children.Add(pill);

            var n = new TextBlock
            {
                Text = string.Format("{0} × {1} шт.", e.ItemName ?? "—", Math.Max(1, e.Quantity)),
                Foreground = WpfTheme.TextPrimary,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(n, 2); top.Children.Add(n);

            var p = new TextBlock
            {
                Text = e.TotalPrice > 0 ? XtraCalculatorService.FormatRub(e.TotalPrice) : "",
                Foreground = isBuy ? WpfTheme.Green : WpfTheme.Amber,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            Grid.SetColumn(p, 3); top.Children.Add(p);

            st.Children.Add(top);
            if (!string.IsNullOrEmpty(e.Message))
            {
                st.Children.Add(new TextBlock
                {
                    Text = e.Message,
                    Foreground = WpfTheme.TextSecondary,
                    FontSize = 10.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }

            return new Border
            {
                Background = WpfTheme.BgInput,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 5),
                Child = st
            };
        }

        public void UpdateXtraBidState(bool running, XtraBidSession session)
        {
            if (_lblOvBidLot == null) return;
            if (session == null || (session.CurrentBid <= 0 && session.BuyoutPrice <= 0))
            {
                _lblOvBidLot.Text = "Лот не выбран — выберите во вкладке «Ставки»";
                _lblOvBidPos.Text = "—";
                _lblOvBidCurrent.Text = "—";
                _lblOvBidNext.Text = "—";
                _lblOvBidBuyout.Text = "—";
            }
            else
            {
                _lblOvBidLot.Text = string.Format("{0} ({1} шт.)", session.LotName, Math.Max(1, session.Quantity));
                _lblOvBidPos.Text = session.PositionText;
                _lblOvBidPos.Foreground = session.MyLastBid <= 0 ? WpfTheme.TextPrimary : (session.IsLeading ? WpfTheme.Green : WpfTheme.Red);
                _lblOvBidCurrent.Text = XtraCalculatorService.FormatRub(session.CurrentBid);
                _lblOvBidNext.Text = XtraCalculatorService.FormatRub(session.NextBid);
                _lblOvBidBuyout.Text = XtraCalculatorService.FormatRub(session.BuyoutPrice);
            }
            if (_btnOvBidToggle != null)
            {
                _btnOvBidToggle.Content = running ? "■ Стоп мониторинг" : "▶ Наблюдать за ставкой";
                _btnOvBidToggle.Style = (Style)Application.Current.Resources[running ? "BtnRed" : "BtnAmber"];
            }
        }

        private void RefreshMicroSummary()
        {
            if (_lblMicroStatus == null) return;
            if (_lastXtraRunning)
            {
                _lblMicroStatus.Text = string.Format("Xtra: {0} | Совп: {1}", _lastXtraText, _lastXtraMatches);
                _microDot.Fill = WpfTheme.Green;
            }
            else if (_lastChatRunning)
            {
                string ph, tm;
                SplitPhaseAndTimer(_lastChatText, out ph, out tm);
                _lblMicroStatus.Text = string.Format("Пиар [{0}]: {1}", _lastChatSent, string.IsNullOrEmpty(tm) ? ph : tm);
                _microDot.Fill = WpfTheme.Green;
            }
            else if (_lastAutoRunning)
            {
                string ph, tm;
                SplitPhaseAndTimer(_lastAutoText, out ph, out tm);
                _lblMicroStatus.Text = string.Format("Лот [{0}]: {1}", _lastAutoCycles, string.IsNullOrEmpty(tm) ? ph : tm);
                _microDot.Fill = WpfTheme.Green;
            }
            else
            {
                _lblMicroStatus.Text = _microSummary;
                _microDot.Fill = WpfTheme.TextMuted;
            }
        }

        private static void SplitPhaseAndTimer(string raw, out string phase, out string timer)
        {
            phase = raw ?? "";
            timer = "";
            if (string.IsNullOrEmpty(raw)) return;
            int open = raw.LastIndexOf('(');
            int close = raw.LastIndexOf(')');
            if (open > 0 && close > open)
            {
                phase = raw.Substring(0, open).Trim();
                timer = raw.Substring(open + 1, close - open - 1).Trim();
            }
        }

        public void UpdateTradeStatus(string text, bool ok)
        {
            if (_lblTradeStatus == null) return;
            _lblTradeStatus.Text = text ?? "";
            _lblTradeStatus.Foreground = ok ? WpfTheme.Green : WpfTheme.Amber;
            _lblStripTrade.Text = text ?? "Трейд";
            _lblStripTrade.Foreground = ok ? WpfTheme.Green : WpfTheme.Amber;
            _microSummary = text ?? "Трейд";
            RefreshMicroSummary();
        }

        public void UpdateTradeScanResult(TradeScanResult scan, bool applied)
        {
            if (_tradeItemsPanel == null) return;
            _tradeItemsPanel.Children.Clear();
            if (scan == null || !scan.SectionFound)
            {
                _lblTradeTotal.Text = "0 ₽";
                _lblTradeTotal.Foreground = WpfTheme.Amber;
                return;
            }

            _lblTradeTotal.Text = ProfitCalculator.FormatRub(scan.TotalSum);
            _lblTradeTotal.Foreground = scan.TotalSum > 0 ? WpfTheme.Green : WpfTheme.Amber;

            foreach (TradeLineResult l in scan.Lines)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var left = new TextBlock
                {
                    Text = string.Format("{0} × {1} шт.", l.ItemName, l.Quantity),
                    Foreground = l.IsMatched ? WpfTheme.TextPrimary : WpfTheme.TextMuted,
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                var right = new TextBlock
                {
                    Text = l.IsMatched ? ProfitCalculator.FormatRub(l.LineTotal) : "нет цены",
                    Foreground = l.IsMatched ? WpfTheme.Green : WpfTheme.TextMuted,
                    FontSize = 12,
                    FontWeight = l.IsMatched ? FontWeights.Bold : FontWeights.Normal
                };
                Grid.SetColumn(left, 0); Grid.SetColumn(right, 1);
                row.Children.Add(left); row.Children.Add(right);
                _tradeItemsPanel.Children.Add(new Border
                {
                    Background = WpfTheme.BgInput,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 0, 4),
                    Child = row
                });
            }
        }

        public void UpdateDeals(string headerText, IList<LotDisplayRow> rows)
        {
            _lblScanHeader.Text = headerText;
            var subset = new List<LotDisplayRow>();
            if (rows != null)
            {
                int limit = Math.Min(30, rows.Count);
                for (int i = 0; i < limit; i++)
                {
                    if (rows[i].Source != null && rows[i].Source.NetProfit > 0)
                        subset.Add(rows[i]);
                }
            }

            _lstDeals.ItemsSource = subset;

            if (subset.Count > 0 && subset[0].Source != null)
            {
                ProfitAnalysis best = subset[0].Source;
                _lblBestMath.Text = string.Format("Лучший: {0} × {1} шт — выгода {2}",
                    best.ItemName, best.Amount, ProfitCalculator.FormatSignedRub(best.NetProfit));
                _lblBestMath.Foreground = WpfTheme.Green;
            }
            else
            {
                _lblBestMath.Text = "Выгодных лотов под заданные фильтры не найдено.";
                _lblBestMath.Foreground = WpfTheme.TextMuted;
            }
        }
    }
}
