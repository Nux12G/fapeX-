using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace FapeXPlus.UI
{
    public sealed class GuideView : XamlView
    {
        public GuideView()
            : base("FapeXPlus.UI.GuideView.xaml", null)
        {
            Button video = FindName<Button>("VideoLinkButton");
            Button wiki = FindName<Button>("WikiLinkButton");
            if (video != null) video.Click += OpenLink;
            if (wiki != null) wiki.Click += OpenLink;
        }

        private void OpenLink(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
            {
                return;
            }

            string url = button.Tag as string;
            if (string.IsNullOrWhiteSpace(url))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
            }
        }
    }
}
