using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class SystemInfoService
    {
        private readonly object _cpuGate = new object();
        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private bool _hasCpuSample;

        public SystemSnapshot Capture(int startupCount)
        {
            SystemSnapshot snapshot = new SystemSnapshot();
            snapshot.ComputerName = Environment.MachineName;
            snapshot.UserName = Environment.UserName;
            snapshot.IsAdmin = RegistryService.IsAdministrator();
            snapshot.CpuName = ReadCpuName();
            snapshot.GpuName = ReadGpuName();
            snapshot.Motherboard = ReadMotherboard();
            string osBuild;
            int windowsBuild;
            snapshot.OsName = ReadOsName(out osBuild, out windowsBuild);
            snapshot.OsBuild = osBuild;
            snapshot.WindowsBuild = windowsBuild;
            snapshot.CpuUsage = ReadCpuUsage();
            ReadMemory(snapshot);
            ReadDisk(snapshot);
            snapshot.Uptime = FormatUptime();
            snapshot.ProcessCount = ReadProcessCount();
            snapshot.StartupCount = startupCount;
            snapshot.HealthScore = CalculateHealth(snapshot);
            snapshot.HealthLabel = HealthLabel(snapshot.HealthScore);
            return snapshot;
        }

        public Task<SystemSnapshot> CaptureAsync(int startupCount)
        {
            return Task.Run(() => Capture(startupCount));
        }

        private string ReadCpuName()
        {
            try
            {
                object value = Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0",
                    "ProcessorNameString", null);
                if (value != null)
                {
                    return Convert.ToString(value).Trim();
                }
            }
            catch
            {
            }

            return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "未知处理器";
        }

        private string ReadGpuName()
        {
            List<string> names = new List<string>();
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey classKey = baseKey.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (classKey != null)
                    {
                        foreach (string sub in classKey.GetSubKeyNames())
                        {
                            if (!sub.All(char.IsDigit))
                            {
                                continue;
                            }

                            using (RegistryKey key = classKey.OpenSubKey(sub))
                            {
                                if (key == null)
                                {
                                    continue;
                                }

                                object desc = key.GetValue("DriverDesc");
                                if (desc != null)
                                {
                                    string text = Convert.ToString(desc).Trim();
                                    if (!string.IsNullOrWhiteSpace(text) && !names.Contains(text))
                                    {
                                        names.Add(text);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            if (names.Count == 0)
            {
                return "未识别显卡";
            }

            return string.Join(" / ", names.Take(2).ToArray());
        }

        private string ReadMotherboard()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
                {
                    if (key != null)
                    {
                        string maker = Convert.ToString(key.GetValue("BaseBoardManufacturer", ""));
                        string product = Convert.ToString(key.GetValue("BaseBoardProduct", ""));
                        string result = (maker + " " + product).Trim();
                        if (!string.IsNullOrWhiteSpace(result))
                        {
                            return result;
                        }
                    }
                }
            }
            catch
            {
            }

            return "未识别主板";
        }

        private string ReadOsName(out string build, out int buildNumber)
        {
            build = "";
            buildNumber = 0;
            string name = "Windows";
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        name = Convert.ToString(key.GetValue("ProductName", "Windows"));
                        string currentBuild = Convert.ToString(key.GetValue("CurrentBuildNumber", ""));
                        object ubr = key.GetValue("UBR");
                        build = currentBuild + (ubr == null ? "" : "." + ubr);
                        int parsed;
                        if (int.TryParse(currentBuild, out parsed))
                        {
                            buildNumber = parsed;
                        }

                        if (buildNumber >= 22000)
                        {
                            name = name.Replace("Windows 10", "Windows 11");
                        }
                    }
                }
            }
            catch
            {
            }

            return name;
        }

        private double ReadCpuUsage()
        {
            NativeMethods.FILETIME idle;
            NativeMethods.FILETIME kernel;
            NativeMethods.FILETIME user;
            if (!NativeMethods.GetSystemTimes(out idle, out kernel, out user))
            {
                return 0;
            }

            ulong idleValue = ToUlong(idle);
            ulong kernelValue = ToUlong(kernel);
            ulong userValue = ToUlong(user);

            lock (_cpuGate)
            {
                if (!_hasCpuSample)
                {
                    _prevIdle = idleValue;
                    _prevKernel = kernelValue;
                    _prevUser = userValue;
                    _hasCpuSample = true;
                    return 0;
                }

                ulong idleDelta = idleValue - _prevIdle;
                ulong kernelDelta = kernelValue - _prevKernel;
                ulong userDelta = userValue - _prevUser;
                _prevIdle = idleValue;
                _prevKernel = kernelValue;
                _prevUser = userValue;

                ulong total = kernelDelta + userDelta;
                if (total == 0)
                {
                    return 0;
                }

                double busy = (double)(total - idleDelta);
                double usage = busy * 100.0 / total;
                if (usage < 0) usage = 0;
                if (usage > 100) usage = 100;
                return usage;
            }
        }

        private static ulong ToUlong(NativeMethods.FILETIME time)
        {
            return ((ulong)time.High << 32) | time.Low;
        }

        private void ReadMemory(SystemSnapshot snapshot)
        {
            NativeMethods.MEMORYSTATUSEX status = new NativeMethods.MEMORYSTATUSEX();
            status.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MEMORYSTATUSEX));
            if (NativeMethods.GlobalMemoryStatusEx(ref status))
            {
                double total = status.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                double available = status.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                snapshot.MemoryTotalGb = total;
                snapshot.MemoryUsedGb = Math.Max(0, total - available);
                snapshot.MemoryUsedPercent = total <= 0 ? 0 : snapshot.MemoryUsedGb / total * 100.0;
            }
        }

        private void ReadDisk(SystemSnapshot snapshot)
        {
            try
            {
                string root = Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo drive = new DriveInfo(root);
                double total = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
                double free = drive.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
                snapshot.DiskTotalGb = total;
                snapshot.DiskFreeGb = free;
                snapshot.DiskUsedPercent = total <= 0 ? 0 : (total - free) / total * 100.0;
            }
            catch
            {
                snapshot.DiskTotalGb = 0;
                snapshot.DiskFreeGb = 0;
                snapshot.DiskUsedPercent = 0;
            }
        }

        private int ReadProcessCount()
        {
            try
            {
                return Process.GetProcesses().Length;
            }
            catch
            {
                return 0;
            }
        }

        private string FormatUptime()
        {
            try
            {
                TimeSpan span = TimeSpan.FromMilliseconds(NativeMethods.GetTickCount64());
                if (span.TotalDays >= 1)
                {
                    return string.Format("{0} 天 {1} 小时", (int)span.TotalDays, span.Hours);
                }

                return string.Format("{0} 小时 {1} 分", span.Hours, span.Minutes);
            }
            catch
            {
                return "—";
            }
        }

        private int CalculateHealth(SystemSnapshot snapshot)
        {
            int score = 97;
            if (snapshot.MemoryUsedPercent > 80) score -= 16;
            else if (snapshot.MemoryUsedPercent > 65) score -= 7;
            if (snapshot.DiskFreeGb > 0 && snapshot.DiskUsedPercent > 92) score -= 14;
            else if (snapshot.DiskFreeGb > 0 && snapshot.DiskUsedPercent > 85) score -= 7;
            if (snapshot.StartupCount > 18) score -= 8;
            else if (snapshot.StartupCount > 10) score -= 4;
            if (snapshot.ProcessCount > 260) score -= 5;
            if (!snapshot.IsAdmin) score -= 0;
            if (score < 55) score = 55;
            if (score > 99) score = 99;
            return score;
        }

        private static string HealthLabel(int score)
        {
            if (score >= 90) return "状态优秀";
            if (score >= 78) return "状态良好";
            if (score >= 65) return "还有空间";
            return "建议优化";
        }
    }
}
