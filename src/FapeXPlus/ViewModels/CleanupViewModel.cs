using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;

namespace FapeXPlus.ViewModels
{
    public sealed class CleanupViewModel : ObservableObject
    {
        private bool _isScanning;
        private bool _hasScanned;
        private string _statusText;
        private string _diskText;
        private string _diskPercentText;
        private double _diskUsedPercent;

        public CleanupViewModel(MainViewModel main)
        {
            Categories = new ObservableCollection<CleanupCategory>(App.Instance.Cleanup.CreateCategories());
            foreach (CleanupCategory category in Categories)
            {
                category.PropertyChanged += OnCategoryChanged;
            }

            ScanCommand = new AsyncCommand(ScanAsync);
            CleanCommand = new AsyncCommand(CleanAsync);
            SelectSafeCommand = new RelayCommand(SelectSafe);
            ClearSelectionCommand = new RelayCommand(ClearSelection);
            RefreshDisk(main.Snapshot);
            StatusText = "点击“扫描”统计可清理空间。";
        }

        public ObservableCollection<CleanupCategory> Categories { get; private set; }
        public ICommand ScanCommand { get; private set; }
        public ICommand CleanCommand { get; private set; }
        public ICommand SelectSafeCommand { get; private set; }
        public ICommand ClearSelectionCommand { get; private set; }

        public bool IsScanning
        {
            get { return _isScanning; }
            set { Set(ref _isScanning, value); }
        }

        public bool HasScanned
        {
            get { return _hasScanned; }
            set { Set(ref _hasScanned, value); }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { Set(ref _statusText, value); }
        }

        public string DiskText
        {
            get { return _diskText; }
            set { Set(ref _diskText, value); }
        }

        public string DiskPercentText
        {
            get { return _diskPercentText; }
            set { Set(ref _diskPercentText, value); }
        }

        public double DiskUsedPercent
        {
            get { return _diskUsedPercent; }
            set { Set(ref _diskUsedPercent, value); }
        }

        public string TotalSizeText
        {
            get { return CleanupService.FormatSize(Categories.Sum(x => x.SizeBytes)); }
        }

        public string SelectedSizeText
        {
            get { return CleanupService.FormatSize(Categories.Where(x => x.Selected).Sum(x => x.SizeBytes)); }
        }

        public int SelectedCount
        {
            get { return Categories.Count(x => x.Selected); }
        }

        private void OnCategoryChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Selected" || e.PropertyName == "SizeBytes")
            {
                OnPropertyChanged("SelectedSizeText");
                OnPropertyChanged("SelectedCount");
            }

            if (e.PropertyName == "SizeBytes")
            {
                OnPropertyChanged("TotalSizeText");
            }
        }

        public void RefreshDisk(SystemSnapshot snapshot)
        {
            if (snapshot == null) return;
            DiskText = snapshot.DiskText;
            DiskPercentText = snapshot.DiskPercentText;
            DiskUsedPercent = snapshot.DiskUsedPercent;
        }

        private void SelectSafe()
        {
            foreach (CleanupCategory category in Categories)
            {
                category.Selected = !category.IsAdvanced && (category.SizeBytes > 0 || category.Kind != CleanupKind.Files);
            }

            OnPropertyChanged("SelectedSizeText");
            OnPropertyChanged("SelectedCount");
        }

        private void ClearSelection()
        {
            foreach (CleanupCategory category in Categories)
            {
                category.Selected = false;
            }

            OnPropertyChanged("SelectedSizeText");
            OnPropertyChanged("SelectedCount");
        }

        private async Task ScanAsync()
        {
            if (IsScanning) return;
            IsScanning = true;
            StatusText = "正在扫描缓存与临时文件…";
            try
            {
                Progress<string> progress = new Progress<string>(delegate(string message) { StatusText = message; });
                await App.Instance.Cleanup.ScanAsync(Categories, progress);
                HasScanned = true;
                StatusText = "扫描完成，共发现 " + TotalSizeText + " 可清理内容。";
                OnPropertyChanged("TotalSizeText");
                OnPropertyChanged("SelectedSizeText");
                OnPropertyChanged("SelectedCount");
            }
            catch (Exception ex)
            {
                StatusText = "扫描失败：" + ex.Message;
                AppLog.Error("清理扫描失败", ex);
            }
            finally
            {
                IsScanning = false;
            }
        }

        private async Task CleanAsync()
        {
            IList<CleanupCategory> selected = Categories.Where(x => x.Selected).ToList();
            if (selected.Count == 0)
            {
                App.Instance.ShowToast("没有选择项目", "请先勾选要清理的内容。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("清理选中的内容",
                "将清理 " + selected.Count + " 类内容，预计释放 " + SelectedSizeText + "。\n\n" +
                "临时文件、缩略图和着色器缓存会在需要时自动重建；不会删除个人文档、桌面文件或系统还原点。",
                "开始清理");
            if (!confirmed)
            {
                return;
            }

            App.Instance.Ui.BeginBusy("正在清理", "扫描可以安全删除的文件…");
            CleanupResult result;
            try
            {
                Progress<BatchProgress> progress = new Progress<BatchProgress>(delegate(BatchProgress p)
                {
                    double percent = p.Total <= 0 ? 0 : p.Index * 100.0 / p.Total;
                    App.Instance.Ui.UpdateBusy("正在清理：" + p.Message, percent);
                });
                result = await App.Instance.Cleanup.CleanAsync(selected, progress, System.Threading.CancellationToken.None);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            App.Instance.ShowToast("清理完成", result.Message, ToastKind.Success);
            StatusText = result.Message;
            await ScanAsync();
            OnPropertyChanged("TotalSizeText");
            OnPropertyChanged("SelectedSizeText");
            OnPropertyChanged("SelectedCount");
        }
    }
}
