using System;
using System.Collections.Generic;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public enum StartupAdvice
    {
        Keep,
        Optional,
        Disable
    }

    public sealed class StartupAdviceResult
    {
        public StartupAdvice Advice { get; set; }
        public string Label { get; set; }
        public string Reason { get; set; }
        public string Impact { get; set; }
    }

    /// <summary>
    /// Rule-based startup advisor. It never touches security, audio, GPU or
    /// anti-cheat entries; only obvious updaters are recommended for one-click
    /// disable. Everything else is shown as optional so the user decides.
    /// </summary>
    public static class StartupAdvisor
    {
        public static StartupAdviceResult Analyze(StartupItem item)
        {
            string text = ((item.Name ?? "") + " " + (item.Command ?? "")).ToLowerInvariant();

            if (ContainsAny(text, new[]
            {
                "defender", "securityhealth", "kaspersky", "bitdefender", "malwarebytes",
                "huorong", "360", "avast", "avg", "eset", "mcafee", "norton", "firewall",
                "vanguard", "vgc", "vgk", "easyanticheat", "battleye", "beservice",
                "faceit", "esea", "tenprotect", "anti-cheat", "anticheat"
            }))
            {
                return Result(StartupAdvice.Keep, "建议保留", "安全、反作弊或系统保护相关，禁用可能影响功能。", "高");
            }

            if (ContainsAny(text, new[]
            {
                "realtek", "nvidia", "amd", "intel", "audio", "audiosrv", "synaptics",
                "elan", "touchpad", "igfx", "rtkaud", "waves", "dolby", "ctfmon",
                "inputmethod", "tabletinput", "ime"
            }))
            {
                return Result(StartupAdvice.Keep, "建议保留", "驱动、音频或输入相关，禁用可能导致设备/输入异常。", "高");
            }

            if (ContainsAny(text, new[]
            {
                "updater", "update", "updatechecker", "updateservice", "jusched",
                "adobe creative cloud", "creative cloud", "ccxprocess", "core sync",
                "acrobat", "google update", "edge update", "microsoft edge update",
                "mozilla maintenance", "quicktime", "realplayer", "ituneshelper"
            }))
            {
                return Result(StartupAdvice.Disable, "建议禁用", "更新器/后台助手，通常不需要开机常驻；需要更新时再打开。", "中");
            }

            if (ContainsAny(text, new[]
            {
                "onedrive", "dropbox", "google drive", "baidunetdisk", "aliyundrive",
                "xunlei", "thunder"
            }))
            {
                return Result(StartupAdvice.Optional, "按需保留", "云同步/下载工具；需要自动同步时保留，否则可禁用。", "中");
            }

            if (ContainsAny(text, new[]
            {
                "steam", "epicgames", "epic games", "battle.net", "ubisoft", "ea app",
                "origin", "wechat", "weixin", "qq", "telegram", "discord", "zoom",
                "teams", "skype", "spotify", "wallpaper", "razer", "synapse",
                "armoury", "asus", "aura", "logitech", "ghub"
            }))
            {
                return Result(StartupAdvice.Optional, "按需保留", "聊天、游戏平台、外设或美化工具；不用时可禁用，需要时再开。", "中");
            }

            return Result(StartupAdvice.Optional, "按需保留", "未识别的启动项；请先确认用途，再决定是否禁用。", "低");
        }

        public static bool IsRecommendedForOneClick(StartupAdviceResult advice)
        {
            return advice != null && advice.Advice == StartupAdvice.Disable;
        }

        private static bool ContainsAny(string text, IEnumerable<string> markers)
        {
            foreach (string marker in markers)
            {
                if (text.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static StartupAdviceResult Result(StartupAdvice advice, string label, string reason, string impact)
        {
            return new StartupAdviceResult { Advice = advice, Label = label, Reason = reason, Impact = "影响估算：" + impact };
        }
    }
}
