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
using FapeXPlus.UI;

namespace FapeXPlus.ViewModels
{
    public sealed class AccentOption
    {
        public string Name { get; set; }
        public string Label { get; set; }
        public Brush Swatch { get; set; }
    }

    public sealed class SettingsViewModel : ObservableObject
    {
        private readonly AppSettings _settings;

        public SettingsViewModel()
        {
            _settings = App.Instance.SettingsService.Settings;
            Accents = new ObservableCollection<AccentOption>();
            Accents.Add(NewAccent("Blue", "星海蓝", "#4F8CFF"));
            Accents.Add(NewAccent("Violet", "幻夜紫", "#A855F7"));
            Accents.Add(NewAccent("Emerald", "翡翠青", "#22C55E"));
            Accents.Add(NewAccent("Sunset", "日落橙", "#FB923C"));

            SetThemeCommand = new RelayCommand(SetTheme);
            SetAccentCommand = new RelayCommand(SetAccent);
            FontIncreaseCommand = new RelayCommand(() => ChangeFont(0.05));
            FontDecreaseCommand = new RelayCommand(() => ChangeFont(-0.05));
            FontResetCommand = new RelayCommand(() => SetFont(1.0));
            SetAnimationCommand = new RelayCommand(SetAnimation);
            ResetAllCommand = new AsyncCommand(ResetAllAsync);
            OpenBackupFolderCommand = new RelayCommand(() => App.Instance.Tools.OpenPath(AppPaths.BackupDirectory));
            RestoreAllCommand = new AsyncCommand(RestoreAllAsync);
            RestorePointCommand = new AsyncCommand(RestorePointAsync);
            BackupCountText = App.Instance.Engine.Backups.Count + " 项";
        }

        public ObservableCollection<AccentOption> Accents { get; private set; }
        public ICommand SetThemeCommand { get; private set; }
        public ICommand SetAccentCommand { get; private set; }
        public ICommand FontIncreaseCommand { get; private set; }
        public ICommand FontDecreaseCommand { get; private set; }
        public ICommand FontResetCommand { get; private set; }
        public ICommand SetAnimationCommand { get; private set; }
        public ICommand ResetAllCommand { get; private set; }
        public ICommand OpenBackupFolderCommand { get; private set; }
        public ICommand RestoreAllCommand { get; private set; }
        public ICommand RestorePointCommand { get; private set; }

        public string ThemeLabel
        {
            get { return _settings.Theme == "Light" ? "明亮模式" : "深色模式"; }
        }

        public bool IsLight
        {
            get { return _settings.Theme == "Light"; }
        }

        public string FontLabel
        {
            get { return string.Format("界面字号  {0:0}%", _settings.FontScale * 100); }
        }

        public string AnimationLabel
        {
            get
            {
                switch (_settings.AnimationLevel)
                {
                    case "Off":
                        return "关闭动画";
                    case "Soft":
                        return "轻柔";
                    default:
                        return "丰富";
                }
            }
        }

        public bool ExpertMode
        {
            get { return _settings.ExpertMode; }
            set
            {
                if (_settings.ExpertMode == value) return;
                _settings.ExpertMode = value;
                App.Instance.Engine.ExpertMode = value;
                App.Instance.SettingsService.Save();
                OnPropertyChanged("ExpertMode");
                App.Instance.ShowToast(value ? "专家模式已开启" : "专家模式已关闭",
                    value ? "实验性项目现在会显示在对应页面。" : "实验性项目已隐藏，已应用的项目不受影响。",
                    ToastKind.Info);
            }
        }

        public bool ConfirmBeforeApply
        {
            get { return _settings.ConfirmBeforeApply; }
            set
            {
                if (_settings.ConfirmBeforeApply == value) return;
                _settings.ConfirmBeforeApply = value;
                App.Instance.SettingsService.Save();
                OnPropertyChanged("ConfirmBeforeApply");
            }
        }

        public string BackupCountText { get; private set; }
        public string BackupPathText { get { return AppPaths.BackupDirectory; } }
        public string VersionText { get { return "FapeX PLUS v" + AppPaths.Version; } }
        public string BuildText { get { return "运行时 .NET Framework 4.8 · 单文件便携版"; } }

        private AccentOption NewAccent(string name, string label, string color)
        {
            AccentOption option = new AccentOption();
            option.Name = name;
            option.Label = label;
            option.Swatch = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            return option;
        }

