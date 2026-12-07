using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FapeXPlus.Core;
using FapeXPlus.Models;
using Microsoft.Win32;

namespace FapeXPlus.Services
{
    public sealed class StartupService
    {
        private const string RunPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
        private const string ApprovedRunPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";
        private const string ApprovedFolderPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\StartupFolder";

        public IList<StartupItem> Load()
        {
            List<StartupItem> items = new List<StartupItem>();
            ReadRun(items, RegistryHiveKind.CurrentUser, RegistryHive.CurrentUser, StartupSource.CurrentUserRun, "当前用户 · 注册表");
            ReadRun(items, RegistryHiveKind.LocalMachine, RegistryHive.LocalMachine, StartupSource.LocalMachineRun, "所有用户 · 注册表");
            ReadFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                RegistryHiveKind.CurrentUser, StartupSource.CurrentUserFolder, "当前用户 · 启动文件夹");
            ReadFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
                RegistryHiveKind.LocalMachine, StartupSource.CommonFolder, "所有用户 · 启动文件夹");

            foreach (StartupItem item in items)
            {
                item.IsEnabled = ReadApprovedState(item);
            }

            return items.OrderByDescending(x => x.IsEnabled)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public int CountEnabled()
        {
            try
            {
                return Load().Count(x => x.IsEnabled);
            }
            catch
            {
                return 0;
            }
        }

        private void ReadRun(List<StartupItem> items, RegistryHiveKind hiveKind, RegistryHive hive,
            StartupSource source, string location)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (RegistryKey key = baseKey.OpenSubKey(RunPath))
                {
                    if (key == null)
                    {
                        return;
                    }

                    foreach (string name in key.GetValueNames())
                    {
                        object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                        if (value == null)
                        {
                            continue;
                        }

                        StartupItem item = new StartupItem();
                        item.Name = name;
                        item.ValueName = name;
                        item.Command = Convert.ToString(value);
                        item.Source = source;
                        item.LocationLabel = location;
                        item.ApprovedHive = hiveKind;
                        item.ApprovedKey = ApprovedRunPath;
                        item.IsFolder = false;
                        items.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("读取启动项失败: " + location + " / " + ex.Message);
            }
        }

        private void ReadFolder(List<StartupItem> items, string folder, RegistryHiveKind hiveKind,
            StartupSource source, string location)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                {
                    return;
                }

                foreach (string file in Directory.GetFiles(folder))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".lnk" && ext != ".url" && ext != ".exe" && ext != ".bat" && ext != ".cmd")
                    {
                        continue;
                    }

                    StartupItem item = new StartupItem();
                    item.Name = Path.GetFileNameWithoutExtension(file);
                    item.ValueName = file;
                    item.Command = file;
                    item.FilePath = file;
                    item.Source = source;
                    item.LocationLabel = location;
                    item.ApprovedHive = hiveKind;
                    item.ApprovedKey = ApprovedFolderPath;
                    item.IsFolder = true;
                    items.Add(item);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("读取启动文件夹失败: " + location + " / " + ex.Message);
            }
        }

        private bool ReadApprovedState(StartupItem item)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(
                    item.ApprovedHive == RegistryHiveKind.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine,
                    RegistryView.Registry64))
                using (RegistryKey key = baseKey.OpenSubKey(item.ApprovedKey))
                {
                    if (key == null)
                    {
                        return true;
                    }

                    object value = key.GetValue(item.ValueName);
                    byte[] bytes = value as byte[];
                    if (bytes == null || bytes.Length == 0)
                    {
                        if (item.IsFolder)
                        {
                            value = key.GetValue(item.Name);
                            bytes = value as byte[];
                        }
                    }

                    if (bytes == null || bytes.Length == 0)
                    {
                        return true;
                    }

                    return bytes[0] != 3;
                }
            }
            catch
            {
                return true;
            }
        }

        public bool Toggle(StartupItem item, bool enabled)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(
                    item.ApprovedHive == RegistryHiveKind.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine,
                    RegistryView.Registry64))
                using (RegistryKey key = baseKey.CreateSubKey(item.ApprovedKey))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    string valueName = item.IsFolder ? item.FilePath : item.ValueName;
                    byte[] bytes = new byte[12];
                    bytes[0] = enabled ? (byte)2 : (byte)3;
                    key.SetValue(valueName, bytes, RegistryValueKind.Binary);
                    if (item.IsFolder)
                    {
                        key.SetValue(item.Name, bytes, RegistryValueKind.Binary);
                    }
                }

                AppLog.Info("启动项 " + (enabled ? "启用" : "禁用") + ": " + item.Name);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("切换启动项失败: " + item.Name, ex);
                return false;
            }
        }

        public int Count()
        {
            return Load().Count;
        }
    }
}
