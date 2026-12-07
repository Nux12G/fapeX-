using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using FapeXPlus.Core;
using FapeXPlus.Models;
using Microsoft.Win32;

namespace FapeXPlus.Services
{
    public sealed class ToolService
    {
        public IList<ProcessItem> LoadProcesses()
        {
            List<ProcessItem> list = new List<ProcessItem>();
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    ProcessItem item = new ProcessItem();
                    item.Id = process.Id;
                    item.Name = process.ProcessName;
                    item.MemoryMb = process.WorkingSet64 / 1024.0 / 1024.0;
                    item.Title = SafeTitle(process);
                    item.PriorityLabel = SafePriority(process);
                    list.Add(item);
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }

            return list.OrderByDescending(x => x.MemoryMb).Take(120).ToList();
        }

        private static string SafeTitle(Process process)
        {
            try
            {
                return process.MainWindowTitle ?? "";
            }
            catch
            {
                return "";
            }
        }

        private static string SafePriority(Process process)
        {
            try
            {
                return process.PriorityClass.ToString();
            }
            catch
            {
                return "—";
            }
        }

        public bool SetPriority(int pid, ProcessPriorityClass priority, out string message)
        {
            try
            {
                using (Process process = Process.GetProcessById(pid))
                {
                    process.PriorityClass = priority;
                    message = "已将 " + process.ProcessName + " 设为 " + priority;
                    AppLog.Info(message);
                    return true;
                }
            }
            catch (Exception ex)
            {
                message = "无法修改优先级：" + ex.Message;
                return false;
            }
        }

