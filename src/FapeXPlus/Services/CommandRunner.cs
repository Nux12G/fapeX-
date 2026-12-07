using System;
using System.Diagnostics;
using System.Text;
using FapeXPlus.Core;

namespace FapeXPlus.Services
{
    public sealed class CommandResult
    {
        public int ExitCode { get; set; }
        public string Output { get; set; }
        public string Error { get; set; }
    }

    public static class CommandRunner
    {
        public static CommandResult RunCmd(string command, int timeoutMs = 120000)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "cmd.exe";
            info.Arguments = "/d /s /c \"" + command + "\"";
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WindowStyle = ProcessWindowStyle.Hidden;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            info.StandardErrorEncoding = Encoding.UTF8;
            return Run(info, timeoutMs);
        }

        public static CommandResult RunPowerShell(string script, int timeoutMs = 180000)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "powershell.exe";
            info.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WindowStyle = ProcessWindowStyle.Hidden;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            info.StandardErrorEncoding = Encoding.UTF8;
            return Run(info, timeoutMs);
        }

        public static CommandResult RunFile(string fileName, string arguments, int timeoutMs = 120000)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = fileName;
            info.Arguments = arguments ?? "";
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WindowStyle = ProcessWindowStyle.Hidden;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            info.StandardErrorEncoding = Encoding.UTF8;
            return Run(info, timeoutMs);
        }

        private static CommandResult Run(ProcessStartInfo info, int timeoutMs)
        {
            CommandResult result = new CommandResult();
            try
            {
                using (Process process = new Process())
                {
                    process.StartInfo = info;
                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }

                        result.ExitCode = -1;
                        result.Output = output;
                        result.Error = "命令执行超时: " + info.FileName + " " + info.Arguments;
                        AppLog.Warn(result.Error);
                        return result;
                    }

                    result.ExitCode = process.ExitCode;
                    result.Output = output;
                    result.Error = error;
                    if (process.ExitCode != 0)
                    {
                        AppLog.Warn("命令返回 " + process.ExitCode + ": " + info.FileName + " " + info.Arguments
                            + " | " + Truncate(error + output, 500));
                    }

                    return result;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("启动命令失败: " + info.FileName, ex);
                result.ExitCode = -1;
                result.Error = ex.Message;
                return result;
            }
        }

        public static string Truncate(string text, int length)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            return text.Length <= length ? text : text.Substring(0, length) + "…";
        }

        public static void RequireSuccess(CommandResult result, string action)
        {
            if (result.ExitCode != 0)
            {
                string detail = (result.Error + " " + result.Output).Trim();
                throw new InvalidOperationException(action + "失败" + (string.IsNullOrEmpty(detail) ? "" : "：" + Truncate(detail, 220)));
            }
        }
    }
}
