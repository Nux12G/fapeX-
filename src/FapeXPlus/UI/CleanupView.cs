using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class CleanupView : XamlView
    {
        private readonly CleanupViewModel _viewModel;

        public CleanupView(CleanupViewModel viewModel)
            : base("FapeXPlus.UI.CleanupView.xaml", viewModel)
        {
            _viewModel = viewModel;
        }

        public override void OnShown()
        {
            if (App.Instance.ViewModel != null)
            {
                _viewModel.RefreshDisk(App.Instance.ViewModel.Snapshot);
            }
        }
    }
}
