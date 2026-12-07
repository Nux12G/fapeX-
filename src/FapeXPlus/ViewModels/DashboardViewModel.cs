using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.ViewModels
{
    public sealed class DashboardViewModel : ObservableObject
    {
        private readonly Action<string> _navigate;
        private readonly MainViewModel _main;
        private bool _isScanning;

        public DashboardViewModel(MainViewModel main, Action<string> navigate)
        {
            _main = main;
            _navigate = navigate;
            Recommended = new ObservableCollection<TweakItemViewModel>();
            ScanCommand = new AsyncCommand(ScanAsync);
            OpenOneClickCommand = new RelayCommand(() => _navigate("Optimize"));
            OpenGuideCommand = new RelayCommand(() => _navigate("Guide"));
            ReloadRecommended();
        }

        public MainViewModel Main
        {
            get { return _main; }
        }

        public ObservableCollection<TweakItemViewModel> Recommended { get; private set; }
        public ICommand ScanCommand { get; private set; }
        public ICommand OpenOneClickCommand { get; private set; }
        public ICommand OpenGuideCommand { get; private set; }

        public bool IsScanning
        {
            get { return _isScanning; }
            set { Set(ref _isScanning, value); }
        }

        public void ReloadRecommended()
        {
            Recommended.Clear();
            IEnumerable<Tweak> picks = App.Instance.Catalog.All
                .Where(x => x.Recommended && x.Risk == TweakRisk.Safe)
                .OrderBy(x => x.Category)
                .Take(5);
            foreach (Tweak tweak in picks)
            {
                Recommended.Add(new TweakItemViewModel(tweak, App.Instance.Engine, delegate
                {
                    Task ignored = _main.RefreshAsync();
                }));
            }
        }

        private async Task ScanAsync()
        {
            IsScanning = true;
            try
            {
                await _main.RefreshAsync();
                App.Instance.ShowToast("扫描完成", "系统状态已更新。", ToastKind.Success);
            }
            finally
            {
                IsScanning = false;
            }
        }
    }

    public sealed class OptimizationProfile
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Tagline { get; set; }
        public string Description { get; set; }
        public string Glyph { get; set; }
        public string Badge { get; set; }
        public string RiskNote { get; set; }
        public Brush Gradient { get; set; }
        public IList<string> TweakIds { get; set; }

        public OptimizationProfile()
        {
            TweakIds = new List<string>();
        }

        public int Count
        {
            get { return TweakIds.Count; }
        }
    }
}
