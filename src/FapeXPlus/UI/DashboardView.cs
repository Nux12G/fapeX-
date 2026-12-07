using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using FapeXPlus.Controls;
using FapeXPlus.ViewModels;

namespace FapeXPlus.UI
{
    public sealed class DashboardView : XamlView
    {
        private readonly DashboardViewModel _viewModel;
        private readonly RingChart _ring;
        private readonly HistoryGraph _cpuGraph;

        public DashboardView(DashboardViewModel viewModel)
            : base("FapeXPlus.UI.DashboardView.xaml", viewModel)
        {
            _viewModel = viewModel;
            _ring = FindName<RingChart>("HealthRing");
            _cpuGraph = FindName<HistoryGraph>("CpuGraph");
            Button reward = FindName<Button>("RewardButton");
            if (reward != null)
            {
                reward.Click += delegate
                {
                    MainWindow window = Window.GetWindow(this) as MainWindow;
                    if (window != null)
                    {
                        window.ShowReward();
                    }
                };
            }

            Loaded += OnLoaded;
            _viewModel.Main.PropertyChanged += OnMainPropertyChanged;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            UpdateVisuals();
        }

        private void OnMainPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Snapshot")
            {
                Dispatcher.BeginInvoke(new Action(UpdateVisuals));
            }
        }

        private void UpdateVisuals()
        {
            if (_viewModel.Main.Snapshot == null)
            {
                return;
            }

            if (_ring != null)
            {
                _ring.AnimateTo(_viewModel.Main.Snapshot.HealthScore);
            }

            if (_cpuGraph != null)
            {
                _cpuGraph.Add(_viewModel.Main.Snapshot.CpuUsage);
            }
        }

        public override void OnShown()
        {
            _viewModel.ReloadRecommended();
            Task ignored = _viewModel.Main.RefreshAsync();
        }
    }
}
