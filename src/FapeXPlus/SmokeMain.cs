#if SMOKE_TEST
using System;
using System.IO;
using System.Windows;
using FapeXPlus.Core;
using FapeXPlus.UI;

namespace FapeXPlus
{
    public static class SmokeMain
    {
        private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "FapeX_smoke.log");

        private static void Mark(string text)
        {
            File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + Environment.NewLine);
        }

        [STAThread]
        public static void Main()
        {
            try
            {
                File.WriteAllText(LogPath, "");
                Mark("start");
                Application app = new Application();
                Mark("application created");
                ResourceDictionary brushes = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Brushes.xaml");
                Mark("brushes loaded");
                ResourceDictionary controls = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.Controls.xaml");
                Mark("controls loaded");
                ResourceDictionary templates = XamlLoader.Load<ResourceDictionary>("FapeXPlus.Themes.DataTemplates.xaml");
                Mark("templates loaded");
                app.Resources.MergedDictionaries.Add(brushes);
                app.Resources.MergedDictionaries.Add(controls);
                app.Resources.MergedDictionaries.Add(templates);
                app.Resources["InverseBoolConverter"] = new InverseBoolConverter();
                app.Resources["BoolToVisibility"] = new BoolVisibilityConverter();
                app.Resources["EmptyStringVisibility"] = new EmptyStringVisibilityConverter();
                app.Resources["PercentConverter"] = new PercentConverter();
                app.Resources["TrueVisibility"] = new System.Windows.Controls.BooleanToVisibilityConverter();
                ThemeManager.InitializeResources();
                Models.AppSettings settings = new Models.AppSettings();
                ThemeManager.Apply(settings);
                Mark("resources ready");

                string[] views = {
                    "FapeXPlus.UI.Shell.xaml",
                    "FapeXPlus.UI.DashboardView.xaml",
                    "FapeXPlus.UI.OptimizeView.xaml",
                    "FapeXPlus.UI.TweakPageView.xaml",
                    "FapeXPlus.UI.CleanupView.xaml",
                    "FapeXPlus.UI.ServicesView.xaml",
                    "FapeXPlus.UI.ToolsView.xaml",
                    "FapeXPlus.UI.GuideView.xaml",
                    "FapeXPlus.UI.SettingsView.xaml"
                };
                foreach (string view in views)
                {
                    Mark("loading " + view);
                    object value = XamlLoader.Load(view);
                    Mark("OK " + view + " -> " + value.GetType().Name);
                }

                Mark("ALL OK");
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                Mark("SMOKE FAIL " + ex);
                Environment.Exit(2);
            }
        }
    }
}
#endif
