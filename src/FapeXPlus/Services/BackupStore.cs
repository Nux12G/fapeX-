using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class BackupStore
    {
        private readonly object _gate = new object();
        private BackupState _state;

        public BackupStore()
        {
            AppPaths.EnsureCreated();
            _state = Load();
        }

        public string FilePath
        {
            get { return AppPaths.BackupStateFile; }
        }

        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _state.Items.Count;
                }
            }
        }

        public bool Contains(string tweakId)
        {
            lock (_gate)
            {
                return _state.Items.Any(x => string.Equals(x.TweakId, tweakId, StringComparison.OrdinalIgnoreCase));
            }
        }

        public TweakBackup Get(string tweakId)
        {
            lock (_gate)
            {
                return _state.Items.FirstOrDefault(x => string.Equals(x.TweakId, tweakId, StringComparison.OrdinalIgnoreCase));
            }
        }

        public IList<TweakBackup> All()
        {
            lock (_gate)
            {
                return _state.Items
                    .OrderByDescending(x => x.AppliedAt, StringComparer.Ordinal)
                    .ToList();
            }
        }

        public void Save(TweakBackup backup)
        {
            lock (_gate)
            {
                TweakBackup existing = _state.Items.FirstOrDefault(
                    x => string.Equals(x.TweakId, backup.TweakId, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    _state.Items.Add(backup);
                }
                else
                {
                    // Keep the first snapshot: it represents the true original state.
                    existing.AppliedAt = backup.AppliedAt;
                }

                Persist();
            }
        }

        public void Remove(string tweakId)
        {
            lock (_gate)
            {
                _state.Items.RemoveAll(x => string.Equals(x.TweakId, tweakId, StringComparison.OrdinalIgnoreCase));
                Persist();
            }
        }

        public void Clear()
        {
            lock (_gate)
            {
                _state.Items.Clear();
                Persist();
            }
        }

        private BackupState Load()
        {
            try
            {
                if (!File.Exists(AppPaths.BackupStateFile))
                {
                    return new BackupState();
                }

                using (FileStream stream = File.OpenRead(AppPaths.BackupStateFile))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(BackupState));
                    BackupState state = serializer.Deserialize(stream) as BackupState;
                    return state ?? new BackupState();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("读取备份索引失败", ex);
                try
                {
                    File.Move(AppPaths.BackupStateFile,
                        AppPaths.BackupStateFile + ".bad-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                }
                catch
                {
                }

                return new BackupState();
            }
        }

        private void Persist()
        {
            string temp = AppPaths.BackupStateFile + ".tmp";
            using (FileStream stream = File.Create(temp))
            {
                XmlSerializer serializer = new XmlSerializer(typeof(BackupState));
                serializer.Serialize(stream, _state);
            }

            if (File.Exists(AppPaths.BackupStateFile))
            {
                File.Replace(temp, AppPaths.BackupStateFile, null);
            }
            else
            {
                File.Move(temp, AppPaths.BackupStateFile);
            }
        }
    }
}
