using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FapeXPlus.Core;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class TweakEngine
    {
        private readonly BackupStore _store;
        private readonly TweakCatalog _catalog;
        private int _activeOperations;

        public TweakEngine(BackupStore store, TweakCatalog catalog)
        {
            _store = store;
            _catalog = catalog;
        }

        public bool ExpertMode { get; set; }

        public BackupStore Backups
        {
            get { return _store; }
        }

        public bool IsBusy
        {
            get { return Volatile.Read(ref _activeOperations) > 0; }
        }

        public bool IsApplied(Tweak tweak)
        {
            if (tweak == null)
            {
                return false;
            }

            foreach (RegistryChange change in tweak.Registry)
            {
                if (!RegistryService.ValueMatches(change))
                {
                    return false;
                }
            }

            foreach (ServiceChange change in tweak.Services)
            {
                int current = ServiceManager.GetStart(change.Name);
                if (current != change.TargetStart)
                {
                    return false;
                }
            }

            if (tweak.Commands.Count > 0 && !_store.Contains(tweak.Id))
            {
                return false;
            }

            return true;
        }

        public Task<ApplyResult> ApplyAsync(Tweak tweak)
        {
            return Task.Run(() => Apply(tweak));
        }

        public ApplyResult Apply(Tweak tweak)
        {
            Interlocked.Increment(ref _activeOperations);
            try
            {
                return ApplyCore(tweak);
            }
            finally
            {
                Interlocked.Decrement(ref _activeOperations);
            }
        }

        private ApplyResult ApplyCore(Tweak tweak)
        {
            if (tweak == null)
            {
                return ApplyResult.Fail("优化项不存在");
            }

            if (tweak.Risk == TweakRisk.Experimental && !ExpertMode)
            {
                return ApplyResult.Fail("该实验性项目未开启，请先在设置中启用专家模式");
            }

            if (!RegistryService.IsAdministrator())
            {
                return ApplyResult.Fail("需要管理员权限，请右键以管理员身份运行");
            }

            if (IsApplied(tweak))
            {
                return ApplyResult.Skipped("已经是目标状态");
            }

            TweakBackup backup = CreateBackup(tweak);
            _store.Save(backup);

            try
            {
                ExportRegistryBackup(tweak, backup);

                foreach (RegistryChange change in tweak.Registry)
                {
                    RegistryService.SetValue(change);
                }

                foreach (ServiceChange service in tweak.Services)
                {
                    if (ServiceManager.GetStart(service.Name) < 0)
                    {
                        AppLog.Warn("服务不存在，跳过: " + service.Name);
                        continue;
                    }

                    ServiceManager.SetStart(service.Name, service.TargetStart);
                    if (service.StopService)
                    {
                        ServiceManager.Stop(service.Name);
                    }
                }

                foreach (CommandChange command in tweak.Commands)
                {
                    Execute(command);
                }

                AppLog.Info("已应用优化: " + tweak.Id + " / " + tweak.Name);
                return ApplyResult.Ok("已应用：" + tweak.Name);
            }
            catch (Exception ex)
            {
                AppLog.Error("应用优化失败，正在自动回滚: " + tweak.Id, ex);
                try
                {
                    RestoreBackup(backup, tweak);
                    _store.Remove(tweak.Id);
                }
                catch (Exception rollbackEx)
                {
                    AppLog.Error("自动回滚失败: " + tweak.Id, rollbackEx);
                }

                return ApplyResult.Fail("应用失败，已尝试回滚：" + ex.Message);
            }
        }

        public Task<ApplyResult> RevertAsync(Tweak tweak)
        {
            return Task.Run(() => Revert(tweak));
        }

        public ApplyResult Revert(Tweak tweak)
        {
            Interlocked.Increment(ref _activeOperations);
            try
            {
                return RevertCore(tweak);
            }
            finally
            {
                Interlocked.Decrement(ref _activeOperations);
            }
        }

        private ApplyResult RevertCore(Tweak tweak)
        {
            if (tweak == null)
            {
                return ApplyResult.Fail("优化项不存在");
            }

            TweakBackup backup = _store.Get(tweak.Id);
            if (backup == null)
            {
                return ApplyResult.Fail("没有找到该项的原始备份，无法安全撤销");
            }

            try
            {
                RestoreBackup(backup, tweak);
                _store.Remove(tweak.Id);
                AppLog.Info("已撤销优化: " + tweak.Id + " / " + tweak.Name);
                return ApplyResult.Ok("已恢复：" + tweak.Name);
            }
            catch (Exception ex)
            {
                AppLog.Error("撤销优化失败: " + tweak.Id, ex);
                return ApplyResult.Fail("撤销失败：" + ex.Message);
            }
        }

        public Task<BatchResult> ApplyManyAsync(IList<Tweak> tweaks, IProgress<BatchProgress> progress,
            CancellationToken token = default(CancellationToken))
        {
            return Task.Run(() => ApplyMany(tweaks, progress, token), token);
        }

        public BatchResult ApplyMany(IList<Tweak> tweaks, IProgress<BatchProgress> progress,
            CancellationToken token = default(CancellationToken))
        {
            BatchResult batch = new BatchResult();
            int total = tweaks.Count;
            for (int i = 0; i < total; i++)
            {
                token.ThrowIfCancellationRequested();
                Tweak tweak = tweaks[i];
                if (progress != null)
                {
                    progress.Report(new BatchProgress
                    {
                        Index = i + 1,
                        Total = total,
                        Message = tweak.Name,
                        Succeeded = batch.Succeeded,
                        Failed = batch.Failed
                    });
                }

                ApplyResult result = Apply(tweak);
                if (result.Success)
                {
                    if (result.AlreadyApplied)
                    {
                        batch.Skipped++;
                    }
                    else
                    {
                        batch.Succeeded++;
                    }
                }
                else
                {
                    batch.Failed++;
                    batch.Errors.Add(tweak.Name + "：" + result.Message);
                }
            }

            if (progress != null)
            {
                progress.Report(new BatchProgress
                {
                    Index = total,
                    Total = total,
                    Message = "完成",
                    Succeeded = batch.Succeeded,
                    Failed = batch.Failed
                });
            }

            return batch;
        }

        public Task<BatchResult> RestoreAllAsync(IProgress<BatchProgress> progress)
        {
            return Task.Run(delegate
            {
                IList<TweakBackup> backups = _store.All();
                BatchResult batch = new BatchResult();
                int total = backups.Count;
                for (int i = 0; i < total; i++)
                {
                    TweakBackup backup = backups[i];
                    if (progress != null)
                    {
                        progress.Report(new BatchProgress
                        {
                            Index = i + 1,
                            Total = total,
                            Message = backup.TweakId,
                            Succeeded = batch.Succeeded,
                            Failed = batch.Failed
                        });
                    }

                    Tweak tweak = _catalog.Find(backup.TweakId);
                    try
                    {
                        RestoreBackup(backup, tweak);
                        _store.Remove(backup.TweakId);
                        batch.Succeeded++;
                    }
                    catch (Exception ex)
                    {
                        batch.Failed++;
                        batch.Errors.Add(backup.TweakId + "：" + ex.Message);
                        AppLog.Error("恢复备份失败: " + backup.TweakId, ex);
                    }
                }

                if (progress != null)
                {
                    progress.Report(new BatchProgress
                    {
                        Index = total,
                        Total = total,
                        Message = "完成",
                        Succeeded = batch.Succeeded,
                        Failed = batch.Failed
                    });
                }

                return batch;
            });
        }

        private TweakBackup CreateBackup(Tweak tweak)
        {
            TweakBackup backup = new TweakBackup();
            backup.TweakId = tweak.Id;
            backup.AppliedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RegistryChange change in tweak.Registry)
            {
                string key = change.Hive + "|" + change.Path + "|" + change.Name;
                if (seen.Add(key))
                {
                    backup.Registry.Add(RegistryService.Snapshot(change));
                }
            }

            foreach (ServiceChange service in tweak.Services)
            {
                ServiceSnapshot snapshot = new ServiceSnapshot();
                snapshot.Name = service.Name;
                snapshot.StartValue = ServiceManager.GetStart(service.Name);
                backup.Services.Add(snapshot);
            }

            return backup;
        }

        private void RestoreBackup(TweakBackup backup, Tweak tweak)
        {
            for (int i = backup.Registry.Count - 1; i >= 0; i--)
            {
                RegistryService.Restore(backup.Registry[i]);
            }

            foreach (ServiceSnapshot service in backup.Services)
            {
                if (service.StartValue >= 0)
                {
                    ServiceManager.SetStart(service.Name, service.StartValue);
                    if (service.StartValue <= 2)
                    {
                        ServiceManager.Start(service.Name);
                    }
                }
            }

            if (tweak != null)
            {
                foreach (CommandChange command in tweak.Commands)
                {
                    RevertCommand(command);
                }
            }
        }

        private void Execute(CommandChange command)
        {
            if (command == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(command.Cmd))
            {
                CommandResult result = CommandRunner.RunCmd(command.Cmd);
                CommandRunner.RequireSuccess(result, command.Description);
            }

            if (!string.IsNullOrWhiteSpace(command.PowerShell))
            {
                CommandResult result = CommandRunner.RunPowerShell(command.PowerShell);
                CommandRunner.RequireSuccess(result, command.Description);
            }
        }

        private void RevertCommand(CommandChange command)
        {
            if (command == null)
            {
                return;
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(command.RevertCmd))
                {
                    CommandRunner.RunCmd(command.RevertCmd);
                }

                if (!string.IsNullOrWhiteSpace(command.RevertPowerShell))
                {
                    CommandRunner.RunPowerShell(command.RevertPowerShell);
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("撤销命令失败（可能当前系统不支持）: " + command.Description + " / " + ex.Message);
            }
        }

        private void ExportRegistryBackup(Tweak tweak, TweakBackup backup)
        {
            try
            {
                int index = 0;
                HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (RegistryChange change in tweak.Registry)
                {
                    string id = change.Hive + "|" + change.Path;
                    if (!keys.Add(id))
                    {
                        continue;
                    }

                    RegistryHiveKind hive;
                    Enum.TryParse(change.Hive.ToString(), true, out hive);
                    string safeId = tweak.Id.Replace('.', '_').Replace('\\', '_');
                    string file = Path.Combine(AppPaths.RegExportDirectory,
                        DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + safeId + "_" + index + ".reg");
                    RegistryService.ExportKey(change.Hive, change.Path, file);
                    index++;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("注册表导出备份跳过: " + ex.Message);
            }
        }
    }
}
