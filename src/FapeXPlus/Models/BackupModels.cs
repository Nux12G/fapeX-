using System;
using System.Collections.Generic;

namespace FapeXPlus.Models
{
    [Serializable]
    public sealed class BackupState
    {
        public List<TweakBackup> Items { get; set; }

        public BackupState()
        {
            Items = new List<TweakBackup>();
        }
    }

    [Serializable]
    public sealed class TweakBackup
    {
        public string TweakId { get; set; }
        public string AppliedAt { get; set; }
        public List<RegistrySnapshot> Registry { get; set; }
        public List<ServiceSnapshot> Services { get; set; }

        public TweakBackup()
        {
            Registry = new List<RegistrySnapshot>();
            Services = new List<ServiceSnapshot>();
        }
    }

    [Serializable]
    public sealed class RegistrySnapshot
    {
        public string Hive { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public bool Existed { get; set; }
        public string Kind { get; set; }
        public string EncodedValue { get; set; }
    }

    [Serializable]
    public sealed class ServiceSnapshot
    {
        public string Name { get; set; }
        public int StartValue { get; set; }
    }

    public sealed class ApplyResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool AlreadyApplied { get; set; }

        public static ApplyResult Ok(string message)
        {
            return new ApplyResult { Success = true, Message = message };
        }

        public static ApplyResult Skipped(string message)
        {
            return new ApplyResult { Success = true, Message = message, AlreadyApplied = true };
        }

        public static ApplyResult Fail(string message)
        {
            return new ApplyResult { Success = false, Message = message };
        }
    }

    public sealed class BatchProgress
    {
        public int Index { get; set; }
        public int Total { get; set; }
        public string Message { get; set; }
        public int Succeeded { get; set; }
        public int Failed { get; set; }
    }

    public sealed class BatchResult
    {
        public int Succeeded { get; set; }
        public int Failed { get; set; }
        public int Skipped { get; set; }
        public List<string> Errors { get; set; }

        public BatchResult()
        {
            Errors = new List<string>();
        }
    }
}
