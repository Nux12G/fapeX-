using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using FapeXPlus.Core;
using FapeXPlus.UI;

namespace FapeXPlus
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            App app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }

    public sealed class App : Application
    {
        public static App Instance { get; private set; }

        public SettingsService SettingsService { get; private set; }
        public UiService Ui { get; private set; }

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

                ResourceDictionary brushes = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Brushes.xaml");
                ResourceDictionary controls = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Controls.xaml");
                Resources.MergedDictionaries.Add(brushes);
                Resources.MergedDictionaries.Add(controls);

                ThemeManager.InitializeResources();
                ThemeManager.Apply(SettingsService.Settings);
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
