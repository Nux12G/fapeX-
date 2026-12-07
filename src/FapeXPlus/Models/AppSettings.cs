using System;

namespace FapeXPlus.Models
{
    [Serializable]
    public sealed class AppSettings
    {
        public string Theme { get; set; }
        public string Accent { get; set; }
        public double FontScale { get; set; }
        public string AnimationLevel { get; set; }
        public bool ExpertMode { get; set; }
        public bool ConfirmBeforeApply { get; set; }
        public bool AutoBackup { get; set; }
        public bool RestorePointBeforeApply { get; set; }
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }
        public bool Maximized { get; set; }
        public string LastPage { get; set; }
        public string LastBackupTime { get; set; }
        public bool GameGuardEnabled { get; set; }
        public bool GameGuardAutoTrim { get; set; }
        public bool GameGuardSinglePlayerConfirmed { get; set; }
        public string GameGuardProcess { get; set; }

        public AppSettings()
        {
            Theme = "Dark";
            Accent = "Blue";
            FontScale = 1.0;
            AnimationLevel = "Rich";
            ExpertMode = false;
            ConfirmBeforeApply = true;
            AutoBackup = true;
            RestorePointBeforeApply = false;
            WindowWidth = 1340;
            WindowHeight = 860;
            WindowLeft = double.NaN;
            WindowTop = double.NaN;
            Maximized = false;
            LastPage = "Dashboard";
            LastBackupTime = "";
            GameGuardEnabled = false;
            GameGuardAutoTrim = false;
            GameGuardSinglePlayerConfirmed = false;
            GameGuardProcess = "";
        }
    }

    public enum ToastKind
    {
        Success,
        Info,
        Warning,
        Error
    }
}
