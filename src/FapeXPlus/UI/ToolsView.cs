using System.Threading.Tasks;
using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class ToolsView : XamlView
    {
        private readonly ToolsViewModel _viewModel;

        public ToolsView(ToolsViewModel viewModel)
            : base("FapeXPlus.UI.ToolsView.xaml", viewModel)
        {
            _viewModel = viewModel;
        }

        public override void OnShown()
        {
            if (_viewModel.Processes.Count == 0)
            {
                Task ignored = _viewModel.RefreshProcessesAsync();
            }
        }
    }
}
