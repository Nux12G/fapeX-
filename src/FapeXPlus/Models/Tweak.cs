using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace FapeXPlus.Models
{
    public enum TweakCategory
    {
        System,
        Gaming,
        Mouse,
        Network,
        Privacy,
        Power
    }

    public enum TweakRisk
    {
        Safe,
        Advanced,
        Experimental
    }

    public enum RegistryHiveKind
    {
        CurrentUser,
        LocalMachine
    }

    public sealed class RegistryChange
    {
        public RegistryHiveKind Hive { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public object Value { get; set; }
        public RegistryValueKind Kind { get; set; }

        public RegistryChange(RegistryHiveKind hive, string path, string name, object value, RegistryValueKind kind)
        {
            Hive = hive;
            Path = path;
            Name = name;
            Value = value;
            Kind = kind;
        }

        public static RegistryChange Hkcu(string path, string name, object value, RegistryValueKind kind)
        {
            return new RegistryChange(RegistryHiveKind.CurrentUser, path, name, value, kind);
        }

        public static RegistryChange Hklm(string path, string name, object value, RegistryValueKind kind)
        {
            return new RegistryChange(RegistryHiveKind.LocalMachine, path, name, value, kind);
        }

        public static RegistryChange HkcuDword(string path, string name, int value)
        {
            return new RegistryChange(RegistryHiveKind.CurrentUser, path, name, value, RegistryValueKind.DWord);
        }

        public static RegistryChange HklmDword(string path, string name, int value)
        {
            return new RegistryChange(RegistryHiveKind.LocalMachine, path, name, value, RegistryValueKind.DWord);
        }

        public static RegistryChange HkcuString(string path, string name, string value)
        {
            return new RegistryChange(RegistryHiveKind.CurrentUser, path, name, value, RegistryValueKind.String);
        }

        public static RegistryChange HklmString(string path, string name, string value)
        {
            return new RegistryChange(RegistryHiveKind.LocalMachine, path, name, value, RegistryValueKind.String);
        }
    }

    public sealed class ServiceChange
    {
        public string Name { get; set; }
        public int TargetStart { get; set; }
        public bool StopService { get; set; }

        public ServiceChange(string name, int targetStart, bool stopService)
        {
            Name = name;
            TargetStart = targetStart;
            StopService = stopService;
        }
    }

    public sealed class CommandChange
    {
        public string Description { get; set; }
        public string Cmd { get; set; }
        public string PowerShell { get; set; }
        public string RevertCmd { get; set; }
        public string RevertPowerShell { get; set; }

        public CommandChange(string description)
        {
            Description = description;
        }
    }

    public sealed class Tweak
    {
        public string Id { get; set; }
        public TweakCategory Category { get; set; }
        public string Group { get; set; }
        public string GroupIcon { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Tip { get; set; }
        /// <summary>
        /// Concrete side effects shown next to advanced/experimental toggles.
        /// Keep this short, specific and honest; do not use marketing language.
        /// </summary>
        public string Consequence { get; set; }
        public TweakRisk Risk { get; set; }
        public bool Recommended { get; set; }
        public bool Pro { get; set; }
        public bool RequiresAdmin { get; set; }
        public bool RequiresRestart { get; set; }
        public List<RegistryChange> Registry { get; set; }
        public List<ServiceChange> Services { get; set; }
        public List<CommandChange> Commands { get; set; }

        public Tweak()
        {
            Registry = new List<RegistryChange>();
            Services = new List<ServiceChange>();
            Commands = new List<CommandChange>();
            GroupIcon = "\uE713";
            Risk = TweakRisk.Safe;
            RequiresAdmin = true;
        }

        public Tweak Add(RegistryChange change)
        {
            Registry.Add(change);
            return this;
        }

        public Tweak Add(ServiceChange change)
        {
            Services.Add(change);
            return this;
        }

        public Tweak Add(CommandChange change)
        {
            Commands.Add(change);
            return this;
        }

        public bool HasConsequence
        {
            get { return !string.IsNullOrWhiteSpace(Consequence); }
        }

        public string RiskLabel
        {
            get
            {
                switch (Risk)
                {
                    case TweakRisk.Advanced:
                        return "进阶";
                    case TweakRisk.Experimental:
                        return "实验性";
                    default:
                        return "安全";
                }
            }
        }

        public string CategoryLabel
        {
            get
            {
                switch (Category)
                {
                    case TweakCategory.Gaming:
                        return "游戏与图形";
                    case TweakCategory.Mouse:
                        return "鼠标与输入";
                    case TweakCategory.Network:
                        return "网络";
                    case TweakCategory.Privacy:
                        return "隐私";
                    case TweakCategory.Power:
                        return "电源";
                    default:
                        return "系统";
                }
            }
        }
    }
}
