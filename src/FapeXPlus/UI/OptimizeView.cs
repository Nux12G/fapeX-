using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class OptimizeView : XamlView
    {
        public OptimizeView(OneClickViewModel viewModel)
            : base("FapeXPlus.UI.OptimizeView.xaml", viewModel)
        {
        }
    }
}
