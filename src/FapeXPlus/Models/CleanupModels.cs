using System;
using System.Collections.Generic;
using FapeXPlus.Core;
using FapeXPlus.Services;

namespace FapeXPlus.Models
{
    public enum CleanupKind
    {
        Files,
        RecycleBin,
        DnsCache
    }

    public sealed class CleanupCategory : ObservableObject
    {
        private bool _selected;
        private long _sizeBytes;

        public string Key { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public string Tip { get; set; }
        public CleanupKind Kind { get; set; }
        public List<string> Paths { get; set; }
        public string SearchPattern { get; set; }
        public bool IsAdvanced { get; set; }

        public bool Selected
        {
            get { return _selected; }
            set { Set(ref _selected, value); }
        }

        public long SizeBytes
        {
            get { return _sizeBytes; }
            set
            {
                if (Set(ref _sizeBytes, value))
                {
                    OnPropertyChanged("SizeText");
                    OnPropertyChanged("HasSize");
                }
            }
        }

        public string SizeText
        {
            get { return CleanupService.FormatSize(SizeBytes); }
        }

        public bool HasSize
        {
            get { return SizeBytes > 0; }
        }

        public string RiskLabel
        {
            get { return IsAdvanced ? "进阶" : "安全"; }
        }

        public CleanupCategory()
        {
            Paths = new List<string>();
            SearchPattern = "*";
        }
    }

    public sealed class CleanupResult
    {
        public long FreedBytes { get; set; }
        public int DeletedFiles { get; set; }
        public int Errors { get; set; }
        public string Message { get; set; }

        public string FreedText
        {
            get { return CleanupService.FormatSize(FreedBytes); }
        }
    }
}
