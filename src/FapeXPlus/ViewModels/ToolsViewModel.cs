using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;

namespace FapeXPlus.ViewModels
{
    public sealed class ToolsViewModel : ObservableObject
    {
        private ProcessItem _selectedProcess;
        private bool _isBusy;
        private string _statusText;
        private string _contextMenuText;
        private string _reportText;
        private bool _contextMenuInstalled;
        private bool _gameGuardEnabled;
        private bool _gameGuardAutoTrim;
        private bool _gameGuardSinglePlayerConfirmed;
        private string _guardStatusText;
        private string _guardGameText;
        private string _nvidiaStatus;
        private string _nvidiaGamePath;
        private string _nvidiaGameLabel;
        private bool _nvidiaDetected;

        public ToolsViewModel()
        {
            Processes = new ObservableCollection<ProcessItem>();
            DnsResults = new ObservableCollection<PingResult>();
            RefreshProcessesCommand = new AsyncCommand(RefreshProcessesAsync);
            SetPriorityCommand = new AsyncCommand(SetPriorityAsync);
            CleanMemoryCommand = new AsyncCommand(CleanMemoryAsync);
            PingCommand = new AsyncCommand(PingAsync);
            RestorePointCommand = new AsyncCommand(RestorePointAsync);
            ToggleContextMenuCommand = new AsyncCommand(ToggleContextMenuAsync);
            ReportCommand = new AsyncCommand(ReportAsync);
            BatteryReportCommand = new AsyncCommand(BatteryReportAsync);
            RestoreAllCommand = new AsyncCommand(RestoreAllAsync);
            OpenToolCommand = new RelayCommand(OpenTool);
            OpenBackupFolderCommand = new RelayCommand(OpenBackupFolder);
            SetGuardGameCommand = new RelayCommand(SetGuardGame);
            ClearGuardGameCommand = new RelayCommand(ClearGuardGame);
            DetectNvidiaCommand = new AsyncCommand(DetectNvidiaAsync);
            ChooseNvidiaGameCommand = new RelayCommand(ChooseNvidiaGame);
            ApplyNvidiaCommand = new AsyncCommand(ApplyNvidiaAsync);
            OpenNvidiaPanelCommand = new RelayCommand(OpenNvidiaPanel);
            ShowNvidiaGuideCommand = new RelayCommand(ShowNvidiaGuide);
            _nvidiaStatus = "点击“检测 NVIDIA”读取显卡和 HAGS 状态。";
            _nvidiaGameLabel = "未选择游戏 exe（可选）";
            StatusText = "所有工具都只在点击后执行。";
            _contextMenuInstalled = App.Instance.Tools.IsContextMenuInstalled();
            ContextMenuText = _contextMenuInstalled ? "已安装，可移除" : "未安装";
            _gameGuardEnabled = App.Instance.SettingsService.Settings.GameGuardEnabled;
            _gameGuardAutoTrim = App.Instance.SettingsService.Settings.GameGuardAutoTrim;
            _gameGuardSinglePlayerConfirmed = App.Instance.SettingsService.Settings.GameGuardSinglePlayerConfirmed;
            _guardGameText = string.IsNullOrWhiteSpace(App.Instance.SettingsService.Settings.GameGuardProcess)
                ? "未选择守护游戏"
                : "守护游戏：" + App.Instance.SettingsService.Settings.GameGuardProcess;
            _guardStatusText = App.Instance.GameGuard.Status.StatusText;
            App.Instance.GameGuard.StatusChanged += OnGuardStatusChanged;
            App.Instance.GameGuard.Notice += OnGuardNotice;
            RefreshBackupText();
        }

        public ObservableCollection<ProcessItem> Processes { get; private set; }
        public ObservableCollection<PingResult> DnsResults { get; private set; }

