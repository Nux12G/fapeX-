using System.Threading.Tasks;
using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class ServicesView : XamlView
    {
        private readonly ServicesViewModel _viewModel;

        public ServicesView(ServicesViewModel viewModel)
            : base("FapeXPlus.UI.ServicesView.xaml", viewModel)
        {
            _viewModel = viewModel;
        }

        public override void OnShown()
        {
            Task ignored = _viewModel.RefreshAsync();
        }
    }
}
