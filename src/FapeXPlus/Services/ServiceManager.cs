using System;
using FapeXPlus.Core;

namespace FapeXPlus.Services
{
    public static class ServiceManager
    {
        public static int GetStart(string serviceName)
        {
            return RegistryService.GetServiceStart(serviceName);
        }

        public static string GetStartLabel(string serviceName)
        {
            return RegistryService.DescribeStart(GetStart(serviceName));
        }

        public static string GetStartLabelForValue(int start)
        {
            return RegistryService.DescribeStart(start);
        }

        public static bool IsRunning(string serviceName)
        {
            CommandResult result = CommandRunner.RunFile("sc.exe", "query \"" + serviceName + "\"", 15000);
            if (result.ExitCode != 0)
            {
                return false;
            }

            return result.Output.IndexOf("RUNNING", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void SetStart(string serviceName, int start)
        {
            string mode;
            switch (start)
            {
                case 2:
                    mode = "auto";
                    break;
                case 3:
                    mode = "demand";
                    break;
                case 4:
                    mode = "disabled";
                    break;
                default:
                    mode = "demand";
                    break;
            }

            CommandResult result = CommandRunner.RunFile("sc.exe",
                "config \"" + serviceName + "\" start= " + mode, 30000);
            CommandRunner.RequireSuccess(result, "设置服务 " + serviceName);
        }

        public static bool Stop(string serviceName)
        {
            CommandResult result = CommandRunner.RunFile("sc.exe", "stop \"" + serviceName + "\"", 30000);
            return result.ExitCode == 0;
        }

        public static bool Start(string serviceName)
        {
            CommandResult result = CommandRunner.RunFile("sc.exe", "start \"" + serviceName + "\"", 30000);
            return result.ExitCode == 0;
        }

        public static string Query(string serviceName)
        {
            CommandResult result = CommandRunner.RunFile("sc.exe", "query \"" + serviceName + "\"", 15000);
            return result.Output;
        }
    }
}
