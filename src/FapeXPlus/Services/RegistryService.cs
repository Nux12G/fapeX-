using System;
using System.IO;
using System.Security.Principal;
using Microsoft.Win32;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public static class RegistryService
    {
        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static RegistryKey OpenBase(RegistryHiveKind hive)
        {
            RegistryHive root = hive == RegistryHiveKind.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;
            return RegistryKey.OpenBaseKey(root, RegistryView.Registry64);
        }

        public static string HiveLabel(RegistryHiveKind hive)
        {
            return hive == RegistryHiveKind.CurrentUser ? "HKCU" : "HKLM";
        }

        public static object ReadValue(RegistryHiveKind hive, string path, string name, out RegistryValueKind kind)
        {
            kind = RegistryValueKind.Unknown;
            try
            {
                using (RegistryKey baseKey = OpenBase(hive))
                using (RegistryKey key = baseKey.OpenSubKey(path, false))
                {
                    if (key == null)
                    {
                        return null;
                    }

                    object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (value == null)
                    {
                        return null;
                    }

                    kind = key.GetValueKind(name);
                    return value;
                }
            }
            catch
            {
                return null;
            }
        }

        public static bool ValueMatches(RegistryChange change)
        {
            RegistryValueKind kind;
            object current = ReadValue(change.Hive, change.Path, change.Name, out kind);
            return RegistryValueCodec.Matches(current, kind, change.Value, change.Kind);
        }

        public static void SetValue(RegistryChange change)
        {
            using (RegistryKey baseKey = OpenBase(change.Hive))
            using (RegistryKey key = baseKey.CreateSubKey(change.Path))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("无法打开注册表位置: " + HiveLabel(change.Hive) + "\\" + change.Path);
                }

                object value = change.Value;
                if (change.Kind == RegistryValueKind.DWord)
                {
                    value = Convert.ToInt32(value);
                }
                else if (change.Kind == RegistryValueKind.QWord)
                {
                    value = Convert.ToInt64(value);
                }

                key.SetValue(change.Name, value, change.Kind);
            }
        }

        public static RegistrySnapshot Snapshot(RegistryChange change)
        {
            RegistryValueKind kind;
            object value = ReadValue(change.Hive, change.Path, change.Name, out kind);
            RegistrySnapshot snapshot = new RegistrySnapshot();
            snapshot.Hive = change.Hive.ToString();
            snapshot.Path = change.Path;
            snapshot.Name = change.Name;
            snapshot.Existed = value != null;
            snapshot.Kind = kind.ToString();
            snapshot.EncodedValue = value == null ? "" : RegistryValueCodec.Encode(value, kind);
            return snapshot;
        }

        public static void Restore(RegistrySnapshot snapshot)
        {
            RegistryHiveKind hive;
            if (!Enum.TryParse(snapshot.Hive, true, out hive))
            {
                hive = RegistryHiveKind.CurrentUser;
            }

            using (RegistryKey baseKey = OpenBase(hive))
            using (RegistryKey key = baseKey.CreateSubKey(snapshot.Path))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("无法恢复注册表位置: " + HiveLabel(hive) + "\\" + snapshot.Path);
                }

                if (!snapshot.Existed)
                {
                    key.DeleteValue(snapshot.Name, false);
                    return;
                }

                RegistryValueKind kind = RegistryValueCodec.ParseKind(snapshot.Kind);
                object value = RegistryValueCodec.Decode(snapshot.EncodedValue, kind);
                if (kind == RegistryValueKind.DWord)
                {
                    value = Convert.ToInt32(value);
                }
                else if (kind == RegistryValueKind.QWord)
                {
                    value = Convert.ToInt64(value);
                }

                key.SetValue(snapshot.Name, value, kind);
            }
        }

        public static int GetServiceStart(string serviceName)
        {
            RegistryValueKind kind;
            object value = ReadValue(RegistryHiveKind.LocalMachine,
                "SYSTEM\\CurrentControlSet\\Services\\" + serviceName, "Start", out kind);
            if (value == null)
            {
                return -1;
            }

            try
            {
                return Convert.ToInt32(value);
            }
            catch
            {
                return -1;
            }
        }

        public static string DescribeStart(int start)
        {
            switch (start)
            {
                case 0:
                case 1:
                case 2:
                    return "自动";
                case 3:
                    return "手动";
                case 4:
                    return "已禁用";
                default:
                    return "未知";
            }
        }

        public static void ExportKey(RegistryHiveKind hive, string path, string filePath)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                string key = HiveLabel(hive) + "\\" + path;
                CommandRunner.RunFile("reg.exe", "export \"" + key + "\" \"" + filePath + "\" /y", 30000);
            }
            catch (Exception ex)
            {
                AppLog.Warn("导出注册表备份失败: " + ex.Message);
            }
        }
    }
}
