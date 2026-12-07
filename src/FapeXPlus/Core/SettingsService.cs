using System;
using System.IO;
using System.Xml.Serialization;
using FapeXPlus.Models;

namespace FapeXPlus.Core
{
    public sealed class SettingsService
    {
        private readonly object _gate = new object();
        private AppSettings _settings;

        public SettingsService()
        {
            AppPaths.EnsureCreated();
            _settings = Load();
        }

        public AppSettings Settings
        {
            get { return _settings; }
        }

        public event EventHandler Changed;

        public void Save()
        {
            try
            {
                lock (_gate)
                {
                    AppPaths.EnsureCreated();
                    string temp = AppPaths.SettingsFile + ".tmp";
                    using (FileStream stream = File.Create(temp))
                    {
                        XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                        serializer.Serialize(stream, _settings);
                    }

                    if (File.Exists(AppPaths.SettingsFile))
                    {
                        File.Replace(temp, AppPaths.SettingsFile, null);
                    }
                    else
                    {
                        File.Move(temp, AppPaths.SettingsFile);
                    }
                }

                EventHandler handler = Changed;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("保存设置失败", ex);
            }
        }

        private AppSettings Load()
        {
            try
            {
                if (!File.Exists(AppPaths.SettingsFile))
                {
                    return new AppSettings();
                }

                using (FileStream stream = File.OpenRead(AppPaths.SettingsFile))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                    AppSettings loaded = serializer.Deserialize(stream) as AppSettings;
                    return loaded ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("读取设置失败，使用默认设置", ex);
                return new AppSettings();
            }
        }

        public void Reset()
        {
            _settings = new AppSettings();
            Save();
        }
    }
}
