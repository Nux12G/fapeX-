using System;
using FapeXPlus.Core;

namespace FapeXPlus.Models
{
    public sealed class ProcessItem : ObservableObject
    {
        private string _priorityLabel;

        public int Id { get; set; }
        public string Name { get; set; }
        public double MemoryMb { get; set; }
        public string Title { get; set; }
        public string PriorityLabel
        {
            get { return _priorityLabel; }
            set { Set(ref _priorityLabel, value); }
        }

        public string MemoryText
        {
            get { return string.Format("{0:0.0} MB", MemoryMb); }
        }
    }

    public sealed class PingResult
    {
        public string Host { get; set; }
        public string Label { get; set; }
        public double AverageMs { get; set; }
        public int LossPercent { get; set; }
        public bool Success { get; set; }

        public string LatencyText
        {
            get
            {
                if (!Success) return "超时";
                if (AverageMs < 1) return "<1 ms";
                return string.Format("{0:0} ms", AverageMs);
            }
        }

        public string LossText
        {
            get { return LossPercent + "% 丢包"; }
        }
    }

    public sealed class MemoryCleanResult
    {
        public bool Success { get; set; }
        public double BeforePercent { get; set; }
        public double AfterPercent { get; set; }
        public double FreedMb { get; set; }
        public string Message { get; set; }

        public string Summary
        {
            get
            {
                return string.Format("内存占用 {0:0}% → {1:0}%，释放约 {2:0} MB", BeforePercent, AfterPercent, FreedMb);
            }
        }
    }
}
