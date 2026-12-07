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
    public sealed class OneClickViewModel : ObservableObject
    {
        private readonly MainViewModel _main;
        private bool _isApplying;
        private string _statusText;

        public OneClickViewModel(MainViewModel main)
        {
            _main = main;
            Profiles = new ObservableCollection<OptimizationProfile>();
            ApplyProfileCommand = new AsyncCommand(ApplyProfileAsync);
            BuildProfiles();
            StatusText = "选择一套方案，FapeX 会逐项备份后应用。";
        }

        public ObservableCollection<OptimizationProfile> Profiles { get; private set; }
        public ICommand ApplyProfileCommand { get; private set; }

        public bool IsApplying
        {
            get { return _isApplying; }
            set { Set(ref _isApplying, value); }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { Set(ref _statusText, value); }
        }

        private void BuildProfiles()
        {
            OptimizationProfile daily = new OptimizationProfile();
            daily.Key = "daily";
            daily.Name = "日常轻量";
            daily.Tagline = "不折腾，开机与操作更跟手";
            daily.Description = "只处理菜单延迟、启动排队、游戏录制和鼠标加速等低风险项目，适合办公与日常使用。";
            daily.Glyph = "\uE7C4";
            daily.Badge = "推荐 · 低风险";
            daily.RiskNote = "任何改动都可单项撤销。";
            daily.Gradient = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#1D4ED8"),
                (Color)ColorConverter.ConvertFromString("#0F172A"), 45);
            daily.TweakIds = new List<string>
            {
                "sys.menu-delay", "sys.startup-delay", "game.mode", "game.dvr",
                "mouse.acceleration", "mouse.sensitivity", "mouse.trails",
                "privacy.advertising-id", "privacy.tips"
            };
            Profiles.Add(daily);

            OptimizationProfile gaming = new OptimizationProfile();
            gaming.Key = "gaming";
            gaming.Name = "电竞竞技";
            gaming.Tagline = "更稳定的帧时间与输入";
            gaming.Description = "在日常项基础上增加游戏线程优先级、鼠标悬停与遥测限制，适合 FPS / MOBA 玩家。";
            gaming.Glyph = "\uE7FC";
            gaming.Badge = "玩家推荐";
            gaming.RiskNote = "含 2 项进阶设置，应用前会再次确认。";
            gaming.Gradient = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#6D28D9"),
                (Color)ColorConverter.ConvertFromString("#11152C"), 45);
            gaming.TweakIds = new List<string>
            {
                "sys.menu-delay", "sys.startup-delay", "sys.priority-separation",
                "game.mode", "game.dvr", "game.mmcss", "game.network-throttling",
                "mouse.acceleration", "mouse.sensitivity", "mouse.trails",
                "mouse.snap", "mouse.hover-time",
                "privacy.advertising-id", "privacy.tips", "privacy.feedback"
            };
            Profiles.Add(gaming);

            OptimizationProfile extreme = new OptimizationProfile();
            extreme.Key = "extreme";
            extreme.Name = "极致性能";
            extreme.Tagline = "插电台式机的性能取向";
            extreme.Description = "额外启用高性能电源、USB 防休眠、核心停泊关闭与 HAGS。发热和功耗会上升，笔记本慎用。";
            extreme.Glyph = "\uE945";
            extreme.Badge = "进阶 · 高功耗";
            extreme.RiskNote = "含实验性/高功耗项目，默认需要逐项确认。";
            extreme.Gradient = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#B45309"),
                (Color)ColorConverter.ConvertFromString("#1C1020"), 45);
            extreme.TweakIds = new List<string>
            {
                "sys.menu-delay", "sys.startup-delay", "sys.priority-separation",
                "sys.background-apps", "game.mode", "game.dvr", "game.mmcss",
                "game.hags", "game.network-throttling",
                "mouse.acceleration", "mouse.sensitivity", "mouse.trails",
                "mouse.snap", "mouse.hover-time",
                "privacy.telemetry", "privacy.advertising-id", "privacy.tips",
                "power.high-performance", "power.usb-suspend", "power.core-parking"
            };
            Profiles.Add(extreme);

            OptimizationProfile quiet = new OptimizationProfile();
            quiet.Key = "quiet";
            quiet.Name = "安静办公";
            quiet.Tagline = "少打扰、少后台、少发热";
            quiet.Description = "关闭推荐卡片、后台应用、小组件与广告 ID，适合专注工作和远程会议。";
            quiet.Glyph = "\uE821";
            quiet.Badge = "办公推荐";
            quiet.RiskNote = "不会关闭安全中心、防火墙或 Windows 更新。";
            quiet.Gradient = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#0F766E"),
                (Color)ColorConverter.ConvertFromString("#0B1724"), 45);
            quiet.TweakIds = new List<string>
            {
                "sys.menu-delay", "sys.startup-delay", "sys.background-apps",
                "sys.widgets", "sys.copilot", "mouse.acceleration",
                "privacy.advertising-id", "privacy.tips", "privacy.feedback",
                "privacy.recent-docs"
            };
            Profiles.Add(quiet);
        }

        private async Task ApplyProfileAsync(object parameter)
        {
            OptimizationProfile profile = parameter as OptimizationProfile;
            if (profile == null || IsApplying)
            {
                return;
            }

            IList<Tweak> tweaks = App.Instance.Catalog.ForIds(profile.TweakIds)
                .Where(x => x.Risk != TweakRisk.Experimental || App.Instance.SettingsService.Settings.ExpertMode)
                .ToList();

            List<Tweak> risky = tweaks
                .Where(x => x.Risk != TweakRisk.Safe && x.HasConsequence)
                .ToList();
            string riskText = "";
            if (risky.Count > 0)
            {
                string names = string.Join("、", risky.Take(5).Select(x => x.Name).ToArray());
                if (risky.Count > 5) names += " 等";
                riskText = "\n\n其中有 " + risky.Count + " 项带明确副作用：" + names +
                           "。请先查看对应页面的“可能后果”。";
            }

            bool confirmed = await App.Instance.ConfirmAsync("应用「" + profile.Name + "」",
                "将应用 " + tweaks.Count + " 项优化。\n\n" + profile.Description + riskText +
                "\n\n每项都会先备份原始状态；如果系统出现异常，可在工具箱中一键恢复。",
                "开始优化");
            if (!confirmed)
            {
                return;
            }

            IsApplying = true;
            StatusText = "正在备份并应用…";
            App.Instance.Ui.BeginBusy("正在应用「" + profile.Name + "」", "创建逐项回滚快照…");
            BatchResult result;
            try
            {
                Progress<BatchProgress> progress = new Progress<BatchProgress>(delegate(BatchProgress p)
                {
                    double percent = p.Total <= 0 ? 0 : p.Index * 100.0 / p.Total;
                    App.Instance.Ui.UpdateBusy("正在处理：" + p.Message, percent);
                    StatusText = string.Format("正在处理 {0}/{1}：{2}", p.Index, p.Total, p.Message);
                });
                result = await App.Instance.Engine.ApplyManyAsync(tweaks, progress);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
                IsApplying = false;
            }

            await _main.RefreshAsync();
            if (result.Failed == 0)
            {
                StatusText = string.Format("完成：{0} 项已应用，{1} 项原本已是目标状态。", result.Succeeded, result.Skipped);
                App.Instance.ShowToast("方案已应用", profile.Name + " · " + result.Succeeded + " 项生效", ToastKind.Success);
            }
            else
            {
                StatusText = string.Format("完成：{0} 成功，{1} 失败。", result.Succeeded, result.Failed);
                App.Instance.ShowToast("部分项目未应用",
                    result.Errors.Count > 0 ? result.Errors[0] : "请查看日志",
                    ToastKind.Warning);
            }
        }
    }
}
