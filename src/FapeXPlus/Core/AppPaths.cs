using System;
using System.IO;

namespace FapeXPlus.Core
{
    public static class AppPaths
    {
        public const string ProductName = "FapeX PLUS";
        public const string Version = "1.0.0";

        private static readonly string ResolvedRoot;

        static AppPaths()
        {
            ResolvedRoot = ResolveRoot();
        }

        public static string Root
        {
            get { return ResolvedRoot; }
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

        public static string ResolveRoot()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(appDir, "FapeXData"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductName),
                Path.Combine(Path.GetTempPath(), ProductName)
            };

            foreach (string candidate in candidates)
            {
                try
                {
                    Directory.CreateDirectory(candidate);
                    string probe = Path.Combine(candidate, ".write-test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return candidate;
                }
                catch
                {
                }
            }

            return Path.Combine(Path.GetTempPath(), ProductName);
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
