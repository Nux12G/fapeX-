using System.Windows.Controls;
using System.Windows.Media.Imaging;
using FapeXPlus.Core;
using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class SettingsView : XamlView
    {
        public SettingsView(SettingsViewModel viewModel)
            : base("FapeXPlus.UI.SettingsView.xaml", viewModel)
        {
            Image logo = FindName<Image>("AboutLogo");
            if (logo != null)
            {
                logo.Source = ImageAssets.Load("FapeXPlus.Assets.logo.png");
            }
        }
    }
}
