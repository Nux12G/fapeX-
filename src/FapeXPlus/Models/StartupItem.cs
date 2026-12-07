using System;
using FapeXPlus.Core;
using Microsoft.Win32;

namespace FapeXPlus.Models
{
    public enum StartupSource
    {
        CurrentUserRun,
        LocalMachineRun,
        CurrentUserFolder,
        CommonFolder
    }

    public sealed class StartupItem : ObservableObject
    {
        private bool _isEnabled;

        public string Name { get; set; }
        public string Command { get; set; }
        public string LocationLabel { get; set; }
        public StartupSource Source { get; set; }
        public string ValueName { get; set; }
        public string FilePath { get; set; }
        public string ApprovedKey { get; set; }
        public RegistryHiveKind ApprovedHive { get; set; }
        public bool IsFolder { get; set; }

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set { Set(ref _isEnabled, value); }
        }

        public string StateLabel
        {
            get { return IsEnabled ? "已启用" : "已禁用"; }
        }
    }
}
