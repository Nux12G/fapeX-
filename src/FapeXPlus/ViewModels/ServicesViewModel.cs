using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;

namespace FapeXPlus.ViewModels
{
    public sealed class StartupItemViewModel : ObservableObject
    {
        private readonly StartupItem _item;
        private readonly StartupAdviceResult _advice;
        private readonly Action _changed;

        public StartupItemViewModel(StartupItem item, Action changed)
        {
            _item = item;
            _advice = StartupAdvisor.Analyze(item);
            _changed = changed;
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

        public string AdviceLabel
        {
            get { return _advice.Label; }
        }

        public string AdviceReason
        {
            get { return _advice.Reason; }
        }

        public string ImpactLabel
        {
            get { return _advice.Impact; }
        }

        public Brush AdviceBrush
        {
            get
            {
                switch (_advice.Advice)
                {
                    case StartupAdvice.Disable:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xB4, 0x54));
                    case StartupAdvice.Keep:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0x3D, 0xDC, 0x97));
                    default:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0x4F, 0x8C, 0xFF));
                }
            }
        }

        public Brush AdviceTextBrush
        {
            get
            {
                switch (_advice.Advice)
                {
                    case StartupAdvice.Disable:
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0xB4, 0x54));
                    case StartupAdvice.Keep:
                        return new SolidColorBrush(Color.FromRgb(0x3D, 0xDC, 0x97));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0x6B, 0xA8, 0xFF));
                }
            }
        }

        public bool IsRecommendedForOneClick
        {
            get { return StartupAdvisor.IsRecommendedForOneClick(_advice); }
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
                if (_changed != null) _changed();
                App.Instance.ShowToast(value ? "已启用启动项" : "已禁用启动项", _item.Name, ToastKind.Info);
            }
        }

        public bool SetEnabledSilently(bool value)
        {
            if (_item.IsEnabled == value)
            {
                return true;
            }

            if (!App.Instance.StartupManager.Toggle(_item, value))
            {
                return false;
            }

            _item.IsEnabled = value;
            OnPropertyChanged("IsEnabled");
            if (_changed != null) _changed();
            return true;
        }
    }

    public sealed class ServicesViewModel : ObservableObject
    {
        private bool _isBusy;
        private string _statusText;
        private int _selectedCount;
        private string _startupAdviceText;
        private int _startupRecommendedCount;

        public ServicesViewModel()
        {
            Services = new ObservableCollection<ManagedService>();
            StartupItems = new ObservableCollection<StartupItemViewModel>();
            RefreshCommand = new AsyncCommand(RefreshAsync);
            ApplyServicesCommand = new AsyncCommand(ApplyServicesAsync);
            RestoreServicesCommand = new AsyncCommand(RestoreServicesAsync);
            OptimizeStartupCommand = new AsyncCommand(OptimizeStartupAsync);
            _startupAdviceText = "正在读取启动项建议…";
            StatusText = "服务与启动项只会修改启动类型，不会删除任何程序。";
        }

        public ObservableCollection<ManagedService> Services { get; private set; }
        public ObservableCollection<StartupItemViewModel> StartupItems { get; private set; }
        public ICommand RefreshCommand { get; private set; }
        public ICommand ApplyServicesCommand { get; private set; }
        public ICommand RestoreServicesCommand { get; private set; }
        public ICommand OptimizeStartupCommand { get; private set; }

        public string StartupAdviceText
        {
            get { return _startupAdviceText; }
            private set { Set(ref _startupAdviceText, value); }
        }

        public int StartupRecommendedCount
        {
            get { return _startupRecommendedCount; }
            private set { Set(ref _startupRecommendedCount, value); }
        }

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
                    StartupItems.Add(new StartupItemViewModel(item, UpdateStartupCounts));
                }

                OnServiceSelectionChanged();
                UpdateStartupCounts();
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

        private void UpdateStartupCounts()
        {
            int enabled = StartupItems.Count(x => x.IsEnabled);
            int recommended = StartupItems.Count(x => x.IsEnabled && x.IsRecommendedForOneClick);
            StartupRecommendedCount = recommended;
            StartupAdviceText = recommended > 0
                ? string.Format("已启用 {0} 项 · 建议禁用 {1} 项更新器/后台助手", enabled, recommended)
                : string.Format("已启用 {0} 项 · 没有需要一键处理的启动项", enabled);
        }

        private async Task OptimizeStartupAsync()
        {
            List<StartupItemViewModel> targets = StartupItems
                .Where(x => x.IsEnabled && x.IsRecommendedForOneClick)
                .ToList();
            if (targets.Count == 0)
            {
                App.Instance.ShowToast("启动项已经清爽", "当前没有建议禁用的更新器/后台助手。", ToastKind.Info);
                return;
            }

            string names = string.Join("、", targets.Take(6).Select(x => x.Name).ToArray());
            if (targets.Count > 6) names += " 等";
            bool confirmed = await App.Instance.ConfirmAsync("一键优化启动项",
                "将禁用 " + targets.Count + " 个建议项：" + names + "。\n\n" +
                "只处理更新器/后台助手，不会碰安全、驱动、音频、输入和反作弊启动项；" +
                "每一项都可以在列表中重新启用。",
                "禁用 " + targets.Count + " 项");
            if (!confirmed) return;

            int failed = 0;
            foreach (StartupItemViewModel item in targets)
            {
                if (!item.SetEnabledSilently(false))
                {
                    failed++;
                }
            }

            UpdateStartupCounts();
            App.Instance.ShowToast(failed == 0 ? "启动项已优化" : "部分启动项未优化",
                failed == 0
                    ? "已禁用 " + targets.Count + " 个更新器/后台助手；可随时在列表中重新启用。"
                    : failed + " 个启动项没有修改成功，请确认管理员权限。",
                failed == 0 ? ToastKind.Success : ToastKind.Warning);
            StatusText = "启动项建议已应用；可随时手动切回。";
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
