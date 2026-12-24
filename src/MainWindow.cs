using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace AntigravityProxySetup
{
    public sealed class MainWindow : Window
    {
        private sealed class AppRowControls
        {
            public AppSpec Spec;
            public AppDetectionResult LastDetection;
            public Border SubCard;
            public CheckBox CheckBox;
            public TextBlock NameText;
            public Border DetectBadge;
            public TextBlock DetectBadgeText;
            public Border ShortcutBadge;
            public TextBlock ShortcutBadgeText;
            public Button RestoreButton;
            public StackPanel BodyPanel;
            public TextBox PathBox;
            public Button BrowseButton;
            public CheckBox PreserveArgsCheck;
            public TextBlock ExtraArgsLabel;
            public TextBox ExtraArgsBox;
            public Button ResetArgsButton;
            public TextBlock CurrentArgsHint;
        }

        private readonly AppSpec _agSpec = AppSpec.CreateAntigravity();
        private readonly AppSpec _gemSpec = AppSpec.CreateGemini();
        private AppRowControls _agRow;
        private AppRowControls _gemRow;

        private SystemProxyStatus _lastSysStatus;
        private List<int> _lastListeningPorts = new List<int>();
        private bool _isBusy;

        // Header
        private TextBlock _headerTitle;
        private TextBlock _headerSubtitle;
        private Button _langButton;
        private Button _rescanButton;

        // Section 1
        private TextBlock _secAppsTitle;

        // Section 2
        private TextBlock _secProxyTitle;
        private Border _sysStatusBanner;
        private TextBlock _sysStatusText;
        private TextBlock _localPortsLabel;
        private WrapPanel _portChipsPanel;
        private RadioButton _rbSystem;
        private TextBlock _rbSystemTitle;
        private TextBlock _rbSystemDesc;
        private CheckBox _chkUpdateSysProxy;
        private RadioButton _rbDedicated;
        private TextBlock _rbDedicatedTitle;
        private TextBlock _rbDedicatedDesc;
        private TextBlock _addressLabel;
        private TextBox _addressBox;
        private Button _testButton;
        private TextBlock _probeText;

        // Footer
        private TextBlock _footerStatus;
        private Button _applyButton;

        // Brushes
        private static readonly SolidColorBrush BgCanvas = BrushFromHex("#F3F6FA");
        private static readonly SolidColorBrush BgCard = BrushFromHex("#FFFFFF");
        private static readonly SolidColorBrush BgSubCard = BrushFromHex("#F8FAFC");
        private static readonly SolidColorBrush BorderCard = BrushFromHex("#E2E8F0");
        private static readonly SolidColorBrush TextPrimary = BrushFromHex("#0F172A");
        private static readonly SolidColorBrush TextSecondary = BrushFromHex("#475569");
        private static readonly SolidColorBrush TextMuted = BrushFromHex("#64748B");
        private static readonly SolidColorBrush AccentBlue = BrushFromHex("#2563EB");
        private static readonly SolidColorBrush AccentBlueHover = BrushFromHex("#1D4ED8");
        private static readonly SolidColorBrush GreenBg = BrushFromHex("#DCFCE7");
        private static readonly SolidColorBrush GreenFg = BrushFromHex("#15803D");
        private static readonly SolidColorBrush BlueBg = BrushFromHex("#DBEAFE");
        private static readonly SolidColorBrush BlueFg = BrushFromHex("#1D4ED8");
        private static readonly SolidColorBrush AmberBg = BrushFromHex("#FEF3C7");
        private static readonly SolidColorBrush AmberFg = BrushFromHex("#B45309");
        private static readonly SolidColorBrush SlateBg = BrushFromHex("#F1F5F9");
        private static readonly SolidColorBrush SlateFg = BrushFromHex("#475569");
        private static readonly SolidColorBrush RedFg = BrushFromHex("#B91C1C");

        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable, Microsoft YaHei UI, Segoe UI");

        public MainWindow()
        {
            Width = 740;
            Height = 760;
            MinWidth = 660;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgCanvas;
            FontFamily = UiFont;
            FontSize = 13;
            Foreground = TextPrimary;

            BuildUi();
            ApplyLocalization();
            UpdateAddressInputState();

            Loaded += async delegate
            {
                await RefreshAllAsync(true);
            };
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        private void BuildUi()
        {
            var root = new DockPanel { LastChildFill = true };

            // Top Header
            var headerBorder = new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 14, 20, 14)
            };
            DockPanel.SetDock(headerBorder, Dock.Top);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            _headerTitle = new TextBlock
            {
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary
            };
            _headerSubtitle = new TextBlock
            {
                FontSize = 12,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 3, 0, 0)
            };
            titleStack.Children.Add(_headerTitle);
            titleStack.Children.Add(_headerSubtitle);
            Grid.SetColumn(titleStack, 0);
            headerGrid.Children.Add(titleStack);

            var headerButtons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            _rescanButton = CreateSecondaryButton("", 10, 6);
            _rescanButton.Margin = new Thickness(0, 0, 8, 0);
            _rescanButton.Click += async delegate { await RefreshAllAsync(false); };

            _langButton = CreateSecondaryButton("", 10, 6);
            _langButton.MinWidth = 52;
            _langButton.Click += delegate
            {
                Localization.IsZh = !Localization.IsZh;
                ApplyLocalization();
                RefreshBadgesAndStatusText();
            };

            headerButtons.Children.Add(_rescanButton);
            headerButtons.Children.Add(_langButton);
            Grid.SetColumn(headerButtons, 1);
            headerGrid.Children.Add(headerButtons);

            headerBorder.Child = headerGrid;
            root.Children.Add(headerBorder);

            // Bottom Footer Bar
            var footerBorder = new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(20, 12, 20, 12)
            };
            DockPanel.SetDock(footerBorder, Dock.Bottom);

            var footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _footerStatus = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TextSecondary,
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(_footerStatus, 0);
            footerGrid.Children.Add(_footerStatus);

            _applyButton = CreatePrimaryButton("", 20, 8);
            _applyButton.Click += async delegate { await OnApplyClickAsync(); };
            Grid.SetColumn(_applyButton, 1);
            footerGrid.Children.Add(_applyButton);

            footerBorder.Child = footerGrid;
            root.Children.Add(footerBorder);

            // Main Scrollable Content
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(20, 16, 20, 16)
            };

            var contentStack = new StackPanel();
            contentStack.Children.Add(BuildAppsCard());
            contentStack.Children.Add(BuildProxyCard());

            scroll.Content = contentStack;
            root.Children.Add(scroll);
            Content = root;
        }

        private Border BuildCard(out StackPanel body)
        {
            body = new StackPanel();
            return new Border
            {
                Background = BgCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 14),
                Child = body
            };
        }

        private UIElement BuildAppsCard()
        {
            StackPanel body;
            Border card = BuildCard(out body);

            _secAppsTitle = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary,
                Margin = new Thickness(0, 0, 0, 12)
            };
            body.Children.Add(_secAppsTitle);

            _agRow = BuildAppSubCard(_agSpec, false);
            _gemRow = BuildAppSubCard(_gemSpec, true);

            body.Children.Add(_agRow.SubCard);
            body.Children.Add(_gemRow.SubCard);

            return card;
        }

        private AppRowControls BuildAppSubCard(AppSpec spec, bool isLast)
        {
            var outerStack = new StackPanel();

            // Header row: [x] AppName [Detected] [Proxy: ...]      [Restore]
            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftFlow = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var chk = new CheckBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            var nameText = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TextPrimary
            };

            TextBlock detectBadgeText;
            Border detectBadge = CreateBadge(out detectBadgeText);
            detectBadge.Margin = new Thickness(10, 0, 0, 0);

            TextBlock scBadgeText;
            Border scBadge = CreateBadge(out scBadgeText);
            scBadge.Margin = new Thickness(6, 0, 0, 0);

            leftFlow.Children.Add(chk);
            leftFlow.Children.Add(nameText);
            leftFlow.Children.Add(detectBadge);
            leftFlow.Children.Add(scBadge);
            Grid.SetColumn(leftFlow, 0);
            topGrid.Children.Add(leftFlow);

            var restoreBtn = CreateDangerOutlineButton("", 10, 4);
            restoreBtn.FontSize = 12;
            restoreBtn.VerticalAlignment = VerticalAlignment.Center;
            restoreBtn.Margin = new Thickness(8, 0, 0, 0);
            restoreBtn.IsEnabled = false;
            Grid.SetColumn(restoreBtn, 1);
            topGrid.Children.Add(restoreBtn);

            outerStack.Children.Add(topGrid);

            // Body panel (indented under checkbox)
            var bodyPanel = new StackPanel { Margin = new Thickness(22, 0, 0, 0) };

            // Path row
            var pathGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var pathBox = CreateTextBox();
            Grid.SetColumn(pathBox, 0);
            pathGrid.Children.Add(pathBox);

            var browseBtn = CreateSecondaryButton("", 12, 5);
            browseBtn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(browseBtn, 1);
            pathGrid.Children.Add(browseBtn);
            bodyPanel.Children.Add(pathGrid);

            // Per-app preserve args checkbox
            var preserveChk = new CheckBox
            {
                IsChecked = true,
                FontSize = 12,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 0, 0, 6)
            };
            bodyPanel.Children.Add(preserveChk);

            // Per-app extra args row
            var extraGrid = new Grid();
            extraGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            extraGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            extraGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var extraLabel = new TextBlock
            {
                FontSize = 12,
                Foreground = TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(extraLabel, 0);
            extraGrid.Children.Add(extraLabel);

            var extraBox = CreateTextBox();
            extraBox.Padding = new Thickness(7, 4, 7, 4);
            extraBox.FontSize = 12;
            Grid.SetColumn(extraBox, 1);
            extraGrid.Children.Add(extraBox);

            var resetArgsBtn = CreateSecondaryButton("", 10, 4);
            resetArgsBtn.FontSize = 12;
            resetArgsBtn.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(resetArgsBtn, 2);
            extraGrid.Children.Add(resetArgsBtn);
            bodyPanel.Children.Add(extraGrid);

            // Current detected launch args hint
            var currentArgsHint = new TextBlock
            {
                FontSize = 11.5,
                Foreground = TextMuted,
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed
            };
            bodyPanel.Children.Add(currentArgsHint);

            outerStack.Children.Add(bodyPanel);

            var subCard = new Border
            {
                Background = BgSubCard,
                BorderBrush = BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, isLast ? 0 : 10),
                Child = outerStack
            };

            var controls = new AppRowControls
            {
                Spec = spec,
                SubCard = subCard,
                CheckBox = chk,
                NameText = nameText,
                DetectBadge = detectBadge,
                DetectBadgeText = detectBadgeText,
                ShortcutBadge = scBadge,
                ShortcutBadgeText = scBadgeText,
                RestoreButton = restoreBtn,
                BodyPanel = bodyPanel,
                PathBox = pathBox,
                BrowseButton = browseBtn,
                PreserveArgsCheck = preserveChk,
                ExtraArgsLabel = extraLabel,
                ExtraArgsBox = extraBox,
                ResetArgsButton = resetArgsBtn,
                CurrentArgsHint = currentArgsHint
            };

            chk.Checked += delegate { UpdateRowEnabledState(controls); };
            chk.Unchecked += delegate { UpdateRowEnabledState(controls); };
            extraBox.TextChanged += delegate { UpdateRowEnabledState(controls); };
            preserveChk.Checked += delegate { UpdateRowEnabledState(controls); };
            preserveChk.Unchecked += delegate { UpdateRowEnabledState(controls); };
            browseBtn.Click += delegate { BrowseForApp(controls); };
            restoreBtn.Click += async delegate { await OnRestoreSingleAppClickAsync(controls); };
            resetArgsBtn.Click += async delegate { await OnResetArgsSingleAppClickAsync(controls); };

            UpdateRowEnabledState(controls);
            return controls;
        }

        private void UpdateRowEnabledState(AppRowControls row)
        {
            bool selected = (row.CheckBox.IsChecked == true);
            row.PreserveArgsCheck.IsEnabled = selected && !_isBusy;
            row.ExtraArgsBox.IsEnabled = selected && !_isBusy;
            row.PathBox.IsEnabled = !_isBusy;
            row.BrowseButton.IsEnabled = !_isBusy;
            row.BodyPanel.Opacity = selected ? 1.0 : 0.65;
            bool canRestore = row.LastDetection != null && row.LastDetection.CanRestore;
            row.RestoreButton.IsEnabled = canRestore && !_isBusy;
            bool hasShortcutArgs = row.LastDetection != null && !string.IsNullOrWhiteSpace(row.LastDetection.ExistingLaunchArgs);
            bool hasUiArgsChange = !string.IsNullOrWhiteSpace(row.ExtraArgsBox.Text) || (row.PreserveArgsCheck.IsChecked != true);
            row.ResetArgsButton.IsEnabled = (hasShortcutArgs || hasUiArgsChange) && !_isBusy;
        }

        private UIElement BuildProxyCard()
        {
            StackPanel body;
            Border card = BuildCard(out body);
            card.Margin = new Thickness(0);

            _secProxyTitle = new TextBlock
            {
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary,
                Margin = new Thickness(0, 0, 0, 10)
            };
            body.Children.Add(_secProxyTitle);

            // System proxy status banner
            _sysStatusText = new TextBlock
            {
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = SlateFg
            };
            _sysStatusBanner = new Border
            {
                Background = SlateBg,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 10),
                Child = _sysStatusText
            };
            body.Children.Add(_sysStatusBanner);

            // Detected local ports row
            var portsStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            _localPortsLabel = new TextBlock
            {
                FontSize = 12,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 0, 0, 5)
            };
            _portChipsPanel = new WrapPanel();
            portsStack.Children.Add(_localPortsLabel);
            portsStack.Children.Add(_portChipsPanel);
            body.Children.Add(portsStack);

            // Mode 1: System Proxy
            var mode1Stack = new StackPanel();
            _rbSystemTitle = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = TextPrimary };
            _rbSystemDesc = new TextBlock { FontSize = 12, Foreground = TextSecondary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            mode1Stack.Children.Add(_rbSystemTitle);
            mode1Stack.Children.Add(_rbSystemDesc);

            _rbSystem = new RadioButton
            {
                GroupName = "ProxyMode",
                IsChecked = true,
                Content = mode1Stack,
                Margin = new Thickness(0, 0, 0, 6)
            };
            _rbSystem.Checked += delegate { UpdateAddressInputState(); };
            body.Children.Add(_rbSystem);

            _chkUpdateSysProxy = new CheckBox
            {
                Margin = new Thickness(22, 0, 0, 10),
                Foreground = TextSecondary,
                FontSize = 12.5
            };
            _chkUpdateSysProxy.Checked += delegate { UpdateAddressInputState(); };
            _chkUpdateSysProxy.Unchecked += delegate { UpdateAddressInputState(); };
            body.Children.Add(_chkUpdateSysProxy);

            // Mode 2: Dedicated Proxy
            var mode2Stack = new StackPanel();
            _rbDedicatedTitle = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = TextPrimary };
            _rbDedicatedDesc = new TextBlock { FontSize = 12, Foreground = TextSecondary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            mode2Stack.Children.Add(_rbDedicatedTitle);
            mode2Stack.Children.Add(_rbDedicatedDesc);

            _rbDedicated = new RadioButton
            {
                GroupName = "ProxyMode",
                Content = mode2Stack,
                Margin = new Thickness(0, 0, 0, 12)
            };
            _rbDedicated.Checked += delegate { UpdateAddressInputState(); };
            body.Children.Add(_rbDedicated);

            // Proxy Address + Test Connection
            _addressLabel = new TextBlock
            {
                FontSize = 12,
                Foreground = TextSecondary,
                Margin = new Thickness(0, 0, 0, 5)
            };
            body.Children.Add(_addressLabel);

            var addrGrid = new Grid();
            addrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _addressBox = CreateTextBox();
            _addressBox.TextChanged += delegate { _probeText.Text = ""; };
            Grid.SetColumn(_addressBox, 0);
            addrGrid.Children.Add(_addressBox);

            _testButton = CreateSecondaryButton("", 14, 5);
            _testButton.Margin = new Thickness(8, 0, 0, 0);
            _testButton.Click += async delegate { await OnTestConnectionClickAsync(); };
            Grid.SetColumn(_testButton, 1);
            addrGrid.Children.Add(_testButton);

            body.Children.Add(addrGrid);

            _probeText = new TextBlock
            {
                FontSize = 12,
                Margin = new Thickness(2, 5, 0, 0),
                MinHeight = 16
            };
            body.Children.Add(_probeText);

            return card;
        }

        private static Border CreateBadge(out TextBlock textBlock)
        {
            textBlock = new TextBlock
            {
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = SlateFg
            };
            return new Border
            {
                Background = SlateBg,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(7, 2, 7, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = textBlock
            };
        }

        private static TextBox CreateTextBox()
        {
            return new TextBox
            {
                Padding = new Thickness(8, 6, 8, 6),
                BorderBrush = BrushFromHex("#CBD5E1"),
                BorderThickness = new Thickness(1),
                Background = BgCard,
                Foreground = TextPrimary,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        private static Button CreatePrimaryButton(string text, double padX, double padY)
        {
            var btn = new Button
            {
                Content = text,
                Padding = new Thickness(padX, padY, padX, padY),
                Background = AccentBlue,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            btn.Template = CreateRoundedButtonTemplate(6, AccentBlue, AccentBlueHover, BrushFromHex("#93C5FD"));
            return btn;
        }

        private static Button CreateSecondaryButton(string text, double padX, double padY)
        {
            var btn = new Button
            {
                Content = text,
                Padding = new Thickness(padX, padY, padX, padY),
                Background = BgCard,
                Foreground = TextPrimary,
                BorderBrush = BrushFromHex("#CBD5E1"),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Template = CreateRoundedButtonTemplate(6, BgCard, BrushFromHex("#F1F5F9"), BrushFromHex("#F8FAFC"));
            return btn;
        }

        private static Button CreateDangerOutlineButton(string text, double padX, double padY)
        {
            var btn = new Button
            {
                Content = text,
                Padding = new Thickness(padX, padY, padX, padY),
                Background = BgCard,
                Foreground = RedFg,
                BorderBrush = BrushFromHex("#FCA5A5"),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Template = CreateRoundedButtonTemplate(6, BgCard, BrushFromHex("#FEF2F2"), BrushFromHex("#F8FAFC"));
            return btn;
        }

        private static ControlTemplate CreateRoundedButtonTemplate(double radius, Brush normalBg, Brush hoverBg, Brush disabledBg)
        {
            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border), "border");
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            borderFactory.SetValue(Border.BackgroundProperty, normalBg);
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;

            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "border"));
            template.Triggers.Add(hoverTrigger);

            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.BackgroundProperty, disabledBg, "border"));
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.55, "border"));
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        private void ApplyLocalization()
        {
            Title = Localization.T("WindowTitle");
            _headerTitle.Text = Localization.T("HeaderTitle");
            _headerSubtitle.Text = Localization.T("HeaderSubtitle");
            _langButton.Content = Localization.T("LangSwitch");
            _rescanButton.Content = _isBusy ? Localization.T("Scanning") : Localization.T("Rescan");

            _secAppsTitle.Text = Localization.T("SectionApps");
            ApplyAppRowLocalization(_agRow);
            ApplyAppRowLocalization(_gemRow);

            _secProxyTitle.Text = Localization.T("SectionProxy");
            _rbSystemTitle.Text = Localization.T("ModeSystemTitle");
            _rbSystemDesc.Text = Localization.T("ModeSystemDesc");
            _chkUpdateSysProxy.Content = Localization.T("UpdateSysProxyCheck");
            _rbDedicatedTitle.Text = Localization.T("ModeDedicatedTitle");
            _rbDedicatedDesc.Text = Localization.T("ModeDedicatedDesc");
            _addressLabel.Text = Localization.T("AddressLabel");
            _testButton.Content = Localization.T("TestConn");

            _applyButton.Content = Localization.T("BtnApply");

            if (string.IsNullOrEmpty(_footerStatus.Text))
            {
                _footerStatus.Text = Localization.T("StatusReady");
            }
        }

        private void ApplyAppRowLocalization(AppRowControls row)
        {
            row.NameText.Text = row.Spec.GetDisplayName(Localization.IsZh);
            row.BrowseButton.Content = Localization.T("Browse");
            row.RestoreButton.Content = Localization.T("AppRestoreBtn");
            row.PreserveArgsCheck.Content = row.Spec.CheckAntigravityExtras
                ? Localization.T("PreserveArgsAg")
                : Localization.T("PreserveArgsGeneric");
            row.ExtraArgsLabel.Text = Localization.T("ExtraArgsInlineLabel");
            row.ResetArgsButton.Content = Localization.T("ResetArgsBtn");
        }

        private void UpdateAddressInputState()
        {
            bool isDedicated = (_rbDedicated.IsChecked == true);
            _chkUpdateSysProxy.IsEnabled = !isDedicated && !_isBusy;
            bool needAddress = isDedicated || (_chkUpdateSysProxy.IsChecked == true);
            _addressBox.IsEnabled = needAddress && !_isBusy;
            _testButton.IsEnabled = needAddress && !_isBusy;
            _addressLabel.Opacity = needAddress ? 1.0 : 0.55;
        }

        private void SetBusy(bool busy, string statusText)
        {
            _isBusy = busy;
            _rescanButton.IsEnabled = !busy;
            _applyButton.IsEnabled = !busy;
            _langButton.IsEnabled = !busy;
            _rescanButton.Content = busy ? Localization.T("Scanning") : Localization.T("Rescan");
            if (!string.IsNullOrEmpty(statusText))
            {
                _footerStatus.Text = statusText;
            }
            UpdateRowEnabledState(_agRow);
            UpdateRowEnabledState(_gemRow);
            UpdateAddressInputState();
        }

        private async Task RefreshAllAsync(bool autoSelectCheckboxes)
        {
            SetBusy(true, Localization.T("SysProxyChecking"));
            try
            {
                Task<AppDetectionResult> agTask = Task.Run(delegate { return AppDetector.DetectApp(_agSpec); });
                Task<AppDetectionResult> gemTask = Task.Run(delegate { return AppDetector.DetectApp(_gemSpec); });
                Task<SystemProxyStatus> sysTask = ProxyService.GetSystemProxyStatusAsync();
                Task<List<int>> portsTask = ProxyService.ScanCommonPortsAsync();

                await Task.WhenAll(agTask, gemTask, sysTask, portsTask);

                _agRow.LastDetection = agTask.Result;
                _gemRow.LastDetection = gemTask.Result;
                _lastSysStatus = sysTask.Result;
                _lastListeningPorts = portsTask.Result;

                ApplyDetectionToRow(_agRow, autoSelectCheckboxes);
                ApplyDetectionToRow(_gemRow, autoSelectCheckboxes);

                if (string.IsNullOrWhiteSpace(_addressBox.Text))
                {
                    if (_lastSysStatus.Enabled && _lastSysStatus.ParsedEndpoint != null && _lastSysStatus.ParsedEndpoint.IsValid)
                    {
                        _addressBox.Text = _lastSysStatus.ParsedEndpoint.Normalized;
                    }
                    else if (_lastListeningPorts.Count > 0)
                    {
                        _addressBox.Text = "127.0.0.1:" + _lastListeningPorts[0];
                    }
                }

                if (autoSelectCheckboxes && !_lastSysStatus.Enabled && _lastListeningPorts.Count > 0)
                {
                    _chkUpdateSysProxy.IsChecked = true;
                }

                RefreshBadgesAndStatusText();
                _footerStatus.Text = Localization.T("StatusReady");
            }
            catch (Exception ex)
            {
                _footerStatus.Text = ex.Message;
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void ApplyDetectionToRow(AppRowControls row, bool autoSelect)
        {
            AppDetectionResult det = row.LastDetection;
            if (det == null) return;

            if (!string.IsNullOrWhiteSpace(det.ExePath))
            {
                row.PathBox.Text = det.ExePath;
                if (autoSelect) row.CheckBox.IsChecked = true;
            }
            else if (autoSelect)
            {
                row.CheckBox.IsChecked = false;
            }
        }

        private void RefreshBadgesAndStatusText()
        {
            UpdateRowBadges(_agRow);
            UpdateRowBadges(_gemRow);
            UpdateRowEnabledState(_agRow);
            UpdateRowEnabledState(_gemRow);
            UpdateSystemProxyBanner();
            RebuildPortChips();
        }

        private void UpdateRowBadges(AppRowControls row)
        {
            AppDetectionResult det = row.LastDetection;
            bool found = (det != null && !string.IsNullOrWhiteSpace(det.ExePath)) ||
                         (!string.IsNullOrWhiteSpace(row.PathBox.Text) && File.Exists(row.PathBox.Text.Trim().Trim('"')));

            if (found)
            {
                row.DetectBadge.Background = GreenBg;
                row.DetectBadgeText.Foreground = GreenFg;
                row.DetectBadgeText.Text = Localization.T("BadgeDetected");
            }
            else
            {
                row.DetectBadge.Background = AmberBg;
                row.DetectBadgeText.Foreground = AmberFg;
                row.DetectBadgeText.Text = Localization.T("BadgeNotFound");
            }

            if (det == null)
            {
                row.ShortcutBadge.Visibility = Visibility.Collapsed;
                row.CurrentArgsHint.Visibility = Visibility.Collapsed;
                return;
            }

            row.ShortcutBadge.Visibility = Visibility.Visible;
            switch (det.ShortcutState)
            {
                case ShortcutConfigState.ProxySystem:
                    row.ShortcutBadge.Background = BlueBg;
                    row.ShortcutBadgeText.Foreground = BlueFg;
                    row.ShortcutBadgeText.Text = Localization.T("BadgeProxySys");
                    break;
                case ShortcutConfigState.ProxyDedicated:
                    row.ShortcutBadge.Background = BlueBg;
                    row.ShortcutBadgeText.Foreground = BlueFg;
                    row.ShortcutBadgeText.Text = string.IsNullOrEmpty(det.ExistingDedicatedProxy)
                        ? Localization.T("BadgeProxyDed")
                        : Localization.T("BadgeProxyDed") + " (" + det.ExistingDedicatedProxy + ")";
                    break;
                case ShortcutConfigState.Original:
                    row.ShortcutBadge.Background = SlateBg;
                    row.ShortcutBadgeText.Foreground = SlateFg;
                    row.ShortcutBadgeText.Text = Localization.T("BadgeOriginal");
                    break;
                default:
                    row.ShortcutBadge.Background = SlateBg;
                    row.ShortcutBadgeText.Foreground = SlateFg;
                    row.ShortcutBadgeText.Text = Localization.T("BadgeNoShortcut");
                    break;
            }

            if (!string.IsNullOrWhiteSpace(det.ExistingLaunchArgs))
            {
                row.CurrentArgsHint.Text = Localization.F("CurrentArgsHint", det.ExistingLaunchArgs);
                row.CurrentArgsHint.Visibility = Visibility.Visible;
            }
            else
            {
                row.CurrentArgsHint.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateSystemProxyBanner()
        {
            if (_lastSysStatus == null)
            {
                _sysStatusBanner.Background = SlateBg;
                _sysStatusText.Foreground = SlateFg;
                _sysStatusText.Text = Localization.T("SysProxyChecking");
                return;
            }

            if (_lastSysStatus.Enabled && _lastSysStatus.ParsedEndpoint != null && _lastSysStatus.ParsedEndpoint.IsValid)
            {
                if (_lastSysStatus.Probe != null && _lastSysStatus.Probe.Reachable)
                {
                    _sysStatusBanner.Background = GreenBg;
                    _sysStatusText.Foreground = GreenFg;
                    _sysStatusText.Text = Localization.F("SysProxyEnabledReachable", _lastSysStatus.ParsedEndpoint.Normalized, _lastSysStatus.Probe.ElapsedMs);
                }
                else
                {
                    _sysStatusBanner.Background = AmberBg;
                    _sysStatusText.Foreground = AmberFg;
                    _sysStatusText.Text = Localization.F("SysProxyEnabledUnreachable", _lastSysStatus.ParsedEndpoint.Normalized);
                }
            }
            else if (!string.IsNullOrWhiteSpace(_lastSysStatus.AutoConfigUrl))
            {
                _sysStatusBanner.Background = AmberBg;
                _sysStatusText.Foreground = AmberFg;
                _sysStatusText.Text = Localization.F("SysProxyPac", _lastSysStatus.AutoConfigUrl);
            }
            else
            {
                _sysStatusBanner.Background = SlateBg;
                _sysStatusText.Foreground = SlateFg;
                _sysStatusText.Text = Localization.T("SysProxyDisabled");
            }
        }

        private void RebuildPortChips()
        {
            _portChipsPanel.Children.Clear();
            if (_lastListeningPorts == null || _lastListeningPorts.Count == 0)
            {
                _localPortsLabel.Text = Localization.T("LocalPortsNone");
                return;
            }

            _localPortsLabel.Text = Localization.T("LocalPortsLabel");
            foreach (int port in _lastListeningPorts)
            {
                string addr = "127.0.0.1:" + port;
                var chip = new Button
                {
                    Content = addr,
                    Padding = new Thickness(9, 3, 9, 3),
                    Margin = new Thickness(0, 0, 6, 4),
                    FontSize = 11.5,
                    Background = BlueBg,
                    Foreground = BlueFg,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                chip.Template = CreateRoundedButtonTemplate(12, BlueBg, BrushFromHex("#BFDBFE"), SlateBg);
                chip.Click += delegate
                {
                    _addressBox.Text = addr;
                    if (_rbSystem.IsChecked == true && _chkUpdateSysProxy.IsChecked != true)
                    {
                        _chkUpdateSysProxy.IsChecked = true;
                    }
                };
                _portChipsPanel.Children.Add(chip);
            }
        }

        private void BrowseForApp(AppRowControls row)
        {
            var dlg = new OpenFileDialog
            {
                Title = row.Spec.GetDisplayName(Localization.IsZh),
                Filter = Localization.F("FileDialogFilter", row.Spec.GetDisplayName(Localization.IsZh), row.Spec.ExeName),
                CheckFileExists = true
            };

            if (!string.IsNullOrWhiteSpace(row.PathBox.Text))
            {
                try
                {
                    string dir = Path.GetDirectoryName(row.PathBox.Text.Trim().Trim('"'));
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        dlg.InitialDirectory = dir;
                    }
                }
                catch
                {
                }
            }

            if (dlg.ShowDialog(this) == true)
            {
                string normalized = AppDetector.NormalizeDetectedExePath(dlg.FileName, row.Spec) ?? dlg.FileName;
                row.PathBox.Text = normalized;
                row.CheckBox.IsChecked = true;
                RefreshBadgesAndStatusText();
            }
        }

        private async Task OnTestConnectionClickAsync()
        {
            ProxyEndpoint ep = ProxyService.ResolveProxyInput(_addressBox.Text);
            if (ep == null)
            {
                _probeText.Foreground = RedFg;
                _probeText.Text = Localization.T("ProbeInvalid");
                return;
            }

            _testButton.IsEnabled = false;
            _testButton.Content = Localization.T("Testing");
            _probeText.Foreground = TextSecondary;
            _probeText.Text = "";
            try
            {
                TcpProbeResult probe = await ProxyService.TestTcpPortAsync(ep.Host, ep.Port, 1000);
                if (probe.Reachable)
                {
                    _probeText.Foreground = GreenFg;
                    _probeText.Text = Localization.F("ProbeReachable", probe.ElapsedMs);
                }
                else
                {
                    _probeText.Foreground = AmberFg;
                    _probeText.Text = Localization.T("ProbeUnreachable");
                }
            }
            finally
            {
                _testButton.Content = Localization.T("TestConn");
                UpdateAddressInputState();
            }
        }

        private List<AppRowControls> GetCheckedRows()
        {
            var list = new List<AppRowControls>();
            if (_agRow.CheckBox.IsChecked == true) list.Add(_agRow);
            if (_gemRow.CheckBox.IsChecked == true) list.Add(_gemRow);
            return list;
        }

        private async Task OnApplyClickAsync()
        {
            List<AppRowControls> rows = GetCheckedRows();
            if (rows.Count == 0)
            {
                MessageBox.Show(this, Localization.T("ErrSelectApp"), Localization.T("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (AppRowControls row in rows)
            {
                string norm = AppDetector.NormalizeDetectedExePath(row.PathBox.Text, row.Spec);
                if (string.IsNullOrWhiteSpace(norm))
                {
                    MessageBox.Show(
                        this,
                        Localization.F("ErrInvalidExe", row.Spec.GetDisplayName(Localization.IsZh)),
                        Localization.T("ErrorTitle"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }
                row.PathBox.Text = norm;
            }

            ProxyMode mode = (_rbDedicated.IsChecked == true) ? ProxyMode.Dedicated : ProxyMode.System;
            bool updateSysProxy = (mode == ProxyMode.System && _chkUpdateSysProxy.IsChecked == true);
            ProxyEndpoint endpoint = null;

            if (mode == ProxyMode.Dedicated || updateSysProxy)
            {
                endpoint = ProxyService.ResolveProxyInput(_addressBox.Text);
                if (endpoint == null)
                {
                    MessageBox.Show(this, Localization.T("ErrInvalidProxy"), Localization.T("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                TcpProbeResult probe = await ProxyService.TestTcpPortAsync(endpoint.Host, endpoint.Port, 800);
                if (!probe.Reachable)
                {
                    MessageBoxResult confirm = MessageBox.Show(
                        this,
                        Localization.F("WarnUnreachableConfirm", endpoint.Normalized),
                        Localization.T("ConfirmTitle"),
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (confirm != MessageBoxResult.Yes) return;
                }
            }

            var requests = new List<ApplyRequest>();
            foreach (AppRowControls row in rows)
            {
                requests.Add(new ApplyRequest
                {
                    Spec = row.Spec,
                    ExePath = row.PathBox.Text,
                    Mode = mode,
                    DedicatedProxy = (mode == ProxyMode.Dedicated && endpoint != null) ? endpoint.Normalized : "",
                    PreserveArgs = (row.PreserveArgsCheck.IsChecked == true),
                    ExtraArgs = row.ExtraArgsBox.Text ?? ""
                });
            }

            SetBusy(true, Localization.T("Applying"));
            try
            {
                var applyResults = new List<ApplyResult>();
                await Task.Run(delegate
                {
                    if (updateSysProxy && endpoint != null)
                    {
                        ProxyService.SetSystemProxy(endpoint);
                    }

                    foreach (ApplyRequest req in requests)
                    {
                        applyResults.Add(ShortcutManager.ApplyForApp(req));
                    }
                });

                await RefreshAllAsync(false);

                var sb = new StringBuilder();
                sb.AppendLine(Localization.T("ApplySuccessHeader"));
                sb.AppendLine();
                if (updateSysProxy && endpoint != null)
                {
                    sb.AppendLine("• " + Localization.F("StatusSysUpdated", endpoint.Normalized));
                    sb.AppendLine();
                }

                bool includedGemini = false;
                foreach (ApplyResult r in applyResults)
                {
                    if (r.Spec.Id == AppId.Gemini) includedGemini = true;
                    sb.AppendLine("[" + r.Spec.GetDisplayName(Localization.IsZh) + "]");
                    sb.AppendLine("  EXE: " + r.ExePath);
                    sb.AppendLine("  VBS: " + r.VbsPath);
                    if (r.EnabledNativeProxyResolver)
                    {
                        sb.AppendLine("  " + Localization.T("ApplyGeminiNativeProxyLabel"));
                    }
                    if (!string.IsNullOrEmpty(r.ExtraArgs))
                    {
                        sb.AppendLine("  Args: " + r.ExtraArgs);
                    }
                    sb.AppendLine("  Start Menu: " + r.StartMenuLnk);
                    sb.AppendLine("  Desktop: " + r.DesktopLnk);
                    sb.AppendLine();
                }

                sb.AppendLine(Localization.T("ApplyTrayTip"));
                if (includedGemini && mode == ProxyMode.Dedicated)
                {
                    sb.AppendLine();
                    sb.AppendLine(Localization.T("ApplyGeminiDedicatedNote"));
                }
                if (includedGemini)
                {
                    sb.AppendLine();
                    sb.AppendLine(Localization.T("ApplyGeminiAutostartTip"));
                }

                _footerStatus.Text = Localization.T("StatusDone");
                MessageBox.Show(this, sb.ToString().TrimEnd(), Localization.T("ApplySuccessTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private async Task OnRestoreSingleAppClickAsync(AppRowControls row)
        {
            string appDisplay = row.Spec.GetDisplayName(Localization.IsZh);
            MessageBoxResult confirm = MessageBox.Show(
                this,
                Localization.F("ConfirmRestoreSingleMsg", appDisplay),
                Localization.T("ConfirmTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            bool isZh = Localization.IsZh;
            AppSpec targetSpec = row.Spec;
            SetBusy(true, Localization.T("Restoring"));
            try
            {
                RestoreResult rr = await Task.Run(delegate
                {
                    return ShortcutManager.RestoreForApp(targetSpec, isZh);
                });

                await RefreshAllAsync(false);

                var sb = new StringBuilder();
                sb.AppendLine("[" + rr.Spec.GetDisplayName(Localization.IsZh) + "]");
                foreach (string act in rr.Actions)
                {
                    sb.AppendLine("  • " + act);
                }

                _footerStatus.Text = Localization.F("StatusRestoredSingle", appDisplay);
                MessageBox.Show(this, sb.ToString().TrimEnd(), Localization.T("RestoreSuccessTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private async Task OnResetArgsSingleAppClickAsync(AppRowControls row)
        {
            string appDisplay = row.Spec.GetDisplayName(Localization.IsZh);
            string existingArgs = (row.LastDetection != null) ? (row.LastDetection.ExistingLaunchArgs ?? "") : "";

            if (string.IsNullOrWhiteSpace(existingArgs))
            {
                row.ExtraArgsBox.Text = "";
                row.PreserveArgsCheck.IsChecked = true;
                UpdateRowEnabledState(row);
                _footerStatus.Text = Localization.F("StatusArgsReset", appDisplay);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                this,
                Localization.F("ConfirmResetArgsMsg", appDisplay, existingArgs),
                Localization.T("ConfirmTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            bool isZh = Localization.IsZh;
            AppSpec targetSpec = row.Spec;
            SetBusy(true, Localization.T("Restoring"));
            try
            {
                RestoreResult rr = await Task.Run(delegate
                {
                    return ShortcutManager.ResetLaunchArgsForApp(targetSpec, isZh);
                });

                row.ExtraArgsBox.Text = "";
                row.PreserveArgsCheck.IsChecked = true;
                await RefreshAllAsync(false);

                var sb = new StringBuilder();
                sb.AppendLine("[" + rr.Spec.GetDisplayName(Localization.IsZh) + "]");
                foreach (string act in rr.Actions)
                {
                    sb.AppendLine("  • " + act);
                }

                _footerStatus.Text = Localization.F("StatusArgsReset", appDisplay);
                MessageBox.Show(this, sb.ToString().TrimEnd(), Localization.T("ResetArgsSuccessTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }
    }
}
