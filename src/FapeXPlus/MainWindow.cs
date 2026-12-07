using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;
using FapeXPlus.UI;
using FapeXPlus.ViewModels;

namespace FapeXPlus
{
    public sealed class MainWindow : Window
    {
        private readonly Dictionary<string, UserControl> _pages = new Dictionary<string, UserControl>();
        private readonly Dictionary<string, string> _titles = new Dictionary<string, string>();
        private readonly DispatcherTimer _timer;
        private Grid _shell;
        private ContentControl _pageHost;
        private Grid _titleBar;
        private TextBlock _pageTitle;
        private Grid _splash;
        private Grid _busyLayer;
        private Grid _dialogLayer;
        private TextBlock _dialogTitle;
        private TextBlock _dialogMessage;
        private Button _dialogOk;
        private Button _dialogCancel;
        private Grid _rewardLayer;
        private Image _rewardImage;
        private Grid _nvidiaGuideLayer;
        private TextBlock _nvidiaGuideText;
        private ItemsControl _toastList;
        private RotateTransform _busyRotate;
        private TaskCompletionSource<bool> _dialogCompletion;
        private string _currentPage;
        private bool _busyActive;
        private bool _dialogActive;

        public MainWindow()
        {
            SetWindowChrome();
            BuildWindow();
            LoadShell();
            WireEvents();
            ApplyWindowSettings();
            Icon = ImageAssets.LoadIcon("FapeXPlus.Assets.logo.ico");
            Loaded += OnLoaded;
            SourceInitialized += OnSourceInitialized;
            StateChanged += OnStateChanged;
            Closing += OnClosing;
            PreviewKeyDown += OnPreviewKeyDown;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(2600);
            _timer.Tick += async delegate { await RefreshSnapshotAsync(); };
        }

        public MainViewModel ViewModel
        {
            get { return App.Instance.ViewModel; }
        }

        private void SetWindowChrome()
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            AllowsTransparency = false;
            Background = Brushes.Black;
            MinWidth = 1120;
            MinHeight = 720;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            WindowChrome chrome = new WindowChrome();
            chrome.CaptionHeight = 0;
            chrome.ResizeBorderThickness = new Thickness(6);
            chrome.GlassFrameThickness = new Thickness(0);
            chrome.CornerRadius = new CornerRadius(0);
            chrome.UseAeroCaptionButtons = false;
            WindowChrome.SetWindowChrome(this, chrome);
        }

        private void BuildWindow()
        {
            Title = "FapeX PLUS";
            Width = 1340;
            Height = 860;
        }

        private void LoadShell()
        {
            _shell = XamlLoader.Load<Grid>("FapeXPlus.UI.Shell.xaml");
            Content = _shell;
            DataContext = ViewModel;

            _pageHost = (ContentControl)_shell.FindName("PageHost");
            _titleBar = (Grid)_shell.FindName("TitleBar");
            _pageTitle = (TextBlock)_shell.FindName("TitleText");
            _splash = (Grid)_shell.FindName("SplashLayer");
            _busyLayer = (Grid)_shell.FindName("BusyLayer");
            _dialogLayer = (Grid)_shell.FindName("DialogLayer");
            _dialogTitle = (TextBlock)_shell.FindName("DialogTitle");
            _dialogMessage = (TextBlock)_shell.FindName("DialogMessage");
            _dialogOk = (Button)_shell.FindName("DialogOk");
            _dialogCancel = (Button)_shell.FindName("DialogCancel");
            _rewardLayer = (Grid)_shell.FindName("RewardLayer");
            _rewardImage = (Image)_shell.FindName("RewardImage");
            _nvidiaGuideLayer = (Grid)_shell.FindName("NvidiaGuideLayer");
            _nvidiaGuideText = (TextBlock)_shell.FindName("NvidiaGuideText");
            _toastList = (ItemsControl)_shell.FindName("ToastList");
            _busyRotate = _shell.FindName("BusyRotate") as RotateTransform;

            Image logo = (Image)_shell.FindName("LogoImage");
            Image splashLogo = (Image)_shell.FindName("SplashLogo");
            BitmapImage image = ImageAssets.Load("FapeXPlus.Assets.logo.png");
            if (logo != null) logo.Source = image;
            if (splashLogo != null) splashLogo.Source = image;
            if (_rewardImage != null)
            {
                _rewardImage.Source = ImageAssets.Load("FapeXPlus.Assets.reward_qr.jpg");
            }

            if (_toastList != null) _toastList.ItemsSource = App.Instance.Ui.Toasts;

            TextBlock version = (TextBlock)_shell.FindName("VersionText");
            if (version != null) version.Text = "v" + AppPaths.Version + "  ·  Windows 10 / 11";

            TextBlock adminText = (TextBlock)_shell.FindName("AdminText");
            Border adminPill = (Border)_shell.FindName("AdminPill");
            if (!RegistryService.IsAdministrator() && adminText != null && adminPill != null)
            {
                adminText.Text = "受限模式";
                adminText.Foreground = (Brush)Application.Current.Resources["AmberBrush"];
                adminPill.Background = (Brush)Application.Current.Resources["AmberSoftBrush"];
            }

            Opacity = 0;
            _splash.Opacity = 1;
        }

