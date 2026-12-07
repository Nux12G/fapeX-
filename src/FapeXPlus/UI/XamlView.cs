using System.Windows;
using System.Windows.Controls;
using FapeXPlus.Core;

namespace FapeXPlus.UI
{
    public interface IAppPage
    {
        void OnShown();
    }

    public abstract class XamlView : UserControl, IAppPage
    {
        protected readonly FrameworkElement Root;

        protected XamlView(string resourceName, object viewModel)
        {
            Root = (FrameworkElement)XamlLoader.Load(resourceName);
            Content = Root;
            DataContext = viewModel;
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            VerticalContentAlignment = VerticalAlignment.Stretch;
        }

        protected T FindName<T>(string name) where T : class
        {
            return Root.FindName(name) as T;
        }

        public virtual void OnShown()
        {
        }
    }
}
