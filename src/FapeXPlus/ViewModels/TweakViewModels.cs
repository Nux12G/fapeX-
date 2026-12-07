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
    public sealed class TweakGroupViewModel
    {
        public string Group { get; set; }
        public string Icon { get; set; }
        public ObservableCollection<TweakItemViewModel> Items { get; set; }
        public string CountText { get; set; }

        public TweakGroupViewModel()
        {
            Items = new ObservableCollection<TweakItemViewModel>();
        }
    }

    public sealed class TweakItemViewModel : ObservableObject
    {
        private readonly TweakEngine _engine;
        private readonly Action _changed;
        private bool _isApplied;
        private bool _isBusy;
        private string _statusText;
        private bool _suppress;

        public TweakItemViewModel(Tweak tweak, TweakEngine engine, Action changed)
        {
            Tweak = tweak;
            _engine = engine;
            _changed = changed;
            _isApplied = engine.IsApplied(tweak);
            _statusText = _isApplied ? "已开启" : "未开启";
        }

        public Tweak Tweak { get; private set; }

        public string Name
        {
            get { return Tweak.Name; }
        }

        public string Description
        {
            get { return Tweak.Description; }
        }

        public string Tip
        {
            get { return Tweak.Tip; }
        }

        public string Consequence
        {
            get { return Tweak.Consequence; }
        }

        public bool HasConsequence
        {
            get { return Tweak.HasConsequence; }
        }

        public string RiskLabel
        {
            get { return Tweak.RiskLabel; }
        }

        public Brush RiskBrush
        {
            get
            {
                switch (Tweak.Risk)
                {
                    case TweakRisk.Advanced:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xB4, 0x54));
                    case TweakRisk.Experimental:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0x5C, 0x7A));
                    default:
                        return new SolidColorBrush(Color.FromArgb(0x1A, 0x3D, 0xDC, 0x97));
                }
            }
        }

        public Brush RiskTextBrush
        {
            get
            {
                switch (Tweak.Risk)
                {
                    case TweakRisk.Advanced:
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0xB4, 0x54));
                    case TweakRisk.Experimental:
                        return new SolidColorBrush(Color.FromRgb(0xFF, 0x5C, 0x7A));
                    default:
                        return new SolidColorBrush(Color.FromRgb(0x3D, 0xDC, 0x97));
                }
            }
        }

        public bool ShowPro
        {
            get { return Tweak.Pro; }
        }

        public bool IsApplied
        {
            get { return _isApplied; }
            set
            {
                if (_suppress || _isApplied == value)
                {
                    return;
                }

                _isApplied = value;
                OnPropertyChanged("IsApplied");
                _statusText = value ? "正在应用…" : "正在恢复…";
                OnPropertyChanged("StatusText");
                ApplyToggle(value);
            }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (Set(ref _isBusy, value))
                {
                    OnPropertyChanged("StatusText");
                }
            }
        }

        public string StatusText
        {
            get
            {
                if (IsBusy) return _statusText;
                return _isApplied ? "已开启" : "未开启";
            }
        }

        private async void ApplyToggle(bool enable)
        {
            IsBusy = true;
            _statusText = enable ? "正在应用…" : "正在恢复…";
            try
            {
                if (enable && Tweak.Risk != TweakRisk.Safe &&
                    App.Instance.SettingsService.Settings.ConfirmBeforeApply)
                {
                    string details = Tweak.Name + "\n\n" + Tweak.Description + "\n\n" + Tweak.Tip;
                    if (Tweak.HasConsequence)
                    {
                        details += "\n\n可能后果：" + Tweak.Consequence;
                    }

                    bool confirmed = await App.Instance.ConfirmAsync(
                        Tweak.Risk == TweakRisk.Experimental ? "启用实验性项目？" : "启用进阶项目？",
                        details,
                        "确认启用");
                    if (!confirmed)
                    {
                        RevertUi(!enable);
                        return;
                    }
                }

                ApplyResult result = enable
                    ? await _engine.ApplyAsync(Tweak)
                    : await _engine.RevertAsync(Tweak);

                if (!result.Success)
                {
                    RevertUi(!enable);
                    App.Instance.ShowToast("没有应用更改", result.Message, ToastKind.Error);
                    return;
                }

                _isApplied = enable;
                _statusText = enable ? "已开启" : "未开启";
                OnPropertyChanged("IsApplied");
                OnPropertyChanged("StatusText");
                App.Instance.ShowToast(enable ? "已应用" : "已恢复", Tweak.Name,
                    enable ? ToastKind.Success : ToastKind.Info);
                if (_changed != null)
                {
                    _changed();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("切换优化项失败: " + Tweak.Id, ex);
                RevertUi(!enable);
                App.Instance.ShowToast("操作失败", ex.Message, ToastKind.Error);
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged("StatusText");
            }
        }

        private void RevertUi(bool applied)
        {
            _suppress = true;
            _isApplied = applied;
            OnPropertyChanged("IsApplied");
            _statusText = applied ? "已开启" : "未开启";
            OnPropertyChanged("StatusText");
            _suppress = false;
        }
    }

    public sealed class TweakPageViewModel : ObservableObject
    {
        private readonly TweakCategory _category;
        private readonly MainViewModel _main;
        private string _heroTitle;
        private string _heroText;
        private string _heroGlyph;
        private string _quickLabel;
        private bool _hasHero;

        public TweakPageViewModel(TweakCategory category, string title, string subtitle, MainViewModel main)
        {
            _category = category;
            _main = main;
            Title = title;
            Subtitle = subtitle;
            Groups = new ObservableCollection<TweakGroupViewModel>();
            ApplyRecommendedCommand = new AsyncCommand(ApplyRecommendedAsync);
            RevertPageCommand = new AsyncCommand(RevertPageAsync);
            QuickApplyCommand = new AsyncCommand(QuickApplyAsync);
            Reload();
        }

        public string Title { get; private set; }
        public string Subtitle { get; private set; }
        public ObservableCollection<TweakGroupViewModel> Groups { get; private set; }
        public ICommand ApplyRecommendedCommand { get; private set; }
        public ICommand RevertPageCommand { get; private set; }
        public ICommand QuickApplyCommand { get; private set; }

        public bool HasHero
        {
            get { return _hasHero; }
            set { Set(ref _hasHero, value); }
        }

        public string HeroTitle
        {
            get { return _heroTitle; }
            set { Set(ref _heroTitle, value); }
        }

        public string HeroText
        {
            get { return _heroText; }
            set { Set(ref _heroText, value); }
        }

        public string HeroGlyph
        {
            get { return _heroGlyph; }
            set { Set(ref _heroGlyph, value); }
        }

        public string QuickLabel
        {
            get { return _quickLabel; }
            set { Set(ref _quickLabel, value); }
        }

        public void SetHero(string glyph, string title, string text, string quickLabel)
        {
            HeroGlyph = glyph;
            HeroTitle = title;
            HeroText = text;
            QuickLabel = quickLabel;
            HasHero = true;
        }

        public void Reload()
        {
            Groups.Clear();
            bool expert = App.Instance.SettingsService.Settings.ExpertMode;
            IEnumerable<Tweak> tweaks = App.Instance.Catalog.ByCategory(_category)
                .Where(x => expert || x.Risk != TweakRisk.Experimental);

            foreach (IGrouping<string, Tweak> group in tweaks.GroupBy(x => x.Group))
            {
                TweakGroupViewModel vm = new TweakGroupViewModel();
                vm.Group = group.Key;
                vm.Icon = group.First().GroupIcon;
                foreach (Tweak tweak in group)
                {
                    vm.Items.Add(new TweakItemViewModel(tweak, App.Instance.Engine, OnChanged));
                }

                vm.CountText = vm.Items.Count + " 项";
                Groups.Add(vm);
            }
        }

        private void OnChanged()
        {
            if (_main != null)
            {
                Task ignored = _main.RefreshAsync();
            }
        }

        private IList<Tweak> GetAllVisible()
        {
            return Groups.SelectMany(x => x.Items).Select(x => x.Tweak).ToList();
        }

        private async Task ApplyRecommendedAsync()
        {
            IList<Tweak> candidates = GetAllVisible()
                .Where(x => x.Recommended && x.Risk != TweakRisk.Experimental && !App.Instance.Engine.IsApplied(x))
                .ToList();
            if (candidates.Count == 0)
            {
                App.Instance.ShowToast("无需重复应用", "本页推荐项已经全部开启。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("应用本页推荐项",
                "将应用 " + candidates.Count + " 项推荐优化。每项都会在修改前保存原始状态，随后可在本页或工具箱中撤销。",
                "应用 " + candidates.Count + " 项");
            if (!confirmed)
            {
                return;
            }

            await RunBatch(candidates, "应用推荐项");
        }

        private async Task QuickApplyAsync()
        {
            IList<string> ids = new List<string>();
            foreach (TweakItemViewModel item in Groups.SelectMany(x => x.Items))
            {
                if (item.Tweak.Recommended && !App.Instance.Engine.IsApplied(item.Tweak))
                {
                    ids.Add(item.Tweak.Id);
                }
            }

            IList<Tweak> candidates = App.Instance.Catalog.ForIds(ids);
            if (candidates.Count == 0)
            {
                App.Instance.ShowToast("鼠标已经调校", "推荐项均已开启，可直接在下方微调。", ToastKind.Info);
                return;
            }

            await RunBatch(candidates.ToList(), "应用鼠标推荐项");
        }

        private async Task RevertPageAsync()
        {
            IList<Tweak> applied = GetAllVisible().Where(x => App.Instance.Engine.IsApplied(x)).ToList();
            if (applied.Count == 0)
            {
                App.Instance.ShowToast("没有可恢复的项目", "本页当前没有已开启的优化。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("恢复本页全部更改",
                "将按原始快照恢复 " + applied.Count + " 项设置。保存的备份只会恢复一次，恢复后即删除。",
                "恢复 " + applied.Count + " 项");
            if (!confirmed)
            {
                return;
            }

            App.Instance.Ui.BeginBusy("正在恢复", "读取备份快照…");
            int done = 0;
            int failed = 0;
            try
            {
                foreach (Tweak tweak in applied)
                {
                    done++;
                    App.Instance.Ui.UpdateBusy("正在恢复：" + tweak.Name,
                        done * 100.0 / applied.Count);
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

            Reload();
            App.Instance.ShowToast(failed == 0 ? "恢复完成" : "部分恢复失败",
                failed == 0 ? "本页设置已回到应用前的状态。" : failed + " 项没有找到可用备份。",
                failed == 0 ? ToastKind.Success : ToastKind.Warning);
            if (_main != null)
            {
                await _main.RefreshAsync();
            }
        }

        private async Task RunBatch(IList<Tweak> tweaks, string label)
        {
            App.Instance.Ui.BeginBusy("正在应用更改", "准备备份原始状态…");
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

            Reload();
            OnChanged();
            if (result.Failed == 0)
            {
                App.Instance.ShowToast("优化完成",
                    string.Format("{0} 已应用，{1} 项原本已是目标状态。", result.Succeeded, result.Skipped),
                    ToastKind.Success);
            }
            else
            {
                string first = result.Errors.Count > 0 ? result.Errors[0] : "未知原因";
                App.Instance.ShowToast("部分项目未应用",
                    string.Format("{0} 成功，{1} 失败。{2}", result.Succeeded, result.Failed, first),
                    ToastKind.Warning);
            }
        }
    }
}
