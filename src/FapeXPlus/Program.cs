using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;
using FapeXPlus.UI;
using FapeXPlus.ViewModels;

namespace FapeXPlus
{
#if !SMOKE_TEST
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                App app = new App();
                app.InitializeComponent();
                app.Run();
            }
            catch (Exception ex)
            {
                MessageBox.Show("FapeX PLUS 无法启动：\n\n" + ex.Message, "FapeX PLUS",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

#endif

    public sealed class App : Application
    {
        public static App Instance { get; private set; }

        public SettingsService SettingsService { get; private set; }
        public UiService Ui { get; private set; }
        public TweakCatalog Catalog { get; private set; }
        public TweakEngine Engine { get; private set; }
        public SystemInfoService SystemInfo { get; private set; }
        public CleanupService Cleanup { get; private set; }
        public ToolService Tools { get; private set; }
        public NvidiaService Nvidia { get; private set; }
        public StartupService StartupManager { get; private set; }
        public ServiceCatalog Services { get; private set; }
        public GameMemoryGuard GameGuard { get; private set; }
        public MainViewModel ViewModel { get; set; }

        public App()
        {
            Instance = this;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }

        public void InitializeComponent()
        {
            // Runtime XAML: no generated App.g.cs is required.
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                AppPaths.EnsureCreated();
                SettingsService = new SettingsService();
                Ui = new UiService();

                Resources["InverseBoolConverter"] = new InverseBoolConverter();
                Resources["BoolToVisibility"] = new BoolVisibilityConverter();
                Resources["EmptyStringVisibility"] = new EmptyStringVisibilityConverter();
                Resources["PercentConverter"] = new PercentConverter();
                Resources["TrueVisibility"] = new BooleanToVisibilityConverter();

                ResourceDictionary brushes = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Brushes.xaml");
                ResourceDictionary controls = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Controls.xaml");
                ResourceDictionary templates = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.DataTemplates.xaml");
                // Deferred DataTemplates need their own merged scope to resolve
                // StaticResource styles at template-instantiation time.
                ResourceDictionary templateBrushes = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Brushes.xaml");
                ResourceDictionary templateControls = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Controls.xaml");
                templates.MergedDictionaries.Add(templateBrushes);
                templates.MergedDictionaries.Add(templateControls);
                templates["InverseBoolConverter"] = Resources["InverseBoolConverter"];
                templates["BoolToVisibility"] = Resources["BoolToVisibility"];
                templates["EmptyStringVisibility"] = Resources["EmptyStringVisibility"];
                templates["PercentConverter"] = Resources["PercentConverter"];
                templates["TrueVisibility"] = Resources["TrueVisibility"];

                Resources.MergedDictionaries.Add(brushes);
                Resources.MergedDictionaries.Add(controls);
                Resources.MergedDictionaries.Add(templates);

                ThemeManager.InitializeResources();
                ThemeManager.Apply(SettingsService.Settings);

                Catalog = new TweakCatalog();
                Engine = new TweakEngine(new BackupStore(), Catalog);
                Engine.ExpertMode = SettingsService.Settings.ExpertMode;
                SystemInfo = new SystemInfoService();
                Cleanup = new CleanupService();
                Tools = new ToolService();
                Nvidia = new NvidiaService();
                StartupManager = new StartupService();
                Services = new ServiceCatalog();
                if (!SettingsService.Settings.GameGuardSinglePlayerConfirmed)
                {
                    SettingsService.Settings.GameGuardEnabled = false;
                    SettingsService.Settings.GameGuardAutoTrim = false;
                }

                GameGuard = new GameMemoryGuard(SettingsService.Settings);
                if (SettingsService.Settings.GameGuardEnabled &&
                    SettingsService.Settings.GameGuardSinglePlayerConfirmed &&
                    !string.IsNullOrWhiteSpace(SettingsService.Settings.GameGuardProcess))
                {
                    GameGuard.Start();
                }

                ViewModel = new MainViewModel();

                AppLog.Info("FapeX PLUS 启动");

                MainWindow window = new MainWindow();
                MainWindow = window;
                window.Show();
            }
            catch (Exception ex)
            {
                AppLog.Error("启动失败", ex);
                MessageBox.Show("FapeX PLUS 启动失败：\n\n" + ex.Message + "\n\n详细信息已写入日志：\n" + AppLog.FilePath,
                    "FapeX PLUS", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (GameGuard != null)
                {
                    GameGuard.Dispose();
                }

                if (SettingsService != null)
                {
                    SettingsService.Save();
                }

                AppLog.Info("FapeX PLUS 退出");
            }
            catch
            {
            }

            base.OnExit(e);
        }

        public void ShowToast(string title, string message, ToastKind kind)
        {
            if (Ui != null)
            {
                Ui.Toast(title, message, kind);
            }
        }

        public Task<bool> ConfirmAsync(string title, string message, string okText = "继续")
        {
            return Ui != null ? Ui.ConfirmAsync(title, message, okText) : Task.FromResult(true);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLog.Error("未处理的界面异常", e.Exception);
            try
            {
                if (Ui != null)
                {
                    Ui.EndBusy();
                    ShowToast("发生了一个错误", e.Exception.Message, ToastKind.Error);
                }
            }
            catch
            {
            }

            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            AppLog.Error("未处理的应用程序异常", e.ExceptionObject as Exception);
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            AppLog.Error("未观察的异步异常", e.Exception);
            e.SetObserved();
        }
    }
}
