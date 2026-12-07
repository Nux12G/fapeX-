using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Timers;
using FapeXPlus.Core;
using FapeXPlus.Models;
using Timer = System.Timers.Timer;

namespace FapeXPlus.Services
{
    public sealed class GameGuardStatus
    {
        public bool Enabled { get; set; }
        public bool AutoTrim { get; set; }
        public bool GameRunning { get; set; }
        public bool AntiCheatDetected { get; set; }
        public string GameName { get; set; }
        public string StatusText { get; set; }
        public string LastAction { get; set; }
        public double MemoryLoad { get; set; }
        public double AvailableMb { get; set; }
    }

    /// <summary>
    /// Watches a user-selected game and only trims background working sets when
    /// memory pressure is high. It never touches the game, anti-cheat or core
    /// Windows processes, and it never purges the standby list automatically.
    /// </summary>
    public sealed class GameMemoryGuard : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly Timer _timer;
        private int _tickBusy;
        private DateTime _lastTrim = DateTime.MinValue;
        private DateTime _lastNotice = DateTime.MinValue;

        public GameMemoryGuard(AppSettings settings)
        {
            _settings = settings;
            _timer = new Timer(5000);
            _timer.AutoReset = true;
            _timer.Elapsed += OnTimer;
            Status = new GameGuardStatus { GameName = "", StatusText = "未启用游戏守护" };
        }

        public GameGuardStatus Status { get; private set; }
        public event Action<GameGuardStatus> StatusChanged;
        public event Action<string> Notice;

        public void Start()
        {
            _timer.Start();
            ThreadPool.QueueUserWorkItem(delegate { Tick(); });
        }

        public void Stop()
        {
            _timer.Stop();
            Status = new GameGuardStatus
            {
                Enabled = false,
                AutoTrim = _settings.GameGuardAutoTrim,
                GameName = _settings.GameGuardProcess ?? "",
                StatusText = "游戏守护已暂停"
            };
            Publish();
        }

        public void SetGame(string processName)
        {
            _settings.GameGuardProcess = processName ?? "";
            if (App.Instance != null && App.Instance.SettingsService != null)
            {
                App.Instance.SettingsService.Save();
            }

            ThreadPool.QueueUserWorkItem(delegate { Tick(); });
        }

        public void SetAutoTrim(bool enabled)
        {
            _settings.GameGuardAutoTrim = enabled;
            if (App.Instance != null && App.Instance.SettingsService != null)
            {
                App.Instance.SettingsService.Save();
            }

            ThreadPool.QueueUserWorkItem(delegate { Tick(); });
        }

        private void OnTimer(object sender, ElapsedEventArgs e)
        {
            Tick();
        }