        private void SetTheme(object parameter)
        {
            string theme = Convert.ToString(parameter);
            if (string.IsNullOrWhiteSpace(theme) || _settings.Theme == theme) return;
            _settings.Theme = theme;
            App.Instance.SettingsService.Save();
            ThemeManager.Apply(_settings);
            OnPropertyChanged("ThemeLabel");
            OnPropertyChanged("IsLight");
        }

        private void SetAccent(object parameter)
        {
            string accent = Convert.ToString(parameter);
            if (string.IsNullOrWhiteSpace(accent) || _settings.Accent == accent) return;
            _settings.Accent = accent;
            App.Instance.SettingsService.Save();
            ThemeManager.Apply(_settings);
        }

        private void ChangeFont(double delta)
        {
            SetFont(_settings.FontScale + delta);
        }

        private void SetFont(double value)
        {
            if (value < 0.9) value = 0.9;
            if (value > 1.3) value = 1.3;
            _settings.FontScale = Math.Round(value, 2);
            App.Instance.SettingsService.Save();
            ThemeManager.ApplyFontScale(_settings.FontScale);
            OnPropertyChanged("FontLabel");
        }

        private void SetAnimation(object parameter)
        {
            string level = Convert.ToString(parameter);
            if (level != "Off" && level != "Soft" && level != "Rich") return;
            _settings.AnimationLevel = level;
            App.Instance.SettingsService.Save();
            OnPropertyChanged("AnimationLabel");
            if (App.Instance.MainWindow is MainWindow)
            {
                ((MainWindow)App.Instance.MainWindow).ApplyAnimationLevel();
            }
        }

        private async Task ResetAllAsync()
        {
            bool confirmed = await App.Instance.ConfirmAsync("重置应用设置",
                "只会重置 FapeX PLUS 的外观、字号、动画与确认选项，不会改动已经应用的 Windows 优化，也不会删除备份。",
                "重置应用设置");
            if (!confirmed) return;

            App.Instance.SettingsService.Reset();
            AppSettings fresh = App.Instance.SettingsService.Settings;
            _settings.Theme = fresh.Theme;
            _settings.Accent = fresh.Accent;
            _settings.FontScale = fresh.FontScale;
            _settings.AnimationLevel = fresh.AnimationLevel;
            _settings.ExpertMode = fresh.ExpertMode;
            _settings.ConfirmBeforeApply = fresh.ConfirmBeforeApply;
            App.Instance.Engine.ExpertMode = fresh.ExpertMode;
            ThemeManager.Apply(_settings);
            OnPropertyChanged("ThemeLabel");
            OnPropertyChanged("IsLight");
            OnPropertyChanged("FontLabel");
            OnPropertyChanged("AnimationLabel");
            OnPropertyChanged("ExpertMode");
            OnPropertyChanged("ConfirmBeforeApply");
            App.Instance.ShowToast("已重置", "应用外观设置已恢复默认。", ToastKind.Success);
        }

        private async Task RestoreAllAsync()
        {
            if (App.Instance.Engine.Backups.Count == 0)
            {
                App.Instance.ShowToast("没有备份", "当前没有可恢复的优化项。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("恢复全部优化",
                "将恢复全部 " + App.Instance.Engine.Backups.Count + " 项 FapeX 备份。", "恢复全部");
            if (!confirmed) return;

            App.Instance.Ui.BeginBusy("正在恢复", "读取备份…");
            BatchResult result;
            try
            {
                result = await App.Instance.Engine.RestoreAllAsync(null);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            BackupCountText = App.Instance.Engine.Backups.Count + " 项";
            OnPropertyChanged("BackupCountText");
            App.Instance.ShowToast(result.Failed == 0 ? "恢复完成" : "部分恢复失败",
                string.Format("{0} 成功，{1} 失败。", result.Succeeded, result.Failed),
                result.Failed == 0 ? ToastKind.Success : ToastKind.Warning);
        }

        private async Task RestorePointAsync()
        {
            App.Instance.Ui.BeginBusy("正在创建还原点", "调用 Windows 系统保护…");
            string message;
            try
            {
                message = await App.Instance.Tools.CreateRestorePointInteractiveAsync(
                    delegate(string title, string text, string okText)
                    {
                        return App.Instance.ConfirmAsync(title, text, okText);
                    });
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            bool success = message.StartsWith("系统还原点已创建");
            bool cancelled = message.StartsWith("已取消");
            App.Instance.ShowToast(success ? "还原点已创建" : (cancelled ? "已取消" : "未能创建还原点"),
                message, success ? ToastKind.Success : (cancelled ? ToastKind.Info : ToastKind.Warning));
        }
    }
}
