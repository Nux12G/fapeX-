using System;

namespace FapeXPlus.Models
{
    public sealed class SystemSnapshot
    {
        public string ComputerName { get; set; }
        public string UserName { get; set; }
        public string CpuName { get; set; }
        public string GpuName { get; set; }
        public string Motherboard { get; set; }
        public string OsName { get; set; }
        public string OsBuild { get; set; }
        public bool IsAdmin { get; set; }
        public double CpuUsage { get; set; }
        public double MemoryUsedPercent { get; set; }
        public double MemoryUsedGb { get; set; }
        public double MemoryTotalGb { get; set; }
        public double DiskUsedPercent { get; set; }
        public double DiskFreeGb { get; set; }
        public double DiskTotalGb { get; set; }
        public string Uptime { get; set; }
        public int ProcessCount { get; set; }
        public int StartupCount { get; set; }
        public int HealthScore { get; set; }
        public string HealthLabel { get; set; }
        public int WindowsBuild { get; set; }

        public SystemSnapshot()
        {
            CpuName = "正在读取…";
            GpuName = "正在读取…";
            Motherboard = "正在读取…";
            OsName = "Windows";
            OsBuild = "";
            Uptime = "—";
            HealthLabel = "良好";
        }

        public string CpuUsageText
        {
            get { return string.Format("{0:0}%", CpuUsage); }
        }

        public string MemoryText
        {
            get { return string.Format("{0:0.0} / {1:0.0} GB", MemoryUsedGb, MemoryTotalGb); }
        }

        public string MemoryPercentText
        {
            get { return string.Format("{0:0}%", MemoryUsedPercent); }
        }

        public string DiskText
        {
            get { return string.Format("可用 {0:0} GB / {1:0} GB", DiskFreeGb, DiskTotalGb); }
        }

        public string DiskPercentText
        {
            get { return string.Format("{0:0}% 已用", DiskUsedPercent); }
        }

        public string Greeting
        {
            get
            {
                int hour = DateTime.Now.Hour;
                if (hour < 6) return "夜深了";
                if (hour < 11) return "早上好";
                if (hour < 14) return "中午好";
                if (hour < 18) return "下午好";
                return "晚上好";
            }
        }
    }
}
