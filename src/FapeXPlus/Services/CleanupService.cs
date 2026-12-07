using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class CleanupService
    {
        public IList<CleanupCategory> CreateCategories()
        {
            List<CleanupCategory> list = new List<CleanupCategory>();

            CleanupCategory temp = New("user-temp", "用户临时文件", "当前账户的临时目录，安装包和浏览器缓存都爱往这里塞。", "\uE74D", false);
            temp.Paths.Add(Path.GetTempPath());
            temp.Tip = "正在运行的安装程序可能占用文件，被占用的会自动跳过。";
            list.Add(temp);

            CleanupCategory windowsTemp = New("windows-temp", "系统临时文件", "Windows 和系统组件产生的临时文件。", "\uE770", false);
            windowsTemp.Paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"));
            list.Add(windowsTemp);

            CleanupCategory thumbs = New("thumbnails", "缩略图缓存", "资源管理器的图片缩略图数据库，删除后会自动重建。", "\uE8B9", false);
            thumbs.Paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Explorer"));
            thumbs.SearchPattern = "thumbcache_*.db";
            list.Add(thumbs);

            CleanupCategory wer = New("error-reports", "错误报告缓存", "Windows 错误报告的排队与归档文件，不影响系统运行。", "\uE7BA", false);
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            wer.Paths.Add(Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue"));
            wer.Paths.Add(Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive"));
            list.Add(wer);

            CleanupCategory d3d = New("shader-cache", "DirectX 着色器缓存", "游戏着色器缓存，删除后首次进入游戏会重新编译。", "\uE7FC", false);
            d3d.Paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache"));
            list.Add(d3d);

            CleanupCategory prefetch = New("prefetch", "预读取文件（Prefetch）", "Windows 的启动与程序预读数据，删除后系统会重建。", "\uE896", true);
            prefetch.Paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch"));
            prefetch.SearchPattern = "*.pf";
            prefetch.Tip = "不建议频繁清理；机械硬盘用户可能感觉下次启动稍慢。";
            list.Add(prefetch);

            CleanupCategory recycle = New("recycle-bin", "回收站", "清空所有磁盘上的回收站内容。", "\uE74D", false);
            recycle.Kind = CleanupKind.RecycleBin;
            list.Add(recycle);

            CleanupCategory dns = New("dns-cache", "DNS 缓存", "刷新域名解析缓存，适合网页跳转异常或更换 DNS 后使用。", "\uE968", false);
            dns.Kind = CleanupKind.DnsCache;
            list.Add(dns);

            return list;
        }

        private static CleanupCategory New(string key, string name, string desc, string icon, bool advanced)
        {
            CleanupCategory category = new CleanupCategory();
            category.Key = key;
            category.Name = name;
            category.Description = desc;
            category.Icon = icon;
            category.IsAdvanced = advanced;
            category.Selected = false;
            return category;
        }

        public Task ScanAsync(IList<CleanupCategory> categories, IProgress<string> progress)
        {
            return Task.Run(delegate
            {
                foreach (CleanupCategory category in categories)
                {
                    if (progress != null)
                    {
                        progress.Report("正在扫描：" + category.Name);
                    }

                    category.SizeBytes = Measure(category);
                }
            });
        }

        public long Measure(CleanupCategory category)
        {
            try
            {
                if (category.Kind == CleanupKind.RecycleBin)
                {
                    return MeasureRecycleBin();
                }

                if (category.Kind == CleanupKind.DnsCache)
                {
                    return 0;
                }

                long total = 0;
                foreach (string path in category.Paths)
                {
                    total += MeasurePath(path, category.SearchPattern);
                }

                return total;
            }
            catch (Exception ex)
            {
                AppLog.Warn("扫描清理项失败: " + category.Key + " / " + ex.Message);
                return 0;
            }
        }

        public Task<CleanupResult> CleanAsync(IList<CleanupCategory> categories, IProgress<BatchProgress> progress,
            CancellationToken token)
        {
            return Task.Run(delegate
            {
                CleanupResult result = new CleanupResult();
                List<CleanupCategory> selected = categories.Where(x => x.Selected).ToList();
                int total = selected.Count;
                for (int i = 0; i < total; i++)
                {
                    token.ThrowIfCancellationRequested();
                    CleanupCategory category = selected[i];
                    if (progress != null)
                    {
                        progress.Report(new BatchProgress
                        {
                            Index = i + 1,
                            Total = total,
                            Message = category.Name,
                            Succeeded = i
                        });
                    }

                    if (category.Kind == CleanupKind.RecycleBin)
                    {
                        long before = MeasureRecycleBin();
                        EmptyRecycleBin();
                        result.FreedBytes += before;
                    }
                    else if (category.Kind == CleanupKind.DnsCache)
                    {
                        FlushDns();
                    }
                    else
                    {
                        foreach (string path in category.Paths)
                        {
                            CleanPath(path, category.SearchPattern, result, token);
                        }
                    }

                    category.SizeBytes = Measure(category);
                }

                result.Message = string.Format("释放 {0}，清理 {1} 个文件", result.FreedText, result.DeletedFiles);
                AppLog.Info("清理完成: " + result.Message);
                return result;
            }, token);
        }

        private static long MeasurePath(string path, string pattern)
        {
            if (!IsSafeCleanupPath(path) || !Directory.Exists(path))
            {
                return 0;
            }

            long total = 0;
            foreach (string file in EnumerateFiles(path, pattern))
            {
                try
                {
                    FileInfo info = new FileInfo(file);
                    total += info.Length;
                }
                catch
                {
                }
            }

            return total;
        }

        private static void CleanPath(string path, string pattern, CleanupResult result, CancellationToken token)
        {
            if (!IsSafeCleanupPath(path) || !Directory.Exists(path))
            {
                return;
            }

            foreach (string file in EnumerateFiles(path, pattern).ToList())
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    FileInfo info = new FileInfo(file);
                    long size = info.Length;
                    info.Attributes = FileAttributes.Normal;
                    info.Delete();
                    result.DeletedFiles++;
                    result.FreedBytes += size;
                }
                catch
                {
                    result.Errors++;
                }
            }

            try
            {
                foreach (string dir in Directory.GetDirectories(path))
                {
                    try
                    {
                        if (Directory.GetFileSystemEntries(dir).Length == 0)
                        {
                            Directory.Delete(dir, false);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        private static IEnumerable<string> EnumerateFiles(string root, string pattern)
        {
            Stack<string> stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                string current = stack.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(current, string.IsNullOrEmpty(pattern) ? "*" : pattern);
                }
                catch
                {
                    continue;
                }

                foreach (string file in files)
                {
                    yield return file;
                }

                string[] dirs;
                try
                {
                    dirs = Directory.GetDirectories(current);
                }
                catch
                {
                    continue;
                }

                foreach (string dir in dirs)
                {
                    try
                    {
                        FileAttributes attributes = File.GetAttributes(dir);
                        if ((attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                        {
                            continue;
                        }
                    }
                    catch
                    {
                        continue;
                    }

                    stack.Push(dir);
                }
            }
        }

        /// <summary>
        /// Hard guard: cleanup may only touch the explicitly supported cache
        /// directories. This prevents an empty environment path from turning
        /// into a relative path and deleting unrelated files.
        /// </summary>
        private static bool IsSafeCleanupPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
            {
                return false;
            }

            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string root = Path.GetPathRoot(full);
                if (string.IsNullOrWhiteSpace(root))
                {
                    return false;
                }

                string normalizedRoot = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (string.Equals(full, normalizedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string[] allowed =
                {
                    Path.GetTempPath(),
                    string.IsNullOrWhiteSpace(windows) ? null : Path.Combine(windows, "Temp"),
                    string.IsNullOrWhiteSpace(windows) ? null : Path.Combine(windows, "Prefetch"),
                    string.IsNullOrWhiteSpace(local) ? null : Path.Combine(local, "Microsoft", "Windows", "Explorer"),
                    string.IsNullOrWhiteSpace(local) ? null : Path.Combine(local, "D3DSCache"),
                    string.IsNullOrWhiteSpace(programData) ? null : Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue"),
                    string.IsNullOrWhiteSpace(programData) ? null : Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive")
                };

                foreach (string candidate in allowed)
                {
                    if (string.IsNullOrWhiteSpace(candidate) || !Path.IsPathRooted(candidate))
                    {
                        continue;
                    }

                    string allowedFull = Path.GetFullPath(candidate)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(full, allowedFull, StringComparison.OrdinalIgnoreCase) ||
                        full.StartsWith(allowedFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private static long MeasureRecycleBin()
        {
            try
            {
                NativeMethods.SHQUERYRBINFO info = new NativeMethods.SHQUERYRBINFO();
                info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.SHQUERYRBINFO));
                int hr = NativeMethods.SHQueryRecycleBin(null, ref info);
                if (hr == 0)
                {
                    return info.i64Size;
                }
            }
            catch
            {
            }

            return 0;
        }

        private static void EmptyRecycleBin()
        {
            try
            {
                NativeMethods.SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4);
            }
            catch (Exception ex)
            {
                AppLog.Warn("清空回收站失败: " + ex.Message);
            }
        }

        private static void FlushDns()
        {
            try
            {
                CommandRunner.RunCmd("ipconfig /flushdns", 30000);
            }
            catch (Exception ex)
            {
                AppLog.Warn("刷新 DNS 失败: " + ex.Message);
            }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes <= 0) return "0 B";
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int index = 0;
            while (value >= 1024 && index < units.Length - 1)
            {
                value /= 1024;
                index++;
            }

            return string.Format("{0:0.#} {1}", value, units[index]);
        }
    }
}
