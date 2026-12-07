using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using FapeXPlus.Core;
using FapeXPlus.Models;
using FapeXPlus.Services;

namespace FapeXPlus.ViewModels
{
    public sealed class MainViewModel : ObservableObject
    {
        private SystemSnapshot _snapshot;
        private bool _refreshing;
        private int _startupCount;
        private bool _startupCountLoaded;

        public MainViewModel()
        {
            _snapshot = new SystemSnapshot();
            RecentActions = new ObservableCollection<string>();
        }

        public SystemSnapshot Snapshot
        {
            get { return _snapshot; }
            set
            {
                if (Set(ref _snapshot, value))
                {
                    OnPropertyChanged("GreetingLine");
                    OnPropertyChanged("MachineLine");
                    OnPropertyChanged("HealthLabel");
                    OnPropertyChanged("HealthScore");
                }
            }
        }

        public ObservableCollection<string> RecentActions { get; private set; }

        public string GreetingLine
        {
            get
            {
                if (Snapshot == null) return "你好";
                return Snapshot.Greeting + "，" + Snapshot.UserName;
            }
        }

        public string MachineLine
        {
            get
            {
                if (Snapshot == null) return "正在读取系统信息…";
                return Snapshot.ComputerName + " · " + Snapshot.OsName;
            }
        }

        public int HealthScore
        {
            get { return Snapshot == null ? 0 : Snapshot.HealthScore; }
        }

        public string HealthLabel
        {
            get { return Snapshot == null ? "正在检测" : Snapshot.HealthLabel; }
        }

        public bool HasRecentActions
        {
            get { return RecentActions.Count > 0; }
        }

        public async Task RefreshAsync()
        {
            if (_refreshing)
            {
                return;
            }

            _refreshing = true;
            try
            {
                if (!_startupCountLoaded)
                {
                    _startupCountLoaded = true;
                    try
                    {
                        int startup = await Task.Run(() => App.Instance.StartupManager.CountEnabled());
                        _startupCount = startup;
                    }
                    catch
                    {
                        _startupCount = 0;
                    }
                }

                SystemSnapshot snapshot = await App.Instance.SystemInfo.CaptureAsync(_startupCount);
                Snapshot = snapshot;
                RefreshRecentActions();
            }
            catch (Exception ex)
            {
                AppLog.Warn("刷新系统状态失败: " + ex.Message);
            }
            finally
            {
                _refreshing = false;
            }
        }

        public void RefreshRecentActions()
        {
            IList<string> lines = AppLog.ReadRecent(40);
            List<string> display = new List<string>();
            for (int i = lines.Count - 1; i >= 0 && display.Count < 5; i--)
            {
                string line = lines[i];
                int bracket = line.IndexOf("] ", StringComparison.Ordinal);
                if (bracket > 0 && bracket + 2 < line.Length)
                {
                    string text = line.Substring(bracket + 2).Trim();
                    if (text.Length > 54)
                    {
                        text = text.Substring(0, 54) + "…";
                    }

                    display.Add(text);
                }
            }

            RecentActions.Clear();
            foreach (string item in display)
            {
                RecentActions.Add(item);
            }

            OnPropertyChanged("HasRecentActions");
        }
    }
}