        public Task<MemoryCleanResult> CleanMemoryAsync()
        {
            return Task.Run(delegate
            {
                MemoryCleanResult result = new MemoryCleanResult();
                NativeMethods.MEMORYSTATUSEX before = MemoryStatus();
                result.BeforePercent = MemoryPercent(before);
                int processed = 0;
                foreach (Process process in Process.GetProcesses())
                {
                    try
                    {
                        if (process.Id <= 4)
                        {
                            continue;
                        }

                        NativeMethods.EmptyWorkingSet(process.Handle);
                        processed++;
                    }
                    catch
                    {
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }

                try
                {
                    int command = NativeMethods.MemoryPurgeStandbyList;
                    NativeMethods.NtSetSystemInformation(NativeMethods.SystemMemoryListInformation, ref command, sizeof(int));
                }
                catch (Exception ex)
                {
                    AppLog.Warn("清空待机列表失败: " + ex.Message);
                }

                System.Threading.Thread.Sleep(500);
                NativeMethods.MEMORYSTATUSEX after = MemoryStatus();
                result.AfterPercent = MemoryPercent(after);
                result.FreedMb = Math.Max(0, (before.ullAvailPhys - after.ullAvailPhys) / 1024.0 / 1024.0 * -1);
                if (result.FreedMb <= 0)
                {
                    result.FreedMb = Math.Max(0, (after.ullAvailPhys - before.ullAvailPhys) / 1024.0 / 1024.0);
                }

                result.Success = processed > 0;
                result.Message = result.Success
                    ? string.Format("已整理 {0} 个进程的工作集。{1}", processed, result.Summary)
                    : "没有可清理的进程。";
                AppLog.Info("内存清理: " + result.Message);
                return result;
            });
        }

        private static NativeMethods.MEMORYSTATUSEX MemoryStatus()
        {
            NativeMethods.MEMORYSTATUSEX status = new NativeMethods.MEMORYSTATUSEX();
            status.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MEMORYSTATUSEX));
            NativeMethods.GlobalMemoryStatusEx(ref status);
            return status;
        }

        private static double MemoryPercent(NativeMethods.MEMORYSTATUSEX status)
        {
            if (status.ullTotalPhys == 0) return 0;
            return (status.ullTotalPhys - status.ullAvailPhys) * 100.0 / status.ullTotalPhys;
        }

        public Task<IList<PingResult>> PingHostsAsync()
        {
            return Task.Run(delegate
            {
                List<PingResult> results = new List<PingResult>();
                AddPing(results, "223.5.5.5", "阿里 DNS");
                AddPing(results, "119.29.29.29", "腾讯 DNS");
                AddPing(results, "1.1.1.1", "Cloudflare");
                AddPing(results, "8.8.8.8", "Google DNS");
                return (IList<PingResult>)results;
            });
        }

        private static void AddPing(List<PingResult> list, string host, string label)
        {
            PingResult result = new PingResult();
            result.Host = host;
            result.Label = label;
            try
            {
                using (Ping ping = new Ping())
                {
                    int success = 0;
                    long total = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        PingReply reply = ping.Send(host, 900);
                        if (reply != null && reply.Status == IPStatus.Success)
                        {
                            success++;
                            total += reply.RoundtripTime;
                        }
                    }

                    result.Success = success > 0;
                    result.AverageMs = success > 0 ? (double)total / success : 0;
                    result.LossPercent = (3 - success) * 100 / 3;
                }
            }
            catch
            {
                result.Success = false;
                result.LossPercent = 100;
            }

            list.Add(result);
        }

        public Task<string> CreateRestorePointAsync()
        {
            return Task.Run(delegate
            {
                string script =
                    "$ProgressPreference='SilentlyContinue'; $ErrorActionPreference='Stop'; " +
                    "try { Checkpoint-Computer -Description 'FapeX PLUS 手动还原点' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop; " +
                    "[Console]::Out.WriteLine('CHECKPOINT_OK') } " +
                    "catch { [Console]::Out.WriteLine('CHECKPOINT_FAIL:' + $_.Exception.Message) }";
                CommandResult result = CommandRunner.RunPowerShell(script, 180000);
                string message = ExtractPowerShellMessage(result, "CHECKPOINT");
                if (message.StartsWith("CHECKPOINT_OK", StringComparison.OrdinalIgnoreCase))
                {
                    AppLog.Info("系统还原点创建成功");
                    return "系统还原点已创建。";
                }

                string detail = message.StartsWith("CHECKPOINT_FAIL:", StringComparison.OrdinalIgnoreCase)
                    ? message.Substring("CHECKPOINT_FAIL:".Length).Trim()
                    : message;

                if (IsProtectionDisabled(detail))
                {
                    AppLog.Warn("系统保护未启用或系统还原服务未启动: " + CommandRunner.Truncate(detail, 300));
                    return "NEED_PROTECTION:系统保护未启用或系统还原服务被禁用（错误 1058），因此 Windows 无法创建还原点。";
                }

                if (detail.IndexOf("频率", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    detail.IndexOf("frequency", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    detail.IndexOf("1440", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "还原点创建失败：Windows 默认 24 小时内只允许创建一次还原点，请稍后再试。";
                }

                AppLog.Warn("创建还原点失败: " + CommandRunner.Truncate(detail, 500));
                return "还原点创建失败：" + CommandRunner.Truncate(detail, 260);
            });
        }

        public async Task<string> CreateRestorePointInteractiveAsync(Func<string, string, string, Task<bool>> confirm)
        {
            string first = await CreateRestorePointAsync();
            if (!first.StartsWith("NEED_PROTECTION:", StringComparison.OrdinalIgnoreCase))
            {
                return first;
            }

            bool accepted = true;
            if (confirm != null)
            {
                accepted = await confirm("系统保护未启用",
                    "Windows 返回错误 1058：系统保护未启用或系统还原相关服务被禁用，所以无法创建还原点。\n\n" +
                    "是否启用 C: 盘的系统保护并重试？这会为系统还原分配少量磁盘空间（最多约 5 GB），可随时在系统属性中关闭。",
                    "启用系统保护并重试");
            }

            if (!accepted)
            {
                return "已取消。你可以打开“控制面板 → 系统 → 系统保护”手动启用 C: 盘保护后再试。";
            }

            string enableResult = await EnableSystemProtectionAsync();
            if (!enableResult.StartsWith("保护已启用", StringComparison.Ordinal))
            {
                return enableResult;
            }

            string second = await CreateRestorePointAsync();
            if (second.StartsWith("NEED_PROTECTION:", StringComparison.OrdinalIgnoreCase))
            {
                return "系统保护已尝试启用，但 Windows 仍拒绝创建还原点。可能是组策略关闭了系统还原，或系统保护尚未完成初始化；请重启后再试。";
            }

            return second;
        }

        public Task<string> EnableSystemProtectionAsync()
        {
            return Task.Run(delegate
            {
                string script =
                    "$ProgressPreference='SilentlyContinue'; $ErrorActionPreference='Stop'; " +
                    "try { Enable-ComputerRestore -Drive ($env:SystemDrive + '\\') -ErrorAction Stop; " +
                    "Start-Service -Name SDRSVC -ErrorAction SilentlyContinue; " +
                    "[Console]::Out.WriteLine('ENABLE_OK') } " +
                    "catch { [Console]::Out.WriteLine('ENABLE_FAIL:' + $_.Exception.Message) }";
                CommandResult result = CommandRunner.RunPowerShell(script, 180000);
                string message = ExtractPowerShellMessage(result, "ENABLE");
                if (message.StartsWith("ENABLE_OK", StringComparison.OrdinalIgnoreCase))
                {
                    AppLog.Info("已启用 C: 盘系统保护");
                    return "保护已启用，正在重试创建还原点…";
                }

                string detail = message.StartsWith("ENABLE_FAIL:", StringComparison.OrdinalIgnoreCase)
                    ? message.Substring("ENABLE_FAIL:".Length).Trim()
                    : message;
                AppLog.Warn("启用系统保护失败: " + detail);
                return "启用系统保护失败：" + CommandRunner.Truncate(detail, 260);
            });
        }

        private static string ExtractPowerShellMessage(CommandResult result, string prefix)
        {
            string output = result.Output ?? "";
            string[] lines = output.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string line = lines[i].Trim();
                if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("NEED_PROTECTION", StringComparison.OrdinalIgnoreCase))
                {
                    return line;
                }
            }

            string error = result.Error ?? "";
            int clixml = error.IndexOf("#< CLIXML", StringComparison.OrdinalIgnoreCase);
            if (clixml >= 0)
            {
                error = error.Substring(0, clixml);
            }

            error = System.Text.RegularExpressions.Regex.Replace(error, "<[^>]+>", " ");
            error = error.Trim();
            if (error.Length > 0)
            {
                return error;
            }

            return CommandRunner.Truncate(output.Trim(), 500);
        }

        private static bool IsProtectionDisabled(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            return message.IndexOf("1058", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("禁用了该服务", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("无法启动该服务", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("service is disabled", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("service cannot be started", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public string GenerateSystemReport(SystemSnapshot snapshot)
        {
            try
            {
                AppPaths.EnsureCreated();
                string path = Path.Combine(AppPaths.ReportDirectory,
                    "FapeX系统报告_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("FapeX PLUS 系统报告");
                builder.AppendLine("生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                builder.AppendLine(new string('-', 48));
                builder.AppendLine("计算机: " + snapshot.ComputerName);
                builder.AppendLine("用户: " + snapshot.UserName);
                builder.AppendLine("系统: " + snapshot.OsName + " (" + snapshot.OsBuild + ")");
                builder.AppendLine("处理器: " + snapshot.CpuName);
                builder.AppendLine("显卡: " + snapshot.GpuName);
                builder.AppendLine("主板: " + snapshot.Motherboard);
                builder.AppendLine("内存: " + snapshot.MemoryText);
                builder.AppendLine("系统盘: " + snapshot.DiskText);
                builder.AppendLine("运行时间: " + snapshot.Uptime);
                builder.AppendLine("进程数: " + snapshot.ProcessCount);
                builder.AppendLine("启动项: " + snapshot.StartupCount);
                builder.AppendLine("管理员: " + (snapshot.IsAdmin ? "是" : "否"));
                builder.AppendLine("健康分: " + snapshot.HealthScore);
                builder.AppendLine(new string('-', 48));
                builder.AppendLine("已备份的优化项: " + (App.Instance != null ? App.Instance.Engine.Backups.Count : 0));
                builder.AppendLine("说明: 本报告只包含系统配置摘要，不包含个人文件内容。");
                File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
                return path;
            }
            catch (Exception ex)
            {
                AppLog.Error("生成系统报告失败", ex);
                return null;
            }
        }

        public string GenerateBatteryReport()
        {
            try
            {
                AppPaths.EnsureCreated();
                string path = Path.Combine(AppPaths.ReportDirectory,
                    "电池报告_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
                CommandResult result = CommandRunner.RunCmd("powercfg /batteryreport /output \"" + path + "\"", 60000);
                if (result.ExitCode == 0 && File.Exists(path))
                {
                    return path;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("生成电池报告失败", ex);
            }

            return null;
        }

        public void OpenPath(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppLog.Warn("打开路径失败: " + path + " / " + ex.Message);
            }
        }

        public void OpenWindowsTool(string key)
        {
            string target;
            switch (key)
            {
                case "taskmgr":
                    target = "taskmgr.exe";
                    break;
                case "services":
                    target = "services.msc";
                    break;
                case "device":
                    target = "devmgmt.msc";
                    break;
                case "power":
                    target = "powercfg.cpl";
                    break;
                case "system":
                    target = "msinfo32.exe";
                    break;
                case "cleanmgr":
                    target = "cleanmgr.exe";
                    break;
                case "features":
                    target = "optionalfeatures.exe";
                    break;
                case "network":
                    target = "ncpa.cpl";
                    break;
                case "dxdiag":
                    target = "dxdiag.exe";
                    break;
                default:
                    return;
            }

            OpenPath(target);
        }

        public bool IsContextMenuInstalled()
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                using (RegistryKey key = baseKey.OpenSubKey(@"Software\Classes\*\shell\FapeXRunAs"))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public string AddContextMenus()
        {
            try
            {
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;

                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                {
                    CreateVerb(baseKey, @"Software\Classes\*\shell\FapeXRunAs", "以管理员身份运行",
                        "\"" + exe + "\",0",
                        "powershell.exe -NoProfile -WindowStyle Hidden -Command \"Start-Process -FilePath '%1' -Verb RunAs\"");
                    CreateVerb(baseKey, @"Software\Classes\Directory\shell\FapeXRunAs", "以管理员身份打开",
                        "\"" + exe + "\",0",
                        "powershell.exe -NoProfile -WindowStyle Hidden -Command \"Start-Process -FilePath '%1' -Verb RunAs\"");
                    CreateVerb(baseKey, @"Software\Classes\*\shell\FapeXTakeOwn", "取得所有权（FapeX）",
                        "\"" + exe + "\",0",
                        "cmd.exe /c takeown /f \"%1\" /r /d y & icacls \"%1\" /grant *S-1-5-32-544:F /t");
                    CreateVerb(baseKey, @"Software\Classes\Directory\shell\FapeXTakeOwn", "取得所有权（FapeX）",
                        "\"" + exe + "\",0",
                        "cmd.exe /c takeown /f \"%1\" /r /d y & icacls \"%1\" /grant *S-1-5-32-544:F /t");
                    CreateVerb(baseKey, @"Software\Classes\*\shell\FapeXCleanMemory", "FapeX 内存整理",
                        "\"" + exe + "\",0",
                        "\"" + exe + "\" --clean-memory");
                }

                AppLog.Info("已安装右键菜单");
                return "右键菜单已安装（文件/文件夹）。";
            }
            catch (Exception ex)
            {
                AppLog.Error("安装右键菜单失败", ex);
                return "安装失败：" + ex.Message;
            }
        }

        private static void CreateVerb(RegistryKey baseKey, string path, string title, string icon, string command)
        {
            using (RegistryKey key = baseKey.CreateSubKey(path))
            {
                key.SetValue("", title);
                key.SetValue("Icon", icon);
                key.SetValue("HasLUAShield", "");
                using (RegistryKey cmd = key.CreateSubKey("command"))
                {
                    cmd.SetValue("", command);
                }
            }
        }

        public string RemoveContextMenus()
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                {
                    DeleteVerb(baseKey, @"Software\Classes\*\shell\FapeXRunAs");
                    DeleteVerb(baseKey, @"Software\Classes\Directory\shell\FapeXRunAs");
                    DeleteVerb(baseKey, @"Software\Classes\*\shell\FapeXTakeOwn");
                    DeleteVerb(baseKey, @"Software\Classes\Directory\shell\FapeXTakeOwn");
                    DeleteVerb(baseKey, @"Software\Classes\*\shell\FapeXCleanMemory");
                }

                AppLog.Info("已移除右键菜单");
                return "右键菜单已移除。";
            }
            catch (Exception ex)
            {
                AppLog.Error("移除右键菜单失败", ex);
                return "移除失败：" + ex.Message;
            }
        }

        private static void DeleteVerb(RegistryKey baseKey, string path)
        {
            try
            {
                baseKey.DeleteSubKeyTree(path, false);
            }
            catch
            {
            }
        }
    }
}
