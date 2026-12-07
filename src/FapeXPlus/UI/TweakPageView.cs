using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class TweakPageView : XamlView
    {
        private readonly TweakPageViewModel _viewModel;

        public TweakPageView(TweakPageViewModel viewModel)
            : base("FapeXPlus.UI.TweakPageView.xaml", viewModel)
        {
            _viewModel = viewModel;
        }

        public override void OnShown()
        {
            _viewModel.Reload();
        }
    }
}
