using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.ViewModels
{
    public sealed class StartupItemViewModel : ObservableObject
    {
        private readonly StartupItem _item;

        public StartupItemViewModel(StartupItem item)
        {
            _item = item;
        }

        public StartupItem Item
        {
            get { return _item; }
        }

        public string Name
        {
            get { return _item.Name; }
        }

        public string Command
        {
            get { return _item.Command; }
        }

        public string LocationLabel
        {
            get { return _item.LocationLabel; }
        }

        public bool IsEnabled
        {
            get { return _item.IsEnabled; }
            set
            {
                if (_item.IsEnabled == value)
                {
                    return;
                }

                bool ok = App.Instance.StartupManager.Toggle(_item, value);
                if (!ok)
                {
                    App.Instance.ShowToast("启动项修改失败", "请确认以管理员身份运行。", ToastKind.Error);
                    OnPropertyChanged("IsEnabled");
                    return;
                }

                _item.IsEnabled = value;
                OnPropertyChanged("IsEnabled");
                App.Instance.ShowToast(value ? "已启用启动项" : "已禁用启动项", _item.Name, ToastKind.Info);
            }
        }
    }

    public sealed class ServicesViewModel : ObservableObject
    {
        private bool _isBusy;
        private string _statusText;
        private int _selectedCount;

        public ServicesViewModel()
        {
            Services = new ObservableCollection<ManagedService>();
            StartupItems = new ObservableCollection<StartupItemViewModel>();
            RefreshCommand = new AsyncCommand(RefreshAsync);
            ApplyServicesCommand = new AsyncCommand(ApplyServicesAsync);
            RestoreServicesCommand = new AsyncCommand(RestoreServicesAsync);
            StatusText = "服务与启动项只会修改启动类型，不会删除任何程序。";
        }

        public ObservableCollection<ManagedService> Services { get; private set; }
        public ObservableCollection<StartupItemViewModel> StartupItems { get; private set; }
        public ICommand RefreshCommand { get; private set; }
        public ICommand ApplyServicesCommand { get; private set; }
        public ICommand RestoreServicesCommand { get; private set; }

        public bool IsBusy
        {
            get { return _isBusy; }
            set { Set(ref _isBusy, value); }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { Set(ref _statusText, value); }
        }

        public int SelectedCount
        {
            get { return _selectedCount; }
            set { Set(ref _selectedCount, value); }
        }

        public async Task RefreshAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            StatusText = "正在读取服务与启动项…";
            try
            {
                IList<ManagedService> services = await Task.Run(() => App.Instance.Services.Load());
                IList<StartupItem> startup = await Task.Run(() => App.Instance.StartupManager.Load());
                Services.Clear();
                foreach (ManagedService service in services)
                {
                    service.PropertyChanged += delegate { OnServiceSelectionChanged(); };
                    Services.Add(service);
                }

                StartupItems.Clear();
                foreach (StartupItem item in startup)
                {
                    StartupItems.Add(new StartupItemViewModel(item));
                }

                OnServiceSelectionChanged();
                StatusText = string.Format("读取到 {0} 个可管理服务，{1} 个启动项。", Services.Count, StartupItems.Count);
            }
            catch (Exception ex)
            {
                StatusText = "读取失败：" + ex.Message;
                AppLog.Error("读取服务/启动项失败", ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OnServiceSelectionChanged()
        {
            SelectedCount = Services.Count(x => x.Selected);
        }

        private async Task ApplyServicesAsync()
        {
            List<ManagedService> selected = Services
                .Where(x => x.Selected && !x.IsAtRecommended)
                .ToList();
            if (selected.Count == 0)
            {
                App.Instance.ShowToast("没有需要调整的服务", "选中的服务已处于推荐状态。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("应用服务调整",
                "将调整 " + selected.Count + " 个服务的启动类型，并在修改前保存原始状态。\n\n" +
                "停用遥测、打印或搜索服务可能影响对应功能；请确认你不需要它们。",
                "调整 " + selected.Count + " 个服务");
            if (!confirmed) return;

            List<Tweak> tweaks = selected.Select(x => App.Instance.Services.CreateTweak(x)).ToList();
            App.Instance.Ui.BeginBusy("正在调整服务", "保存原始启动类型…");
            BatchResult result;
            try
            {
                Progress<BatchProgress> progress = new Progress<BatchProgress>(delegate(BatchProgress p)
                {
                    double percent = p.Total <= 0 ? 0 : p.Index * 100.0 / p.Total;
                    App.Instance.Ui.UpdateBusy("正在处理：" + p.Message, percent);
                });
                result = await App.Instance.Engine.ApplyManyAsync(tweaks, progress);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            await RefreshAsync();
            App.Instance.ShowToast(result.Failed == 0 ? "服务已调整" : "部分服务未调整",
                string.Format("{0} 成功，{1} 失败。重启后完全生效。", result.Succeeded, result.Failed),
                result.Failed == 0 ? ToastKind.Success : ToastKind.Warning);
            StatusText = "服务调整完成，重启后完全生效。";
        }

        private async Task RestoreServicesAsync()
        {
            List<Tweak> tweaks = Services
                .Select(x => App.Instance.Services.CreateTweak(x))
                .Where(x => App.Instance.Engine.Backups.Contains(x.Id))
                .ToList();
            if (tweaks.Count == 0)
            {
                App.Instance.ShowToast("没有可恢复的服务", "未找到通过 FapeX 应用的服务更改。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("恢复服务启动类型",
                "将恢复 " + tweaks.Count + " 个服务在修改前的启动类型。", "恢复");
            if (!confirmed) return;

            App.Instance.Ui.BeginBusy("正在恢复服务", "读取服务备份…");
            int failed = 0;
            try
            {
                for (int i = 0; i < tweaks.Count; i++)
                {
                    Tweak tweak = tweaks[i];
                    App.Instance.Ui.UpdateBusy("正在恢复：" + tweak.Name, i * 100.0 / tweaks.Count);
                    ApplyResult result = await App.Instance.Engine.RevertAsync(tweak);
                    if (!result.Success)
                    {
                        failed++;
                    }
                }
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            await RefreshAsync();
            App.Instance.ShowToast(failed == 0 ? "服务已恢复" : "部分服务恢复失败",
                failed == 0 ? "服务启动类型已回到修改前。" : failed + " 个服务没有可用备份。",
                failed == 0 ? ToastKind.Success : ToastKind.Warning);
        }
    }
}