        private void WireEvents()
        {
            _titleBar.MouseLeftButtonDown += OnTitleBarMouseDown;

            Button min = (Button)_shell.FindName("MinButton");
            Button max = (Button)_shell.FindName("MaxButton");
            Button close = (Button)_shell.FindName("CloseButton");
            Button theme = (Button)_shell.FindName("ThemeButton");
            if (min != null) min.Click += delegate { WindowState = WindowState.Minimized; };
            if (max != null) max.Click += delegate { ToggleMaximize(); };
            if (close != null) close.Click += delegate { Close(); };
            if (theme != null) theme.Click += delegate { ToggleTheme(); };

            RadioButton dashboard = (RadioButton)_shell.FindName("NavDashboard");
            RadioButton optimize = (RadioButton)_shell.FindName("NavOptimize");
            RadioButton system = (RadioButton)_shell.FindName("NavSystem");
            RadioButton game = (RadioButton)_shell.FindName("NavGame");
            RadioButton mouse = (RadioButton)_shell.FindName("NavMouse");
            RadioButton network = (RadioButton)_shell.FindName("NavNetwork");
            RadioButton privacy = (RadioButton)_shell.FindName("NavPrivacy");
            RadioButton power = (RadioButton)_shell.FindName("NavPower");
            RadioButton clean = (RadioButton)_shell.FindName("NavClean");
            RadioButton services = (RadioButton)_shell.FindName("NavServices");
            RadioButton tools = (RadioButton)_shell.FindName("NavTools");
            RadioButton guide = (RadioButton)_shell.FindName("NavGuide");
            RadioButton settings = (RadioButton)_shell.FindName("NavSettings");

            AddNavigation(dashboard, "Dashboard");
            AddNavigation(optimize, "Optimize");
            AddNavigation(system, "System");
            AddNavigation(game, "Game");
            AddNavigation(mouse, "Mouse");
            AddNavigation(network, "Network");
            AddNavigation(privacy, "Privacy");
            AddNavigation(power, "Power");
            AddNavigation(clean, "Cleanup");
            AddNavigation(services, "Services");
            AddNavigation(tools, "Tools");
            AddNavigation(guide, "Guide");
            AddNavigation(settings, "Settings");

            _titles["Dashboard"] = "总览";
            _titles["Optimize"] = "一键优化";
            _titles["System"] = "系统优化";
            _titles["Game"] = "游戏与图形";
            _titles["Mouse"] = "鼠标与输入";
            _titles["Network"] = "网络优化";
            _titles["Privacy"] = "隐私与安全";
            _titles["Power"] = "电源与性能";
            _titles["Cleanup"] = "清理空间";
            _titles["Services"] = "服务与启动";
            _titles["Tools"] = "工具箱";
            _titles["Guide"] = "避坑指南";
            _titles["Settings"] = "设置";

            _dialogOk.Click += delegate { CloseDialog(true); };
            _dialogCancel.Click += delegate { CloseDialog(false); };
            _dialogLayer.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == _dialogLayer)
                {
                    CloseDialog(false);
                }
            };

            Button rewardClose = (Button)_shell.FindName("RewardCloseButton");
            Button rewardFooterClose = (Button)_shell.FindName("RewardCloseFooterButton");
            if (rewardClose != null) rewardClose.Click += delegate { HideReward(); };
            if (rewardFooterClose != null) rewardFooterClose.Click += delegate { HideReward(); };
            if (_rewardLayer != null)
            {
                _rewardLayer.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
                {
                    if (e.OriginalSource == _rewardLayer)
                    {
                        HideReward();
                    }
                };
            }

            Button nvidiaClose = (Button)_shell.FindName("NvidiaGuideCloseButton");
            Button nvidiaFooterClose = (Button)_shell.FindName("NvidiaGuideFooterClose");
            Button nvidiaPanel = (Button)_shell.FindName("NvidiaPanelButton");
            Button nvidiaCopy = (Button)_shell.FindName("NvidiaCopyButton");
            if (nvidiaClose != null) nvidiaClose.Click += delegate { HideNvidiaGuide(); };
            if (nvidiaFooterClose != null) nvidiaFooterClose.Click += delegate { HideNvidiaGuide(); };
            if (nvidiaPanel != null)
            {
                nvidiaPanel.Click += delegate
                {
                    string message = App.Instance.Nvidia.OpenControlPanel();
                    App.Instance.ShowToast("NVIDIA 控制面板", message, ToastKind.Info);
                };
            }

            if (nvidiaCopy != null)
            {
                nvidiaCopy.Click += delegate
                {
                    try
                    {
                        Clipboard.SetText(App.Instance.Nvidia.GetGuideText());
                        App.Instance.ShowToast("已复制", "NVIDIA 设置清单已复制到剪贴板。", ToastKind.Success);
                    }
                    catch
                    {
                        App.Instance.ShowToast("复制失败", "请手动选择清单文字复制。", ToastKind.Warning);
                    }
                };
            }

            if (_nvidiaGuideLayer != null)
            {
                _nvidiaGuideLayer.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
                {
                    if (e.OriginalSource == _nvidiaGuideLayer)
                    {
                        HideNvidiaGuide();
                    }
                };
            }

            App.Instance.Ui.ConfirmRequested += ShowConfirmAsync;
            App.Instance.Ui.BusyChanged += OnBusyChanged;
            App.Instance.SettingsService.Changed += delegate { ApplyAnimationLevel(); };
        }

        private void AddNavigation(RadioButton item, string key)
        {
            if (item == null) return;
            string captured = key;
            item.Checked += delegate { Navigate(captured); };
        }

        public void ShowReward()
        {
            if (_rewardLayer == null)
            {
                return;
            }

            _rewardLayer.Visibility = Visibility.Visible;
            _rewardLayer.Opacity = 0;
            _rewardLayer.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        }

        private void HideReward()
        {
            if (_rewardLayer == null || _rewardLayer.Visibility != Visibility.Visible)
            {
                return;
            }

            _rewardLayer.Visibility = Visibility.Collapsed;
        }

        public void ShowNvidiaGuide()
        {
            if (_nvidiaGuideLayer == null)
            {
                return;
            }

            if (_nvidiaGuideText != null)
            {
                _nvidiaGuideText.Text = App.Instance.Nvidia.GetGuideText();
            }

            _nvidiaGuideLayer.Visibility = Visibility.Visible;
            _nvidiaGuideLayer.Opacity = 0;
            _nvidiaGuideLayer.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        }

        private void HideNvidiaGuide()
        {
            if (_nvidiaGuideLayer == null || _nvidiaGuideLayer.Visibility != Visibility.Visible)
            {
                return;
            }

            _nvidiaGuideLayer.Visibility = Visibility.Collapsed;
        }

        private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (FindButton(e.OriginalSource as DependencyObject) != null)
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            try
            {
                DragMove();
            }
            catch
            {
            }
        }

        private static Button FindButton(DependencyObject source)
        {
            while (source != null)
            {
                Button button = source as Button;
                if (button != null) return button;
                source = VisualTreeHelper.GetParent(source);
            }

            return null;
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void ToggleTheme()
        {
            AppSettings settings = App.Instance.SettingsService.Settings;
            settings.Theme = string.Equals(settings.Theme, "Light", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
            App.Instance.SettingsService.Save();
            ThemeManager.Apply(settings);
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            try
            {
                IntPtr handle = new WindowInteropHelper(this).Handle;
                int preference = 2;
                NativeMethods.DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
            }
            catch
            {
            }
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            Button max = (Button)_shell.FindName("MaxButton");
            if (max == null) return;
            max.Content = CreateMaximizeGlyph(WindowState == WindowState.Maximized);
            max.ToolTip = WindowState == WindowState.Maximized ? "还原" : "最大化";
        }

        private static Path CreateMaximizeGlyph(bool restore)
        {
            string data = restore
                ? "M 0.6,2.8 L 7.2,2.8 7.2,9.4 0.6,9.4 Z M 2.8,0.6 L 9.4,0.6 9.4,7.2"
                : "M 0.6,0.6 L 9.4,0.6 9.4,9.4 0.6,9.4 Z";
            Path path = new Path();
            path.Data = Geometry.Parse(data);
            path.Width = 10;
            path.Height = 10;
            path.Stretch = Stretch.None;
            path.StrokeThickness = 1.1;
            path.SnapsToDevicePixels = true;
            path.Stroke = Application.Current.Resources["TextSecondaryBrush"] as Brush;
            return path;
        }

        private void ApplyWindowSettings()
        {
            AppSettings settings = App.Instance.SettingsService.Settings;
            Width = Math.Max(MinWidth, settings.WindowWidth > 0 ? settings.WindowWidth : 1340);
            Height = Math.Max(MinHeight, settings.WindowHeight > 0 ? settings.WindowHeight : 860);
            if (!double.IsNaN(settings.WindowLeft) && !double.IsNaN(settings.WindowTop))
            {
                Left = settings.WindowLeft;
                Top = settings.WindowTop;
                if (Left < -50 || Top < -50)
                {
                    WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            if (settings.Maximized)
            {
                WindowState = WindowState.Maximized;
            }
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            AnimateWindowIn();
            ApplyAnimationLevel();
            AnimateSplashProgress();
            try
            {
                await Task.Delay(250);
                await RefreshSnapshotAsync();
                string startPage = App.Instance.SettingsService.Settings.LastPage;
                if (string.IsNullOrEmpty(startPage) || !_titles.ContainsKey(startPage))
                {
                    startPage = "Dashboard";
                }

                Navigate(startPage);
                await Task.Delay(420);
                await FadeOutSplashAsync();
                _timer.Start();
            }
            catch (Exception ex)
            {
                AppLog.Error("初始化主界面失败", ex);
                _splash.Visibility = Visibility.Collapsed;
                Navigate("Dashboard");
                App.Instance.ShowToast("初始化遇到问题", ex.Message, ToastKind.Error);
            }
        }

        private void AnimateWindowIn()
        {
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280));
            fade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(OpacityProperty, fade);
        }

        private void AnimateSplashProgress()
        {
            ProgressBar bar = (ProgressBar)_shell.FindName("SplashProgress");
            if (bar != null)
            {
                bar.IsIndeterminate = false;
                bar.Value = 0;
                DoubleAnimation animation = new DoubleAnimation(0, 100, TimeSpan.FromMilliseconds(900));
                animation.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut };
                bar.BeginAnimation(ProgressBar.ValueProperty, animation);
            }
        }

        private async Task FadeOutSplashAsync()
        {
            if (_splash == null) return;
            DoubleAnimation fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260));
            fade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn };
            TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();
            fade.Completed += delegate
            {
                _splash.Visibility = Visibility.Collapsed;
                completion.TrySetResult(true);
            };
            _splash.BeginAnimation(OpacityProperty, fade);
            await completion.Task;
        }

        private async Task RefreshSnapshotAsync()
        {
            try
            {
                await ViewModel.RefreshAsync();
            }
            catch (Exception ex)
            {
                AppLog.Warn("定时刷新失败: " + ex.Message);
            }
        }

        private void Navigate(string key)
        {
            if (string.IsNullOrEmpty(key) || _currentPage == key)
            {
                return;
            }

            UserControl page;
            if (!_pages.TryGetValue(key, out page))
            {
                page = CreatePage(key);
                if (page == null) return;
                _pages[key] = page;
            }

            _currentPage = key;
            _pageTitle.Text = _titles.ContainsKey(key) ? _titles[key] : "FapeX PLUS";
            _pageHost.Content = page;
            IAppPage appPage = page as IAppPage;
            if (appPage != null) appPage.OnShown();
            AnimatePageIn(page);
            SyncNav(key);
            AppSettings settings = App.Instance.SettingsService.Settings;
            settings.LastPage = key;
        }

        private void SyncNav(string key)
        {
            Dictionary<string, string> map = new Dictionary<string, string>();
            map["NavDashboard"] = "Dashboard";
            map["NavOptimize"] = "Optimize";
            map["NavSystem"] = "System";
            map["NavGame"] = "Game";
            map["NavMouse"] = "Mouse";
            map["NavNetwork"] = "Network";
            map["NavPrivacy"] = "Privacy";
            map["NavPower"] = "Power";
            map["NavClean"] = "Cleanup";
            map["NavServices"] = "Services";
            map["NavTools"] = "Tools";
            map["NavGuide"] = "Guide";
            map["NavSettings"] = "Settings";
            foreach (KeyValuePair<string, string> pair in map)
            {
                if (pair.Value != key) continue;
                RadioButton button = (RadioButton)_shell.FindName(pair.Key);
                if (button != null && button.IsChecked != true)
                {
                    button.IsChecked = true;
                }
            }
        }

        private UserControl CreatePage(string key)
        {
            switch (key)
            {
                case "Dashboard":
                    return new DashboardView(new DashboardViewModel(ViewModel, Navigate));
                case "Optimize":
                    return new OptimizeView(new OneClickViewModel(ViewModel));
                case "System":
                    return new TweakPageView(new TweakPageViewModel(TweakCategory.System, "系统优化",
                        "菜单、启动、通知与后台服务。先处理低风险项，再考虑进阶调度。", ViewModel));
                case "Game":
                    return new TweakPageView(new TweakPageViewModel(TweakCategory.Gaming, "游戏与图形",
                        "游戏模式、录制、GPU 调度与输入优先级。效果取决于游戏引擎和硬件，建议用 1% low 验证。", ViewModel));
                case "Mouse":
                    TweakPageViewModel mouse = new TweakPageViewModel(TweakCategory.Mouse, "鼠标与输入",
                        "从 Windows 指针曲线到 Raw Input 后台节流。先关加速，再谈轮询率和灵敏度。", ViewModel);
                    mouse.SetHero("\uE962", "把输入链路调顺",
                        "关闭“提高指针精确度”、固定 6/11 指针速度、清理鼠标轨迹与悬停延迟。使用 Raw Input 的游戏可能绕过部分设置，请以游戏内手感为准。",
                        "应用鼠标推荐项");
                    return new TweakPageView(mouse);
                case "Network":
                    return new TweakPageView(new TweakPageViewModel(TweakCategory.Network, "网络优化",
                        "TCP 自动调优、Nagle 合包与 DNS 安全。先测延迟，再决定是否动注册表。", ViewModel));
                case "Privacy":
                    return new TweakPageView(new TweakPageViewModel(TweakCategory.Privacy, "隐私与安全",
                        "减少遥测、广告 ID 与推荐内容。不会关闭 Defender、防火墙或 Windows 更新。", ViewModel));
                case "Power":
                    return new TweakPageView(new TweakPageViewModel(TweakCategory.Power, "电源与性能",
                        "电源计划、PCIe 省电与核心停泊。笔记本请优先考虑续航和温度。", ViewModel));
                case "Cleanup":
                    return new CleanupView(new CleanupViewModel(ViewModel));
                case "Services":
                    return new ServicesView(new ServicesViewModel());
                case "Tools":
                    return new ToolsView(new ToolsViewModel());
                case "Guide":
                    return new GuideView();
                case "Settings":
                    return new SettingsView(new SettingsViewModel());
                default:
                    return null;
            }
        }

        private void AnimatePageIn(UserControl page)
        {
            if (page == null || App.Instance.SettingsService.Settings.AnimationLevel == "Off")
            {
                _pageHost.Opacity = 1;
                return;
            }

            double duration = App.Instance.SettingsService.Settings.AnimationLevel == "Rich" ? 230 : 150;
            _pageHost.Opacity = 0;
            TranslateTransform transform = new TranslateTransform(16, 0);
            _pageHost.RenderTransform = transform;
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(duration));
            fade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation slide = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(duration));
            slide.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            _pageHost.BeginAnimation(OpacityProperty, fade);
            transform.BeginAnimation(TranslateTransform.XProperty, slide);
        }

        public void ApplyAnimationLevel()
        {
            string level = App.Instance.SettingsService.Settings.AnimationLevel;
            Ellipse glowA = _shell.FindName("GlowA") as Ellipse;
            Ellipse glowB = _shell.FindName("GlowB") as Ellipse;
            if (glowA == null || glowB == null) return;

            glowA.BeginAnimation(OpacityProperty, null);
            glowB.BeginAnimation(OpacityProperty, null);
            if (level == "Off")
            {
                glowA.Opacity = 0.18;
                glowB.Opacity = 0.12;
                return;
            }

            double min = level == "Rich" ? 0.38 : 0.28;
            double max = level == "Rich" ? 0.66 : 0.44;
            DoubleAnimation pulseA = new DoubleAnimation(min, max, TimeSpan.FromSeconds(level == "Rich" ? 10 : 16));
            pulseA.AutoReverse = true;
            pulseA.RepeatBehavior = RepeatBehavior.Forever;
            pulseA.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            DoubleAnimation pulseB = new DoubleAnimation(max, min, TimeSpan.FromSeconds(level == "Rich" ? 12 : 18));
            pulseB.AutoReverse = true;
            pulseB.RepeatBehavior = RepeatBehavior.Forever;
            pulseB.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            glowA.BeginAnimation(OpacityProperty, pulseA);
            glowB.BeginAnimation(OpacityProperty, pulseB);

            if (level == "Rich")
            {
                glowA.RenderTransform = new TranslateTransform();
                glowB.RenderTransform = new TranslateTransform();
                TranslateTransform ta = (TranslateTransform)glowA.RenderTransform;
                TranslateTransform tb = (TranslateTransform)glowB.RenderTransform;
                DoubleAnimation xa = new DoubleAnimation(0, 34, TimeSpan.FromSeconds(18));
                xa.AutoReverse = true;
                xa.RepeatBehavior = RepeatBehavior.Forever;
                xa.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
                DoubleAnimation ya = new DoubleAnimation(0, 18, TimeSpan.FromSeconds(14));
                ya.AutoReverse = true;
                ya.RepeatBehavior = RepeatBehavior.Forever;
                ta.BeginAnimation(TranslateTransform.XProperty, xa);
                ta.BeginAnimation(TranslateTransform.YProperty, ya);
                DoubleAnimation xb = new DoubleAnimation(0, -28, TimeSpan.FromSeconds(22));
                xb.AutoReverse = true;
                xb.RepeatBehavior = RepeatBehavior.Forever;
                tb.BeginAnimation(TranslateTransform.XProperty, xb);
            }
        }

        private Task<bool> ShowConfirmAsync(ConfirmRequest request)
        {
            if (!Dispatcher.CheckAccess())
            {
                return (Task<bool>)Dispatcher.Invoke(new Func<Task<bool>>(() => ShowConfirmAsync(request)));
            }

            if (_dialogActive && _dialogCompletion != null)
            {
                _dialogCompletion.TrySetResult(false);
            }

            _dialogActive = true;
            _dialogCompletion = new TaskCompletionSource<bool>();
            _dialogTitle.Text = request.Title;
            _dialogMessage.Text = request.Message;
            _dialogOk.Content = string.IsNullOrEmpty(request.OkText) ? "继续" : request.OkText;
            _dialogLayer.Visibility = Visibility.Visible;
            _dialogLayer.Opacity = 0;
            _dialogLayer.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
            return _dialogCompletion.Task;
        }

        private void CloseDialog(bool result)
        {
            if (!_dialogActive)
            {
                return;
            }

            _dialogActive = false;
            _dialogLayer.Visibility = Visibility.Collapsed;
            TaskCompletionSource<bool> completion = _dialogCompletion;
            _dialogCompletion = null;
            if (completion != null)
            {
                completion.TrySetResult(result);
            }
        }

        private void OnBusyChanged(BusyState state)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { OnBusyChanged(state); }));
                return;
            }

            if (state.Visible)
            {
                _busyActive = true;
                _busyLayer.Visibility = Visibility.Visible;
                _busyLayer.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
                TextBlock title = (TextBlock)_shell.FindName("BusyTitle");
                TextBlock text = (TextBlock)_shell.FindName("BusyText");
                ProgressBar progress = (ProgressBar)_shell.FindName("BusyProgress");
                if (title != null) title.Text = state.Title;
                if (text != null) text.Text = state.Text;
                if (progress != null)
                {
                    progress.Visibility = state.IsIndeterminate ? Visibility.Collapsed : Visibility.Visible;
                    if (!state.IsIndeterminate)
                    {
                        progress.Value = Math.Max(0, Math.Min(100, state.Progress));
                    }
                }

                if (_busyRotate != null)
                {
                    DoubleAnimation spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9));
                    spin.RepeatBehavior = RepeatBehavior.Forever;
                    _busyRotate.BeginAnimation(RotateTransform.AngleProperty, spin);
                }
            }
            else
            {
                _busyActive = false;
                if (_busyRotate != null)
                {
                    _busyRotate.BeginAnimation(RotateTransform.AngleProperty, null);
                }

                DoubleAnimation fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130));
                fade.Completed += delegate
                {
                    if (!_busyActive) _busyLayer.Visibility = Visibility.Collapsed;
                };
                _busyLayer.BeginAnimation(OpacityProperty, fade);
            }
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (App.Instance.Engine.IsBusy || App.Instance.Ui.IsBusy)
            {
                e.Cancel = true;
                App.Instance.ShowToast("请稍候",
                    "正在应用或撤销系统更改，完成后再关闭窗口，避免留下半完成状态。",
                    ToastKind.Warning);
                return;
            }

            _timer.Stop();
            CloseDialog(false);
            AppSettings settings = App.Instance.SettingsService.Settings;
            settings.Maximized = WindowState == WindowState.Maximized;
            if (WindowState == WindowState.Normal)
            {
                settings.WindowWidth = (int)Width;
                settings.WindowHeight = (int)Height;
                settings.WindowLeft = Left;
                settings.WindowTop = Top;
            }

            App.Instance.SettingsService.Save();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _nvidiaGuideLayer != null && _nvidiaGuideLayer.Visibility == Visibility.Visible)
            {
                HideNvidiaGuide();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && _rewardLayer != null && _rewardLayer.Visibility == Visibility.Visible)
            {
                HideReward();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && _dialogActive)
            {
                CloseDialog(false);
                e.Handled = true;
            }
            else if (e.Key == Key.F5)
            {
                Task ignored = RefreshSnapshotAsync();
                e.Handled = true;
            }
        }
    }
}
