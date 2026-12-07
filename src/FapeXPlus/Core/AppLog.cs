using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FapeXPlus.Core
{
    public static class AppLog
    {
        private static readonly object Gate = new object();

        public static string FilePath
        {
            get { return Path.Combine(AppPaths.LogDirectory, "fapex.log"); }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Warn(string message)
        {
            Write("WARN", message, null);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message, ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                AppPaths.EnsureCreated();
                lock (Gate)
                {
                    RotateIfNeeded();
                    StringBuilder line = new StringBuilder();
                    line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    line.Append(" [").Append(level).Append("] ").Append(message);
                    if (ex != null)
                    {
                        line.AppendLine();
                        line.Append(ex);
                    }

                    File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never break the app.
            }
        }

        private static void RotateIfNeeded()
        {
            try
            {
                FileInfo info = new FileInfo(FilePath);
                if (info.Exists && info.Length > 3 * 1024 * 1024)
                {
                    string old = FilePath + ".old";
                    if (File.Exists(old))
                    {
                        File.Delete(old);
                    }

                    File.Move(FilePath, old);
                }
            }
            catch
            {
            }
        }

        public static IList<string> ReadRecent(int count)
        {
            List<string> result = new List<string>();
            try
            {
                if (!File.Exists(FilePath))
                {
                    return result;
                }

                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                int start = Math.Max(0, lines.Length - count);
                for (int i = start; i < lines.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(lines[i]))
                    {
                        result.Add(lines[i]);
                    }
                }
            }
            catch
            {
            }

            return result;
        }
    }
}
