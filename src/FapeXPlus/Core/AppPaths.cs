using System;
using System.IO;

namespace FapeXPlus.Core
{
    public static class AppPaths
    {
        public const string ProductName = "FapeX PLUS";
        public const string Version = "1.0.0";

        public static string Root
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName); }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(Root, "settings.xml"); }
        }

        public static string BackupDirectory
        {
            get { return Path.Combine(Root, "Backup"); }
        }

        public static string BackupStateFile
        {
            get { return Path.Combine(BackupDirectory, "state.xml"); }
        }

        public static string RegExportDirectory
        {
            get { return Path.Combine(BackupDirectory, "RegExport"); }
        }

        public static string LogDirectory
        {
            get { return Path.Combine(Root, "Logs"); }
        }

        public static string ReportDirectory
        {
            get { return Path.Combine(Root, "Reports"); }
        }

        public static string CacheDirectory
        {
            get { return Path.Combine(Root, "Cache"); }
        }

        public static void EnsureCreated()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(BackupDirectory);
            Directory.CreateDirectory(RegExportDirectory);
            Directory.CreateDirectory(LogDirectory);
            Directory.CreateDirectory(ReportDirectory);
            Directory.CreateDirectory(CacheDirectory);
        }
    }
}