        private void Tick()
        {
            if (Interlocked.Exchange(ref _tickBusy, 1) == 1)
            {
                return;
            }

            try
            {
                GameGuardStatus status = new GameGuardStatus();
                status.Enabled = _settings.GameGuardEnabled;
                status.AutoTrim = _settings.GameGuardAutoTrim;
                status.GameName = _settings.GameGuardProcess ?? "";
                status.LastAction = Status != null ? Status.LastAction : "";

                if (!status.Enabled)
                {
                    status.StatusText = "游戏守护未启用";
                    SetStatus(status);
                    return;
                }

                if (!_settings.GameGuardSinglePlayerConfirmed)
                {
                    status.StatusText = "请先确认“仅限单机游戏”后再开启守护";
                    SetStatus(status);
                    return;
                }

                if (string.IsNullOrWhiteSpace(status.GameName))
                {
                    status.StatusText = "请先选择一个要守护的游戏 exe";
                    SetStatus(status);
                    return;
                }

                string wanted = NormalizeName(status.GameName);
                Process[] processes = Process.GetProcesses();

                string antiCheat = FindAntiCheatProcess(processes);
                if (!string.IsNullOrEmpty(antiCheat))
                {
                    status.AntiCheatDetected = true;
                    status.StatusText = "检测到反作弊（" + antiCheat + "），游戏守护已自动暂停 · 仅限单机游戏";
                    if (DateTime.Now - _lastNotice > TimeSpan.FromMinutes(3))
                    {
                        _lastNotice = DateTime.Now;
                        RaiseNotice("检测到反作弊进程：" + antiCheat +
                            "。游戏内存守护已暂停，请勿在竞技/反作弊游戏运行时使用。");
                    }

                    SetStatus(status);
                    DisposeAll(processes);
                    return;
                }

                Process[] gameProcesses = processes
                    .Where(p => SafeName(p).Equals(wanted, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (gameProcesses.Length == 0)
                {
                    status.StatusText = "等待游戏启动：" + status.GameName;
                    SetStatus(status);
                    DisposeAll(processes);
                    return;
                }

                status.GameRunning = true;
                NativeMethods.MEMORYSTATUSEX memory = MemoryStatus();
                status.MemoryLoad = memory.dwMemoryLoad;
                status.AvailableMb = memory.ullAvailPhys / 1024.0 / 1024.0;

                bool pressure = status.MemoryLoad >= 85 || status.AvailableMb < 1200;
                if (!pressure)
                {
                    status.StatusText = string.Format("游戏运行中 · 内存正常（可用 {0:0} MB）", status.AvailableMb);
                    SetStatus(status);
                    DisposeAll(processes);
                    return;
                }

                string detail = string.Format("游戏内存压力偏高：占用 {0:0}%，可用 {1:0} MB",
                    status.MemoryLoad, status.AvailableMb);
                if (!status.AutoTrim)
                {
                    status.StatusText = detail + " · 仅提醒";
                    if (DateTime.Now - _lastNotice > TimeSpan.FromMinutes(3))
                    {
                        _lastNotice = DateTime.Now;
                        RaiseNotice(detail + "。可在工具箱开启“高压力时整理后台工作集”。");
                    }
                }
                else if (DateTime.Now - _lastTrim < TimeSpan.FromSeconds(120))
                {
                    status.StatusText = detail + " · 等待整理冷却";
                }
                else
                {
                    TrimResult result = TrimBackground(wanted, processes);
                    _lastTrim = DateTime.Now;
                    status.LastAction = result.Message;
                    status.StatusText = detail + " · " + result.Message;
                    RaiseNotice("游戏内存守护：" + result.Message);
                }

                SetStatus(status);
                DisposeAll(processes);
            }
            catch (Exception ex)
            {
                AppLog.Warn("游戏内存守护失败: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _tickBusy, 0);
            }
        }

        private TrimResult TrimBackground(string gameName, Process[] processes)
        {
            NativeMethods.MEMORYSTATUSEX before = MemoryStatus();
            int trimmed = 0;
            int currentId;
            using (Process self = Process.GetCurrentProcess())
            {
                currentId = self.Id;
            }

            foreach (Process process in processes)
            {
                try
                {
                    if (process.Id <= 4 || process.Id == currentId)
                    {
                        continue;
                    }

                    string name = SafeName(process);
                    if (name.Equals(gameName, StringComparison.OrdinalIgnoreCase) || IsProtected(name))
                    {
                        continue;
                    }

                    long workingSet = process.WorkingSet64;
                    if (workingSet < 250L * 1024 * 1024)
                    {
                        continue;
                    }

                    if (NativeMethods.EmptyWorkingSet(process.Handle))
                    {
                        trimmed++;
                    }
                }
                catch
                {
                }

                if (trimmed >= 8)
                {
                    break;
                }
            }

            NativeMethods.MEMORYSTATUSEX after = MemoryStatus();
            double freedMb = Math.Max(0,
                (after.ullAvailPhys - before.ullAvailPhys) / 1024.0 / 1024.0);
            TrimResult result = new TrimResult();
            result.Count = trimmed;
            result.FreedMb = freedMb;
            result.Message = string.Format("已整理 {0} 个后台进程，可用内存增加约 {1:0} MB", trimmed, freedMb);
            AppLog.Info("游戏内存守护：" + result.Message + "（未触碰游戏/反作弊）");
            return result;
        }

        private static string FindAntiCheatProcess(Process[] processes)
        {
            foreach (Process process in processes)
            {
                string name = SafeName(process);
                if (IsAntiCheatProcess(name))
                {
                    return name;
                }
            }

            return null;
        }

        private static bool IsAntiCheatProcess(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string value = name.ToLowerInvariant();
            string[] markers =
            {
                "vgc", "vgk", "vgtray", "vanguard",
                "easyanticheat", "beservice", "battleye",
                "faceit", "esea",
                "tenprotect", "ace-game", "aceguard", "ace-guard", "anticheatexpert",
                "xigncode", "gameguard", "nprotect", "neac", "sguard"
            };

            foreach (string marker in markers)
            {
                if (value.Contains(marker))
                {
                    return true;
                }
            }

            return false;
        }

        private static void DisposeAll(Process[] processes)
        {
            if (processes == null)
            {
                return;
            }

            foreach (Process process in processes)
            {
                try
                {
                    process.Dispose();
                }
                catch
                {
                }
            }
        }

        private static bool IsProtected(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return true;
            }

            string value = name.ToLowerInvariant();
            string[] blocked =
            {
                "system", "idle", "registry", "memory compression", "csrss", "wininit",
                "services", "lsass", "winlogon", "smss", "dwm", "explorer", "svchost",
                "msmpeng", "nissrv", "securityhealthservice", "sgrmbroker", "audiodg",
                "vgc", "vgk", "easyanticheat", "beservice", "faceit", "esea",
                "tenprotect", "ace-game", "anticheatexpert", "fapex plus"
            };
            foreach (string item in blocked)
            {
                if (value.Contains(item))
                {
                    return true;
                }
            }

            return false;
        }

        private static string SafeName(Process process)
        {
            try
            {
                return NormalizeName(process.ProcessName);
            }
            catch
            {
                return "";
            }
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "";
            }

            name = name.Trim();
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 4);
            }

            return name;
        }

        private static NativeMethods.MEMORYSTATUSEX MemoryStatus()
        {
            NativeMethods.MEMORYSTATUSEX status = new NativeMethods.MEMORYSTATUSEX();
            status.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MEMORYSTATUSEX));
            NativeMethods.GlobalMemoryStatusEx(ref status);
            return status;
        }

        private void SetStatus(GameGuardStatus status)
        {
            Status = status;
            Publish();
        }

        private void Publish()
        {
            Action<GameGuardStatus> handler = StatusChanged;
            if (handler != null)
            {
                handler(Status);
            }
        }

        private void RaiseNotice(string message)
        {
            Action<string> handler = Notice;
            if (handler != null)
            {
                handler(message);
            }
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
        }

        private sealed class TrimResult
        {
            public int Count { get; set; }
            public double FreedMb { get; set; }
            public string Message { get; set; }
        }
    }
}