        public ICommand RefreshProcessesCommand { get; private set; }
        public ICommand SetPriorityCommand { get; private set; }
        public ICommand CleanMemoryCommand { get; private set; }
        public ICommand PingCommand { get; private set; }
        public ICommand RestorePointCommand { get; private set; }
        public ICommand ToggleContextMenuCommand { get; private set; }
        public ICommand ReportCommand { get; private set; }
        public ICommand BatteryReportCommand { get; private set; }
        public ICommand RestoreAllCommand { get; private set; }
        public ICommand OpenToolCommand { get; private set; }
        public ICommand OpenBackupFolderCommand { get; private set; }
        public ICommand SetGuardGameCommand { get; private set; }
        public ICommand ClearGuardGameCommand { get; private set; }
        public ICommand DetectNvidiaCommand { get; private set; }
        public ICommand ChooseNvidiaGameCommand { get; private set; }
        public ICommand ApplyNvidiaCommand { get; private set; }
        public ICommand OpenNvidiaPanelCommand { get; private set; }
        public ICommand ShowNvidiaGuideCommand { get; private set; }

        public ProcessItem SelectedProcess
        {
            get { return _selectedProcess; }
            set { Set(ref _selectedProcess, value); }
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

        public string ContextMenuText
        {
            get { return _contextMenuText; }
            set { Set(ref _contextMenuText, value); }
        }

        public bool GameGuardSinglePlayerConfirmed
        {
            get { return _gameGuardSinglePlayerConfirmed; }
            set
            {
                if (_gameGuardSinglePlayerConfirmed == value)
                {
                    return;
                }

                _gameGuardSinglePlayerConfirmed = value;
                App.Instance.SettingsService.Settings.GameGuardSinglePlayerConfirmed = value;
                App.Instance.SettingsService.Save();
                OnPropertyChanged("GameGuardSinglePlayerConfirmed");
                if (!value && _gameGuardEnabled)
                {
                    GameGuardEnabled = false;
                }
            }
        }

        public bool GameGuardEnabled
        {
            get { return _gameGuardEnabled; }
            set
            {
                if (_gameGuardEnabled == value)
                {
                    return;
                }

                if (value && !_gameGuardSinglePlayerConfirmed)
                {
                    App.Instance.ShowToast("仅限单机游戏", "请先勾选“仅限单机游戏，我已知晓”后再开启守护。", ToastKind.Warning);
                    OnPropertyChanged("GameGuardEnabled");
                    return;
                }

                if (value && string.IsNullOrWhiteSpace(App.Instance.SettingsService.Settings.GameGuardProcess))
                {
                    App.Instance.ShowToast("还没有选择游戏", "先在左侧选中游戏进程，再点“用选中进程设为游戏”。", ToastKind.Info);
                    OnPropertyChanged("GameGuardEnabled");
                    return;
                }

                _gameGuardEnabled = value;
                App.Instance.SettingsService.Settings.GameGuardEnabled = value;
                App.Instance.SettingsService.Save();
                if (value)
                {
                    App.Instance.GameGuard.Start();
                }
                else
                {
                    App.Instance.GameGuard.Stop();
                }

                OnPropertyChanged("GameGuardEnabled");
            }
        }

        public bool GameGuardAutoTrim
        {
            get { return _gameGuardAutoTrim; }
            set
            {
                if (_gameGuardAutoTrim == value)
                {
                    return;
                }

                _gameGuardAutoTrim = value;
                App.Instance.SettingsService.Settings.GameGuardAutoTrim = value;
                App.Instance.SettingsService.Save();
                App.Instance.GameGuard.SetAutoTrim(value);
                OnPropertyChanged("GameGuardAutoTrim");
            }
        }

        public string GuardStatusText
        {
            get { return _guardStatusText; }
            private set { Set(ref _guardStatusText, value); }
        }

        public string GuardGameText
        {
            get { return _guardGameText; }
            private set { Set(ref _guardGameText, value); }
        }

        public string NvidiaStatus
        {
            get { return _nvidiaStatus; }
            private set { Set(ref _nvidiaStatus, value); }
        }

        public string NvidiaGameLabel
        {
            get { return _nvidiaGameLabel; }
            private set { Set(ref _nvidiaGameLabel, value); }
        }

        public string ReportText
        {
            get { return _reportText; }
            set { Set(ref _reportText, value); }
        }

        public string BackupCountText
        {
            get { return App.Instance.Engine.Backups.Count + " 项已备份"; }
        }

        public string BackupPath
        {
            get { return AppPaths.BackupDirectory; }
        }

        public async Task RefreshProcessesAsync()
        {
            IsBusy = true;
            try
            {
                IList<ProcessItem> list = await Task.Run(() => App.Instance.Tools.LoadProcesses());
                Processes.Clear();
                foreach (ProcessItem item in list)
                {
                    Processes.Add(item);
                }

                StatusText = "已读取 " + Processes.Count + " 个进程（按内存排序）。";
            }
            catch (Exception ex)
            {
                StatusText = "读取进程失败：" + ex.Message;
                AppLog.Error("读取进程失败", ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SetPriorityAsync(object parameter)
        {
            if (SelectedProcess == null)
            {
                App.Instance.ShowToast("请选择进程", "先在左侧列表选择一个进程。", ToastKind.Info);
                return;
            }

            string mode = Convert.ToString(parameter);
            ProcessPriorityClass priority = mode == "high" ? ProcessPriorityClass.High : ProcessPriorityClass.Normal;
            string message;
            bool ok = App.Instance.Tools.SetPriority(SelectedProcess.Id, priority, out message);
            App.Instance.ShowToast(ok ? "优先级已调整" : "调整失败", message, ok ? ToastKind.Success : ToastKind.Error);
            if (ok)
            {
                await RefreshProcessesAsync();
            }
        }

        private async Task CleanMemoryAsync()
        {
            bool confirmed = await App.Instance.ConfirmAsync("整理内存工作集",
                "会请求系统回收各进程的工作集，并尝试清空待机列表。\n\n" +
                "这不会关闭程序，也不会删除文件；正在运行的大型程序可能需要一点时间重新载入数据。", "开始整理");
            if (!confirmed) return;

            IsBusy = true;
            StatusText = "正在整理内存…";
            try
            {
                MemoryCleanResult result = await App.Instance.Tools.CleanMemoryAsync();
                StatusText = result.Message;
                App.Instance.ShowToast("内存整理完成", result.Summary, ToastKind.Success);
            }
            catch (Exception ex)
            {
                StatusText = "内存整理失败：" + ex.Message;
                App.Instance.ShowToast("内存整理失败", ex.Message, ToastKind.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PingAsync()
        {
            IsBusy = true;
            StatusText = "正在测试 DNS 延迟…";
            try
            {
                IList<PingResult> results = await App.Instance.Tools.PingHostsAsync();
                DnsResults.Clear();
                foreach (PingResult result in results)
                {
                    DnsResults.Add(result);
                }

                StatusText = "延迟测试完成；结果只代表当前网络到该 DNS 的 ICMP 延迟。";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RestorePointAsync()
        {
            IsBusy = true;
            StatusText = "正在创建系统还原点…";
            try
            {
                string message = await App.Instance.Tools.CreateRestorePointInteractiveAsync(
                    delegate(string title, string text, string okText)
                    {
                        return App.Instance.ConfirmAsync(title, text, okText);
                    });
                StatusText = message;
                bool success = message.StartsWith("系统还原点已创建");
                bool cancelled = message.StartsWith("已取消");
                App.Instance.ShowToast(success ? "还原点已创建" : (cancelled ? "已取消" : "未能创建还原点"),
                    message, success ? ToastKind.Success : (cancelled ? ToastKind.Info : ToastKind.Warning));
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ToggleContextMenuAsync()
        {
            if (!_contextMenuInstalled)
            {
                bool accepted = await App.Instance.ConfirmAsync("安装右键工具",
                    "会为文件和文件夹添加“以管理员身份运行”“取得所有权”“FapeX 内存整理”三个右键菜单。\n\n" +
                    "“取得所有权”会递归修改目标文件/文件夹的 ACL，仅在你明确需要接管某个文件时使用。",
                    "安装右键菜单");
                if (!accepted)
                {
                    return;
                }
            }

            IsBusy = true;
            try
            {
                string message = _contextMenuInstalled
                    ? App.Instance.Tools.RemoveContextMenus()
                    : App.Instance.Tools.AddContextMenus();
                _contextMenuInstalled = App.Instance.Tools.IsContextMenuInstalled();
                ContextMenuText = _contextMenuInstalled ? "已安装，可移除" : "未安装";
                StatusText = message;
                App.Instance.ShowToast("右键菜单", message, ToastKind.Info);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ReportAsync()
        {
            IsBusy = true;
            try
            {
                SystemSnapshot snapshot = App.Instance.ViewModel != null
                    ? App.Instance.ViewModel.Snapshot
                    : await App.Instance.SystemInfo.CaptureAsync(0);
                string path = await Task.Run(() => App.Instance.Tools.GenerateSystemReport(snapshot));
                if (string.IsNullOrEmpty(path))
                {
                    StatusText = "系统报告生成失败。";
                    return;
                }

                ReportText = path;
                StatusText = "系统报告已生成。";
                App.Instance.Tools.OpenPath(path);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task BatteryReportAsync()
        {
            IsBusy = true;
            try
            {
                string path = await Task.Run(() => App.Instance.Tools.GenerateBatteryReport());
                if (string.IsNullOrEmpty(path))
                {
                    StatusText = "电池报告生成失败，台式机可能没有电池。";
                    App.Instance.ShowToast("未生成电池报告", "没有检测到电池，或 powercfg 不可用。", ToastKind.Warning);
                    return;
                }

                ReportText = path;
                StatusText = "电池报告已生成。";
                App.Instance.Tools.OpenPath(path);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RestoreAllAsync()
        {
            if (App.Instance.Engine.Backups.Count == 0)
            {
                App.Instance.ShowToast("没有备份", "当前没有通过 FapeX 应用的更改。", ToastKind.Info);
                return;
            }

            bool confirmed = await App.Instance.ConfirmAsync("恢复全部优化",
                "将按时间顺序恢复全部 " + App.Instance.Engine.Backups.Count + " 项备份，并删除备份记录。\n\n" +
                "如果某项设置已被其他软件改动，这里也会覆盖回 FapeX 记录的状态。",
                "恢复全部");
            if (!confirmed) return;

            App.Instance.Ui.BeginBusy("正在恢复全部更改", "读取备份…");
            BatchResult result;
            try
            {
                Progress<BatchProgress> progress = new Progress<BatchProgress>(delegate(BatchProgress p)
                {
                    double percent = p.Total <= 0 ? 0 : p.Index * 100.0 / p.Total;
                    App.Instance.Ui.UpdateBusy("正在恢复：" + p.Message, percent);
                });
                result = await App.Instance.Engine.RestoreAllAsync(progress);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
            }

            RefreshBackupText();
            OnPropertyChanged("BackupCountText");
            App.Instance.ShowToast(result.Failed == 0 ? "恢复完成" : "部分恢复失败",
                string.Format("{0} 项恢复成功，{1} 项失败。", result.Succeeded, result.Failed),
                result.Failed == 0 ? ToastKind.Success : ToastKind.Warning);
            StatusText = "全部恢复完成。";
        }

        private void SetGuardGame()
        {
            if (SelectedProcess == null)
            {
                App.Instance.ShowToast("请选择游戏进程", "先在上面的进程列表选中游戏，再点这个按钮。", ToastKind.Info);
                return;
            }

            App.Instance.GameGuard.SetGame(SelectedProcess.Name);
            GuardGameText = "守护游戏：" + SelectedProcess.Name;
            App.Instance.ShowToast("已选择守护游戏",
                SelectedProcess.Name + "。打开“游戏内存守护”开关后才会开始监控。", ToastKind.Info);
        }

        private void ClearGuardGame()
        {
            App.Instance.GameGuard.SetGame("");
            GuardGameText = "未选择守护游戏";
            if (_gameGuardEnabled)
            {
                GameGuardEnabled = false;
            }
        }

        private void OnGuardStatusChanged(GameGuardStatus status)
        {
            if (status == null)
            {
                return;
            }

            if (!Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(delegate { OnGuardStatusChanged(status); }));
                return;
            }

            GuardStatusText = status.StatusText;
            if (!string.IsNullOrWhiteSpace(status.GameName))
            {
                GuardGameText = "守护游戏：" + status.GameName;
            }
        }

        private void OnGuardNotice(string message)
        {
            App.Instance.ShowToast("游戏内存守护", message, ToastKind.Warning);
        }

        private async Task DetectNvidiaAsync()
        {
            IsBusy = true;
            NvidiaStatus = "正在读取 NVIDIA 显卡信息…";
            try
            {
                NvidiaInfo info = await Task.Run(() => App.Instance.Nvidia.Detect());
                _nvidiaDetected = info.Detected;
                NvidiaStatus = info.Detected
                    ? string.Format("{0} · 驱动 {1} · HAGS {2}", info.GpuName, info.DriverVersion,
                        info.HagsEnabled ? "已开启" : "未开启")
                    : info.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ChooseNvidiaGame()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "选择游戏 exe";
            dialog.Filter = "程序 (*.exe)|*.exe";
            dialog.CheckFileExists = true;
            if (dialog.ShowDialog() == true)
            {
                _nvidiaGamePath = dialog.FileName;
                NvidiaGameLabel = "已选择：" + System.IO.Path.GetFileName(dialog.FileName);
            }
        }

        private void OpenNvidiaPanel()
        {
            string message = App.Instance.Nvidia.OpenControlPanel();
            App.Instance.ShowToast("NVIDIA 控制面板", message, ToastKind.Info);
        }

        private void ShowNvidiaGuide()
        {
            MainWindow window = App.Instance.MainWindow as MainWindow;
            if (window != null)
            {
                window.ShowNvidiaGuide();
            }
        }

        private async Task ApplyNvidiaAsync()
        {
            if (!_nvidiaDetected)
            {
                await DetectNvidiaAsync();
                if (!_nvidiaDetected)
                {
                    App.Instance.ShowToast("没有检测到 N 卡", NvidiaStatus, ToastKind.Warning);
                    return;
                }
            }

            bool confirmed = await App.Instance.ConfirmAsync("NVIDIA Windows 侧优化",
                "将应用：Windows 游戏模式、关闭 Game DVR、HAGS（硬件加速 GPU 计划）" +
                (string.IsNullOrWhiteSpace(_nvidiaGamePath) ? "。" : "，并为选中的游戏设置高性能 GPU 偏好。") +
                "\n\nHAGS 需要重启后生效，部分显卡/驱动可能出现闪烁、黑屏或掉帧；异常时可在游戏与图形页撤销。\n\n" +
                "本功能不超频、不改电压、不修改 NVIDIA 控制面板的驱动配置。",
                "开始优化");
            if (!confirmed)
            {
                return;
            }

            IsBusy = true;
            App.Instance.Ui.BeginBusy("正在应用 NVIDIA 优化", "备份并应用 Windows 侧设置…");
            NvidiaApplyResult result;
            try
            {
                result = await App.Instance.Nvidia.ApplyAsync(_nvidiaGamePath);
            }
            finally
            {
                App.Instance.Ui.EndBusy();
                IsBusy = false;
            }

            await DetectNvidiaAsync();
            string details = result.Details.Count > 0 ? string.Join("；", result.Details.ToArray()) : result.Message;
            App.Instance.ShowToast(result.Success ? "N 卡优化完成" : "N 卡优化未完成",
                result.Message + "\n" + details,
                result.Success ? (result.RequiresRestart ? ToastKind.Warning : ToastKind.Success) : ToastKind.Warning);
        }

        private void OpenTool(object parameter)
        {
            App.Instance.Tools.OpenWindowsTool(Convert.ToString(parameter));
        }

        private void OpenBackupFolder()
        {
            App.Instance.Tools.OpenPath(AppPaths.BackupDirectory);
        }

        private void RefreshBackupText()
        {
            OnPropertyChanged("BackupCountText");
        }
    }
}
