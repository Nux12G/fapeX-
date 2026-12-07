using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class NvidiaInfo
    {
        public bool Detected { get; set; }
        public string GpuName { get; set; }
        public string DriverVersion { get; set; }
        public bool HagsEnabled { get; set; }
        public string Message { get; set; }

        public NvidiaInfo()
        {
            GpuName = "未检测到 NVIDIA 显卡";
            DriverVersion = "—";
        }
    }

    public sealed class NvidiaApplyResult
    {
        public bool Success { get; set; }
        public bool RequiresRestart { get; set; }
        public string Message { get; set; }
        public List<string> Details { get; set; }

        public NvidiaApplyResult()
        {
            Details = new List<string>();
        }
    }

    /// <summary>
    /// Windows-side NVIDIA tuning only. This intentionally does not use NVAPI,
    /// overclocking, voltage control or the binary NVIDIA driver profile store.
    /// It applies HAGS, Game Mode, Game DVR and Windows high-performance GPU
    /// preference, all through the same reversible backup engine.
    /// </summary>
    public sealed class NvidiaService
    {
        private const string GraphicsDrivers = "SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers";

        public NvidiaInfo Detect()
        {
            NvidiaInfo info = new NvidiaInfo();
            string smi = FindNvidiaSmi();
            if (!string.IsNullOrEmpty(smi))
            {
                CommandResult result = CommandRunner.RunFile(smi,
                    "--query-gpu=name,driver_version --format=csv,noheader", 15000);
                if (result.ExitCode == 0 && !string.IsNullOrWhiteSpace(result.Output))
                {
                    string line = result.Output.Replace("\r", "").Split('\n')
                        .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        string[] parts = line.Split(',');
                        info.GpuName = parts[0].Trim();
                        info.DriverVersion = parts.Length > 1 ? parts[1].Trim() : "—";
                        info.Detected = info.GpuName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        info.GpuName.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        info.GpuName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        info.GpuName.IndexOf("Quadro", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }

            if (!info.Detected)
            {
                string gpu = ReadGpuNameFromRegistry();
                if (!string.IsNullOrWhiteSpace(gpu) &&
                    (gpu.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     gpu.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     gpu.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    info.Detected = true;
                    info.GpuName = gpu;
                    info.DriverVersion = "未通过 nvidia-smi 读取";
                }
            }

            info.HagsEnabled = IsHagsEnabled();
            info.Message = info.Detected
                ? (info.HagsEnabled ? "已检测到 NVIDIA 显卡，HAGS 已开启" : "已检测到 NVIDIA 显卡，HAGS 未开启")
                : "未检测到 NVIDIA 显卡或 nvidia-smi，无法应用 N 卡优化";
            return info;
        }

        public string OpenControlPanel()
        {
            string[] candidates =
            {
                @"C:\Program Files\NVIDIA Corporation\Control Panel Client\nvcplui.exe",
                @"C:\Program Files\NVIDIA Corporation\NVIDIA App\NVIDIA App.exe",
                @"C:\Program Files\NVIDIA Corporation\NVIDIA App\CEF\NVIDIA App.exe",
                Path.Combine(Environment.SystemDirectory, "nvcplui.exe")
            };

            foreach (string path in candidates)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                try
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    return "已打开 NVIDIA 控制面板/NVIDIA App。";
                }
                catch (Exception ex)
                {
                    AppLog.Warn("打开 NVIDIA 控制面板失败: " + ex.Message);
                }
            }

            try
            {
                Process.Start(new ProcessStartInfo("https://www.nvidia.cn/software/nvidia-app/")
                {
                    UseShellExecute = true
                });
                return "未找到本机 NVIDIA 控制面板，已打开 NVIDIA App 下载页。安装后可再点“打开控制面板”。";
            }
            catch (Exception ex)
            {
                AppLog.Warn("打开 NVIDIA 下载页失败: " + ex.Message);
                return "未找到 NVIDIA 控制面板，请安装 NVIDIA App 或显卡驱动。";
            }
        }

        public string GetGuideText()
        {
            return
                "NVIDIA 控制面板半自动设置清单\r\n\r\n" +
                "1. 打开 NVIDIA 控制面板 → 管理 3D 设置 → 程序设置。\r\n" +
                "2. 点“添加”，选择要优化的游戏 exe。\r\n" +
                "3. 电源管理模式：最高性能优先（仅插电使用，笔记本会更热）。\r\n" +
                "4. 低延迟模式：开/超高（只在 CPU 瓶颈明显时测试，可能影响帧率）。\r\n" +
                "5. 垂直同步：关；配合 G-Sync/FreeSync/VRR 使用，并在游戏内限帧。\r\n" +
                "6. 最大帧速率：刷新率减 3 左右（例如 165Hz 屏可设 162），或按游戏测试。\r\n" +
                "7. 首选图形处理器：高性能 NVIDIA 处理器（双显卡笔记本）。\r\n" +
                "8. 纹理过滤-质量：质量或高性能；着色器缓存：开，10GB。\r\n" +
                "9. 应用后重启游戏，比较 1% low 和帧时间。\r\n\r\n" +
                "注意：不要一次改太多项；NVIDIA App 可能覆盖旧控制面板设置。\r\n" +
                "FapeX 不会自动修改这些驱动配置，只提供清单和快捷打开。";
        }

        public Task<NvidiaApplyResult> ApplyAsync(string gameExePath)
        {
            return Task.Run(delegate
            {
                NvidiaApplyResult result = new NvidiaApplyResult();
                NvidiaInfo info = Detect();
                if (!info.Detected)
                {
                    result.Success = false;
                    result.Message = "未检测到 NVIDIA 显卡，未做任何更改。";
                    return result;
                }

                TweakEngine engine = App.Instance.Engine;
                if (!engine.IsApplied(App.Instance.Catalog.Find("game.mode")))
                {
                    ApplyResult mode = engine.Apply(App.Instance.Catalog.Find("game.mode"));
                    if (mode.Success) result.Details.Add("已开启 Windows 游戏模式");
                    else result.Details.Add("游戏模式未应用：" + mode.Message);
                }

                if (!engine.IsApplied(App.Instance.Catalog.Find("game.dvr")))
                {
                    ApplyResult dvr = engine.Apply(App.Instance.Catalog.Find("game.dvr"));
                    if (dvr.Success) result.Details.Add("已关闭 Game DVR 后台录制");
                    else result.Details.Add("Game DVR 未应用：" + dvr.Message);
                }

                if (!IsHagsEnabled())
                {
                    ApplyResult hags = engine.Apply(App.Instance.Catalog.Find("game.hags"));
                    if (hags.Success)
                    {
                        result.Details.Add("已开启硬件加速 GPU 计划（HAGS）");
                        result.RequiresRestart = true;
                    }
                    else
                    {
                        result.Details.Add("HAGS 未应用：" + hags.Message);
                    }
                }
                else
                {
                    result.Details.Add("HAGS 已经是开启状态");
                }

                if (!string.IsNullOrWhiteSpace(gameExePath) && File.Exists(gameExePath))
                {
                    ApplyResult pref = ApplyGpuPreference(gameExePath);
                    result.Details.Add(pref.Success
                        ? "已为该游戏设置 Windows 高性能 GPU 偏好"
                        : "GPU 偏好未应用：" + pref.Message);
                }
                else
                {
                    result.Details.Add("未选择游戏 exe，跳过单游戏 GPU 偏好");
                }

                result.Success = true;
                result.Message = "N 卡 Windows 侧优化已完成。" +
                    (result.RequiresRestart ? " HAGS 需要重启后生效。" : "");
                AppLog.Info("N卡一键优化: " + result.Message + " / " + string.Join("; ", result.Details.ToArray()));
                return result;
            });
        }

        private ApplyResult ApplyGpuPreference(string gameExePath)
        {
            string fullPath = Path.GetFullPath(gameExePath);
            RegistryValueKind kind;
            string existing = RegistryService.ReadValue(
                RegistryHiveKind.CurrentUser,
                "Software\\Microsoft\\DirectX\\UserGpuPreferences",
                fullPath, out kind) as string;
            string updated = SetGpuPreference(existing, 2);

            Tweak tweak = new Tweak();
            tweak.Id = "nvidia.gpu-preference." + ShortHash(fullPath);
            tweak.Name = "NVIDIA 高性能 GPU：" + Path.GetFileName(fullPath);
            tweak.Description = "将该游戏的首选 GPU 设为高性能。";
            tweak.Category = TweakCategory.Gaming;
            tweak.Group = "NVIDIA";
            tweak.Risk = TweakRisk.Safe;
            tweak.RequiresAdmin = false;
            tweak.Registry.Add(RegistryChange.HkcuString(
                "Software\\Microsoft\\DirectX\\UserGpuPreferences", fullPath, updated));
            return App.Instance.Engine.Apply(tweak);
        }

        private static string SetGpuPreference(string existing, int preference)
        {
            List<string> parts = new List<string>();
            bool replaced = false;
            if (!string.IsNullOrWhiteSpace(existing))
            {
                foreach (string raw in existing.Split(';'))
                {
                    string part = raw.Trim();
                    if (part.Length == 0) continue;
                    if (part.StartsWith("GpuPreference=", StringComparison.OrdinalIgnoreCase))
                    {
                        parts.Add("GpuPreference=" + preference);
                        replaced = true;
                    }
                    else
                    {
                        parts.Add(part);
                    }
                }
            }

            if (!replaced)
            {
                parts.Add("GpuPreference=" + preference);
            }

            return string.Join(";", parts.ToArray()) + ";";
        }

        private static string ShortHash(string value)
        {
            using (SHA1 sha = SHA1.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < 6; i++) builder.Append(bytes[i].ToString("x2"));
                return builder.ToString();
            }
        }

        private static bool IsHagsEnabled()
        {
            RegistryValueKind kind;
            object value = RegistryService.ReadValue(RegistryHiveKind.LocalMachine, GraphicsDrivers,
                "HwSchMode", out kind);
            return value != null && Convert.ToInt32(value) == 2;
        }

        private static string FindNvidiaSmi()
        {
            string[] candidates =
            {
                Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "NVIDIA Corporation", "NVSMI", "nvidia-smi.exe")
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path)) return path;
            }

            return null;
        }

        private static string ReadGpuNameFromRegistry()
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey classKey = baseKey.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (classKey == null) return null;
                    foreach (string sub in classKey.GetSubKeyNames())
                    {
                        using (RegistryKey key = classKey.OpenSubKey(sub))
                        {
                            if (key == null) continue;
                            object desc = key.GetValue("DriverDesc");
                            if (desc != null)
                            {
                                string text = Convert.ToString(desc);
                                if (text.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    text.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    text.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    return text;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
