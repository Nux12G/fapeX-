using System;
using System.Collections.Generic;
using System.IO;

namespace FapeXPlus.Core
{
    public static class AppPaths
    {
        public const string ProductName = "FapeX PLUS";
        public const string Version = "1.1.0";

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
            List<string> candidates = new List<string>();
            if (IsSafePortableDirectory(appDir))
            {
                candidates.Add(Path.Combine(appDir, "FapeXData"));
            }

            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductName));
            candidates.Add(Path.Combine(Path.GetTempPath(), ProductName));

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

        private static bool IsSafePortableDirectory(string appDir)
        {
            try
            {
                string full = Path.GetFullPath(appDir)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string root = Path.GetPathRoot(full);
                if (string.IsNullOrWhiteSpace(root) ||
                    string.Equals(full, root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string[] blocked =
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                };
                foreach (string block in blocked)
                {
                    if (string.IsNullOrWhiteSpace(block))
                    {
                        continue;
                    }

                    string normalized = Path.GetFullPath(block)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(full, normalized, StringComparison.OrdinalIgnoreCase) ||
                        full.StartsWith(normalized + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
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
