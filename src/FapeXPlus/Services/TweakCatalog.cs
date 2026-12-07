using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    /// <summary>
    /// Curated, reversible Windows tweaks. Anything that can break security,
    /// Windows Update or input reliability is deliberately not included.
    /// </summary>
    public sealed class TweakCatalog
    {
        private readonly List<Tweak> _all = new List<Tweak>();

        public TweakCatalog()
        {
            BuildSystem();
            BuildGaming();
            BuildMouse();
            BuildNetwork();
            BuildPrivacy();
            BuildPower();
            ApplyConsequences();
        }

        /// <summary>
        /// Every advanced/experimental option must explain its real downside.
        /// The UI renders this text as "可能后果：…" and the confirmation dialog
        /// repeats it before the change is applied.
        /// </summary>
        private void ApplyConsequences()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // System
                { "sys.priority-separation", "CPU 满载时后台程序可能变慢；不保证提升 FPS，录屏/反作弊等对调度敏感的程序可能受影响。" },
                { "sys.foreground-focus", "弹窗和后台程序可能更积极地抢焦点，可能打断全屏游戏或输入。" },
                { "sys.visual-effects", "Windows 窗口动画和淡入淡出会消失，观感变差；FapeX 自身动画不受影响。" },
                { "sys.transparency", "开始菜单/任务栏的透明和亚克力效果关闭，桌面观感变化。" },
                { "sys.background-apps", "邮件、日历、聊天等 UWP 应用可能无法及时后台同步或接收消息。" },
                { "sys.search-indexing", "开始菜单文件搜索变慢或结果不全；Outlook 等依赖索引的搜索也可能受影响。" },
                { "sys.sysmain", "机械硬盘的开机和常用程序启动可能变慢；SSD 上影响通常较小。" },
                { "sys.ntfs-last-access", "依赖文件访问时间的备份/同步工具可能变慢，或产生重复备份。" },
                { "sys.8dot3", "极老的安装程序或 16 位软件可能无法安装/运行。" },
                { "sys.notifications", "所有系统通知都会关闭，包括安全提醒、聊天消息和更新提示。" },
                { "sys.edge-preload", "Edge 首次启动会慢一点；不影响正常浏览。" },

                // Gaming / graphics
                { "game.bar", "Win+G 面板、截图和录屏入口可能不可用，需要改用其他工具。" },
                { "game.hags", "部分显卡/驱动可能出现闪烁、黑屏、掉帧或睡眠唤醒异常；需要重启，异常时立即撤销。" },
                { "game.mmcss", "可能影响其他多媒体任务的线程调度；不保证 FPS 提升。" },
                { "game.network-throttling", "音视频同步、远程桌面和网络稳定性可能变化，部分机器反而变差。" },
                { "game.fso", "可能破坏 Alt+Tab、HDR、VRR、捕获和叠加层；需要重启，异常时立即撤销。" },
                { "game.timer-resolution", "待机功耗和发热增加，笔记本续航下降；不保证帧率提升。" },
                { "game.power-throttling", "功耗和温度明显上升；笔记本可能因过热降频，反而更卡。" },
                { "game.dvr", "Xbox 后台录制和历史捕获不可用；需要录屏请使用 OBS 等工具。" },

                // Mouse / input
                { "mouse.acceleration", "桌面指针会变成线性移动；习惯加速的用户可能不适应，使用 Raw Input 的游戏可能不受影响。" },
                { "mouse.sensitivity", "桌面指针速度会变化；建议在游戏内单独调整灵敏度。" },
                { "mouse.hover-time", "悬停提示出现更快，也可能更容易误触悬浮菜单。" },
                { "mouse.snap", "对话框弹出时指针不再自动吸到默认按钮，需要手动移动。" },
                { "mouse.raw-throttle", "后台高频热键或鼠标可视化可能变钝；仅 Windows 11 22H2+ 支持，前台游戏通常不受影响。" },

                // Network
                { "net.throttling", "可能影响音视频、远程桌面和网络稳定性；不保证降低延迟。" },
                { "net.nagle", "小包数量和 CPU 开销增加，部分网络反而更差；需要重启网络。" },
                { "net.autotuning", "极端网络环境下吞吐可能下降；异常时恢复为系统默认。" },
                { "net.rss", "老网卡或驱动不支持时可能无效，甚至导致断流，需要回滚。" },
                { "net.llmnr", "老式局域网设备发现、共享或打印机发现可能失败。" },
                { "net.delivery-optimization", "Windows 更新下载可能变慢。" },

                // Privacy
                { "privacy.telemetry", "诊断数据减少，出问题时排障信息变少；部分企业设备管理功能可能依赖遥测。" },
                { "privacy.activity-history", "时间线和跨设备恢复功能不可用。" },
                { "privacy.web-search", "开始菜单不再显示网页/Bing 搜索结果。" },
                { "privacy.cortana", "Cortana 和语音助手入口不可用。" },
                { "privacy.location", "天气、地图等依赖定位的应用需要手动设置城市。" },
                { "privacy.wer", "崩溃时不再生成 WER 报告，后续排障会更困难。" },

                // Power
                { "power.high-performance", "功耗、温度、风扇噪音上升，笔记本续航明显下降。" },
                { "power.ultimate", "空闲功耗和温度明显上升，收益因平台而异，笔记本不建议长期使用。" },
                { "power.usb-suspend", "USB 设备不再省电，待机功耗略增。" },
                { "power.pcie-aspm", "SSD/显卡温度可能略升；出现睡眠唤醒异常时恢复。" },
                { "power.core-parking", "空闲功耗和温度上升。" },
                { "power.fast-startup", "开机可能慢几秒；休眠/快速启动相关功能会变化。" },
                { "power.hibernate-off", "休眠和快速启动不可用；会释放 hiberfil.sys 占用的磁盘空间。" },
                { "power.disk-timeout", "机械硬盘的启停策略变化；SSD 基本无影响。" }
            };

            foreach (Tweak tweak in _all)
            {
                string consequence;
                if (map.TryGetValue(tweak.Id, out consequence))
                {
                    tweak.Consequence = consequence;
                }
            }
        }

        public IList<Tweak> All
        {
            get { return _all.AsReadOnly(); }
        }

        public Tweak Find(string id)
        {
            return _all.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        public IList<Tweak> ByCategory(TweakCategory category)
        {
            return _all.Where(x => x.Category == category).ToList();
        }

        public IList<Tweak> Recommended(TweakCategory category)
        {
            return _all.Where(x => x.Category == category && x.Recommended && x.Risk != TweakRisk.Experimental).ToList();
        }

        public IList<Tweak> ForIds(IEnumerable<string> ids)
        {
            List<Tweak> list = new List<Tweak>();
            foreach (string id in ids)
            {
                Tweak tweak = Find(id);
                if (tweak != null)
                {
                    list.Add(tweak);
                }
            }

            return list;
        }

        private static Tweak New(string id, TweakCategory category, string group, string icon, string name,
            string description, TweakRisk risk, bool recommended, bool pro, bool admin = true)
        {
            Tweak tweak = new Tweak();
            tweak.Id = id;
            tweak.Category = category;
            tweak.Group = group;
            tweak.GroupIcon = icon;
            tweak.Name = name;
            tweak.Description = description;
            tweak.Risk = risk;
            tweak.Recommended = recommended;
            tweak.Pro = pro;
            tweak.RequiresAdmin = admin;
            tweak.Tip = "应用前会自动快照原始状态，可随时单项撤销。";
            return tweak;
        }

        private static RegistryChange CuDword(string path, string name, int value)
        {
            return RegistryChange.HkcuDword(path, name, value);
        }

        private static RegistryChange CuString(string path, string name, string value)
        {
            return RegistryChange.HkcuString(path, name, value);
        }

        private static RegistryChange LmDword(string path, string name, int value)
        {
            return RegistryChange.HklmDword(path, name, value);
        }

        private static RegistryChange LmString(string path, string name, string value)
        {
            return RegistryChange.HklmString(path, name, value);
        }

        private void BuildSystem()
        {
            const string group = "响应与外观";
            const string icon = "\uE823";

            Tweak menu = New("sys.menu-delay", TweakCategory.System, group, icon,
                "菜单弹出延迟归零",
                "把右键菜单、开始菜单的 400ms 展开延迟改为即时响应，操作更跟手。",
                TweakRisk.Safe, true, false, false);
            menu.Add(CuString("Control Panel\\Desktop", "MenuShowDelay", "0"));
            menu.Tip = "只影响菜单展开速度；如果觉得误触，可随时撤销。";
            _all.Add(menu);

            Tweak startup = New("sys.startup-delay", TweakCategory.System, group, icon,
                "取消登录后应用启动排队延迟",
                "Windows 默认会让启动项错峰启动，这里改为不额外等待，减少进入桌面后的拖沓感。",
                TweakRisk.Safe, true, false, false);
            startup.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "StartupDelayInMSec", 0));
            _all.Add(startup);

            Tweak priority = New("sys.priority-separation", TweakCategory.System, "处理器调度", "\uE950",
                "前台程序优先调度（高级）",
                "把 Win32PrioritySeparation 设为 0x1A，CPU 满载时更偏向当前前台程序。",
                TweakRisk.Advanced, false, true);
            priority.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\PriorityControl", "Win32PrioritySeparation", 26));
            priority.Tip = "BoosterX 的建议是保留 Windows 默认 0x02；只有确认 CPU 满载时前台卡顿，再尝试 0x1A。";
            _all.Add(priority);

            Tweak foreground = New("sys.foreground-focus", TweakCategory.System, "处理器调度", "\uE7C4",
                "前台窗口立即获得焦点",
                "把 ForegroundLockTimeout 设为 0，切换窗口时减少等待。",
                TweakRisk.Advanced, false, true);
            foreground.Add(CuDword("Control Panel\\Desktop", "ForegroundLockTimeout", 0));
            foreground.Tip = "可能让部分弹窗更积极地抢焦点；介意打扰时不要开启。";
            _all.Add(foreground);

            Tweak effects = New("sys.visual-effects", TweakCategory.System, group, "\uE790",
                "关闭系统视觉特效",
                "关闭窗口动画、淡入淡出等效果，让低配机器和老核显更流畅。",
                TweakRisk.Safe, false, false, false);
            effects.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects", "VisualFXSetting", 2));
            effects.Add(CuString("Control Panel\\Desktop\\WindowMetrics", "MinAnimate", "0"));
            effects.RequiresRestart = true;
            effects.Tip = "会牺牲 Windows 自身的动画观感；FapeX PLUS 的界面动画不受影响。";
            _all.Add(effects);

            Tweak transparency = New("sys.transparency", TweakCategory.System, group, "\uE790",
                "关闭 Windows 透明效果",
                "关闭开始菜单和任务栏的亚克力透明，减少 GPU 合成开销。",
                TweakRisk.Safe, false, false, false);
            transparency.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", 0));
            _all.Add(transparency);

            Tweak background = New("sys.background-apps", TweakCategory.System, "后台与存储", "\uE71D",
                "限制后台应用活动",
                "关闭 UWP 应用在后台继续运行，减少闲置时的 CPU 与内存占用。",
                TweakRisk.Safe, false, false, false);
            background.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", 1));
            background.Tip = "邮件、日历等应用可能无法及时后台同步。";
            _all.Add(background);

            Tweak search = New("sys.search-indexing", TweakCategory.System, "后台与存储", "\uE721",
                "搜索索引改为手动",
                "停止 Windows Search 常驻索引，降低机械硬盘和老机器的后台磁盘占用。",
                TweakRisk.Advanced, false, true);
            search.Add(new ServiceChange("WSearch", 3, true));
            search.RequiresRestart = true;
            search.Tip = "会减慢开始菜单文件搜索；SSD 用户通常不需要关闭。";
            _all.Add(search);

            Tweak sysmain = New("sys.sysmain", TweakCategory.System, "后台与存储", "\uE950",
                "SysMain 改为手动",
                "减少预读取服务常驻，适合内存紧张或 SSD 机器。",
                TweakRisk.Advanced, false, true);
            sysmain.Add(new ServiceChange("SysMain", 3, false));
            sysmain.RequiresRestart = true;
            sysmain.Tip = "机械硬盘不建议关闭；若开机变慢请及时恢复。";
            _all.Add(sysmain);

            Tweak ntfs = New("sys.ntfs-last-access", TweakCategory.System, "后台与存储", "\uE8B7",
                "关闭 NTFS 最后访问时间",
                "减少每次读取文件时写回访问时间，降低磁盘写入。",
                TweakRisk.Advanced, false, true);
            ntfs.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsDisableLastAccessUpdate", 1));
            _all.Add(ntfs);

            Tweak dot3 = New("sys.8dot3", TweakCategory.System, "后台与存储", "\uE8B7",
                "禁用 8.3 短文件名（实验性）",
                "新建文件时不再生成 DOS 兼容短名，减少老式目录遍历开销。",
                TweakRisk.Experimental, false, true);
            dot3.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\FileSystem", "NtfsDisable8dot3NameCreation", 1));
            dot3.Tip = "极老的安装程序可能依赖 8.3 短名；普通用户不建议开启。";
            _all.Add(dot3);

            Tweak notifications = New("sys.notifications", TweakCategory.System, "通知与入口", "\uEA8F",
                "关闭系统通知横幅",
                "关闭 Windows 通知弹窗，避免游戏和全屏应用被横幅打断。",
                TweakRisk.Advanced, false, true, false);
            notifications.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications", "ToastEnabled", 0));
            notifications.Tip = "会连同正常提醒一起关闭，按需使用。";
            _all.Add(notifications);

            Tweak widgets = New("sys.widgets", TweakCategory.System, "通知与入口", "\uE8A1",
                "隐藏任务栏小组件",
                "移除任务栏左侧的天气与资讯入口，减少后台内容拉取。",
                TweakRisk.Safe, false, false, false);
            widgets.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarDa", 0));
            _all.Add(widgets);

            Tweak copilot = New("sys.copilot", TweakCategory.System, "通知与入口", "\uE99A",
                "隐藏任务栏 Copilot 按钮",
                "收回任务栏上的 Copilot 入口，保持任务栏干净。",
                TweakRisk.Safe, false, false, false);
            copilot.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowCopilotButton", 0));
            _all.Add(copilot);

            Tweak seconds = New("sys.taskbar-seconds", TweakCategory.System, "通知与入口", "\uE823",
                "任务栏时钟显示秒",
                "在任务栏时钟中显示秒数，方便对时和录制。",
                TweakRisk.Safe, false, false, false);
            seconds.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowSecondsInSystemClock", 1));
            _all.Add(seconds);

            Tweak edge = New("sys.edge-preload", TweakCategory.System, "后台与存储", "\uE774",
                "关闭 Edge 预启动与启动加速",
                "阻止 Edge 在后台预加载，减少开机后的常驻进程。",
                TweakRisk.Advanced, false, true);
            edge.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Edge", "AllowPrelaunch", 0));
            edge.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Edge", "AllowStartupBoost", 0));
            edge.Tip = "应用后需要完全退出 Edge 再重新打开；不影响正常浏览。";
            _all.Add(edge);
        }

        private void BuildGaming()
        {
            const string group = "游戏模式与录制";
            const string icon = "\uE7FC";

            Tweak mode = New("game.mode", TweakCategory.Gaming, group, icon,
                "开启 Windows 游戏模式",
                "游戏运行时优先分配 CPU/GPU 资源，并减少部分后台活动干扰。",
                TweakRisk.Safe, true, false, false);
            mode.Add(CuDword("Software\\Microsoft\\GameBar", "AutoGameModeEnabled", 1));
            mode.Add(CuDword("Software\\Microsoft\\GameBar", "AllowAutoGameMode", 1));
            _all.Add(mode);

            Tweak dvr = New("game.dvr", TweakCategory.Gaming, group, icon,
                "关闭后台录制（Game DVR）",
                "关闭 Xbox 后台录制与历史捕获，避免编码器占用 GPU 和磁盘。",
                TweakRisk.Safe, true, false, false);
            dvr.Add(CuDword("System\\GameConfigStore", "GameDVR_Enabled", 0));
            dvr.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", 0));
            dvr.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "HistoricalCaptureEnabled", 0));
            dvr.Tip = "需要录屏时请使用 OBS 等专用工具，或撤销此项。";
            _all.Add(dvr);

            Tweak gamebar = New("game.bar", TweakCategory.Gaming, group, icon,
                "关闭 Game Bar 启动面板",
                "禁止 Win+G 面板在启动时弹出，同时关闭 Xbox Game Bar 的后台入口。",
                TweakRisk.Advanced, false, true, false);
            gamebar.Add(CuDword("Software\\Microsoft\\GameBar", "ShowStartupPanel", 0));
            gamebar.Add(CuDword("Software\\Microsoft\\GameBar", "UseNexusForGameBarEnabled", 0));
            gamebar.Tip = "Win+G 仍可能被其他组件调用；需要截图/录屏时建议保留。";
            _all.Add(gamebar);

            Tweak hags = New("game.hags", TweakCategory.Gaming, "图形与调度", "\uE7F8",
                "硬件加速 GPU 计划（HAGS）",
                "让 GPU 自行管理显存调度，部分现代显卡上能改善帧时间稳定性。",
                TweakRisk.Advanced, false, true);
            hags.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", 2));
            hags.RequiresRestart = true;
            hags.Tip = "需要 WDDM 2.7+ 与支持的显卡；若出现闪烁、掉帧或黑屏，请立即撤销并重启。";
            _all.Add(hags);

            Tweak mmcss = New("game.mmcss", TweakCategory.Gaming, "图形与调度", "\uE9D9",
                "提升游戏线程多媒体优先级",
                "调整 MMCSS 的游戏任务配置，让游戏线程获得更高的调度优先级。",
                TweakRisk.Advanced, false, true);
            const string games = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games";
            mmcss.Add(LmDword(games, "GPU Priority", 8));
            mmcss.Add(LmDword(games, "Priority", 6));
            mmcss.Add(LmString(games, "Scheduling Category", "High"));
            mmcss.Add(LmString(games, "SFIO Priority", "High"));
            _all.Add(mmcss);

            Tweak throttle = New("game.network-throttling", TweakCategory.Gaming, "图形与调度", "\uE968",
                "解除多媒体网络限流（高级）",
                "关闭 Windows 为多媒体保留的网络节流，并降低后台保留的 CPU 配额。",
                TweakRisk.Advanced, false, true);
            const string profile = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile";
            throttle.Add(LmDword(profile, "NetworkThrottlingIndex", -1));
            throttle.Add(LmDword(profile, "SystemResponsiveness", 10));
            throttle.Tip = "BoosterX 已将 SystemResponsiveness 标记为旧项；可能影响音视频播放，按需开启。";
            _all.Add(throttle);

            Tweak fso = New("game.fso", TweakCategory.Gaming, "图形与调度", "\uE740",
                "全局关闭全屏优化（实验性）",
                "强制部分游戏走传统独占全屏路径，仅在特定游戏出现帧时间尖刺时尝试。",
                TweakRisk.Experimental, false, true);
            fso.Add(CuDword("System\\GameConfigStore", "GameDVR_FSEBehaviorMode", 2));
            fso.Add(CuDword("System\\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1));
            fso.Add(CuDword("System\\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1));
            fso.Add(CuDword("System\\GameConfigStore", "GameDVR_EFSEFeatureFlags", 0));
            fso.RequiresRestart = true;
            fso.Tip = "BoosterX 与实测都建议默认保留 FSO；全局关闭可能破坏 Alt+Tab、HDR、VRR 和叠加层。";
            _all.Add(fso);

            Tweak timer = New("game.timer-resolution", TweakCategory.Gaming, "输入与计时", "\uE916",
                "允许全局高精度计时器（实验性）",
                "允许应用请求更高的系统计时器分辨率，部分竞技游戏输入更稳定。",
                TweakRisk.Experimental, false, true);
            timer.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel", "GlobalTimerResolutionRequests", 1));
            timer.RequiresRestart = true;
            timer.Tip = "会增加待机功耗与发热；对帧率没有保证，笔记本不建议常开。";
            _all.Add(timer);

            Tweak powerThrottle = New("game.power-throttling", TweakCategory.Gaming, "输入与计时", "\uE945",
                "关闭进程节能节流（实验性）",
                "禁止 Windows 对后台/前台进程进行 Power Throttling，减少降频造成的微卡顿。",
                TweakRisk.Experimental, false, true);
            powerThrottle.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling", "PowerThrottlingOff", 1));
            powerThrottle.RequiresRestart = true;
            powerThrottle.Tip = "会明显增加功耗和温度；仅建议插电台式机短时测试。";
            _all.Add(powerThrottle);
        }

        private void BuildMouse()
        {
            const string group = "指针精度";
            const string icon = "\uE962";

            Tweak accel = New("mouse.acceleration", TweakCategory.Mouse, group, icon,
                "关闭鼠标加速（增强指针精度）",
                "把 MouseSpeed 与两级阈值归零，让同样物理位移始终对应同样光标距离。",
                TweakRisk.Safe, true, false, false);
            accel.Add(CuString("Control Panel\\Mouse", "MouseSpeed", "0"));
            accel.Add(CuString("Control Panel\\Mouse", "MouseThreshold1", "0"));
            accel.Add(CuString("Control Panel\\Mouse", "MouseThreshold2", "0"));
            accel.Tip = "使用 Raw Input 的竞技游戏可能不受此设置影响；桌面和非 Raw 应用会明显更线性。";
            _all.Add(accel);

            Tweak sensitivity = New("mouse.sensitivity", TweakCategory.Mouse, group, icon,
                "指针速度固定为 6/11",
                "把 Windows 指针速度设为 10（6/11 档），避免系统层缩放带来的插值。",
                TweakRisk.Safe, true, false, false);
            sensitivity.Add(CuString("Control Panel\\Mouse", "MouseSensitivity", "10"));
            sensitivity.Tip = "建议在游戏内调整灵敏度，而不是继续拉高 Windows 指针速度。";
            _all.Add(sensitivity);

            Tweak trails = New("mouse.trails", TweakCategory.Mouse, group, icon,
                "关闭鼠标指针轨迹",
                "清除指针拖影，减少旧式轨迹渲染带来的额外绘制。",
                TweakRisk.Safe, true, false, false);
            trails.Add(CuString("Control Panel\\Mouse", "MouseTrails", "0"));
            _all.Add(trails);

            Tweak snap = New("mouse.snap", TweakCategory.Mouse, group, icon,
                "关闭“自动移动到默认按钮”",
                "防止指针在对话框弹出时被系统吸到默认按钮，减少误操作。",
                TweakRisk.Safe, true, false, false);
            snap.Add(CuString("Control Panel\\Mouse", "SnapToDefaultButton", "0"));
            _all.Add(snap);

            Tweak swap = New("mouse.swap", TweakCategory.Mouse, "手感与辅助", "\uE7C4",
                "恢复右手主键布局",
                "确保左右键没有互换，避免接手别人电脑时的反直觉操作。",
                TweakRisk.Safe, false, false, false);
            swap.Add(CuString("Control Panel\\Mouse", "SwapMouseButtons", "0"));
            _all.Add(swap);

            Tweak hover = New("mouse.hover-time", TweakCategory.Mouse, "手感与辅助", "\uE916",
                "缩短悬停提示延迟",
                "把 MouseHoverTime 从 400ms 降到 10ms，工具栏提示与悬停菜单更快出现。",
                TweakRisk.Safe, true, false, false);
            hover.Add(CuString("Control Panel\\Mouse", "MouseHoverTime", "10"));
            _all.Add(hover);

            Tweak raw = New("mouse.raw-throttle", TweakCategory.Mouse, "输入链路", "\uE968",
                "降低后台 Raw Input 事件频率（Win11）",
                "让后台程序接收鼠标原始输入的频率降到约 50–60Hz，前台游戏仍保持完整频率。",
                TweakRisk.Advanced, false, true, false);
            raw.Add(CuDword("Control Panel\\Mouse", "RawMouseThrottleEnabled", 1));
            raw.Add(CuDword("Control Panel\\Mouse", "RawMouseThrottleDuration", 20));
            raw.Tip = "来自 BoosterX 2026 新项，Windows 11 22H2+ 才支持；后台高频热键或鼠标可视化可能变钝。";
            _all.Add(raw);

            Tweak drag = New("mouse.drag-full-windows", TweakCategory.Mouse, "手感与辅助", "\uE7C4",
                "拖动时显示窗口内容",
                "保持拖动窗口时实时渲染内容，避免只剩边框轮廓的割裂感。",
                TweakRisk.Safe, false, false, false);
            drag.Add(CuString("Control Panel\\Desktop", "DragFullWindows", "1"));
            _all.Add(drag);
        }

        private void BuildNetwork()
        {
            const string group = "延迟与吞吐";
            const string icon = "\uE968";

            Tweak throttle = New("net.throttling", TweakCategory.Network, group, icon,
                "解除 Windows 网络节流（高级）",
                "关闭为多媒体应用保留的 10ms 网络节流，并降低后台 CPU 保留。",
                TweakRisk.Advanced, false, true);
            const string profile = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile";
            throttle.Add(LmDword(profile, "NetworkThrottlingIndex", -1));
            throttle.Add(LmDword(profile, "SystemResponsiveness", 10));
            throttle.Tip = "BoosterX 已将该项列为旧调整；部分机器可能影响音视频同步，建议先测试再保留。";
            _all.Add(throttle);

            Tweak nagle = New("net.nagle", TweakCategory.Network, "延迟与吞吐", "\uE968",
                "关闭 TCP Nagle 合包（高级）",
                "为所有网络接口写入 TcpAckFrequency=1 与 TCPNoDelay=1，降低小包游戏的等待。",
                TweakRisk.Advanced, false, true);
            CommandChange nagleCmd = new CommandChange("关闭 TCP Nagle");
            nagleCmd.PowerShell =
                "$base='HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces'; " +
                "Get-ChildItem $base -ErrorAction SilentlyContinue | ForEach-Object { " +
                "New-ItemProperty -Path $_.PSPath -Name TcpAckFrequency -Value 1 -PropertyType DWord -Force | Out-Null; " +
                "New-ItemProperty -Path $_.PSPath -Name TCPNoDelay -Value 1 -PropertyType DWord -Force | Out-Null }";
            nagleCmd.RevertPowerShell =
                "$base='HKLM:\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces'; " +
                "Get-ChildItem $base -ErrorAction SilentlyContinue | ForEach-Object { " +
                "Remove-ItemProperty -Path $_.PSPath -Name TcpAckFrequency -ErrorAction SilentlyContinue; " +
                "Remove-ItemProperty -Path $_.PSPath -Name TCPNoDelay -ErrorAction SilentlyContinue }";
            nagle.Add(nagleCmd);
            nagle.RequiresRestart = true;
            nagle.Tip = "会增加小包数量和 CPU 开销；对下载速度没有帮助，只在延迟敏感游戏里按需尝试。";
            _all.Add(nagle);

            Tweak autotuning = New("net.autotuning", TweakCategory.Network, group, icon,
                "TCP 接收窗口自动调优",
                "把 TCP autotuning 恢复为 normal，避免被第三方“优化软件”改成受限模式。",
                TweakRisk.Advanced, false, true);
            CommandChange auto = new CommandChange("设置 TCP autotuning");
            auto.Cmd = "netsh int tcp set global autotuninglevel=normal";
            auto.RevertCmd = "netsh int tcp set global autotuninglevel=normal";
            autotuning.Add(auto);
            autotuning.Tip = "这是 Windows 默认值；若你的网络曾被改成 disabled，可恢复到正常自适应。";
            _all.Add(autotuning);

            Tweak rss = New("net.rss", TweakCategory.Network, group, icon,
                "启用 RSS 多核网络处理",
                "让网卡中断分散到多个 CPU 核心，提升高带宽场景下的处理能力。",
                TweakRisk.Advanced, false, true);
            CommandChange rssCmd = new CommandChange("启用 RSS");
            rssCmd.Cmd = "netsh int tcp set global rss=enabled";
            rssCmd.RevertCmd = "netsh int tcp set global rss=enabled";
            rss.Add(rssCmd);
            rss.Tip = "RSS 默认通常已开启；部分老网卡驱动不支持时命令会返回提示。";
            _all.Add(rss);

            Tweak llmnr = New("net.llmnr", TweakCategory.Network, "安全与发现", "\uE72E",
                "关闭 LLMNR 名称解析（安全）",
                "减少局域网广播名称解析，降低被欺骗攻击面。",
                TweakRisk.Advanced, false, true);
            llmnr.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows NT\\DNSClient", "EnableMulticast", 0));
            llmnr.Tip = "可能影响极老的局域网设备发现；现代 Windows 网络一般不受影响。";
            _all.Add(llmnr);

            Tweak doCache = New("net.delivery-optimization", TweakCategory.Network, "安全与发现", "\uE896",
                "限制传递优化为局域网",
                "阻止 Windows 更新从互联网其他电脑拉取内容，只使用局域网源。",
                TweakRisk.Advanced, false, true);
            doCache.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", "DODownloadMode", 1));
            doCache.Tip = "会降低部分更新下载的峰值速度，但减少后台上传。";
            _all.Add(doCache);
        }

        private void BuildPrivacy()
        {
            const string group = "诊断与广告";
            const string icon = "\uE72E";

            Tweak telemetry = New("privacy.telemetry", TweakCategory.Privacy, group, icon,
                "限制诊断数据为最低级别",
                "将遥测策略设为 Security/最低，并停用 Connected User Experiences 服务。",
                TweakRisk.Advanced, false, true);
            telemetry.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection", "AllowTelemetry", 0));
            telemetry.Add(new ServiceChange("DiagTrack", 4, true));
            telemetry.Add(new ServiceChange("dmwappushservice", 4, true));
            telemetry.RequiresRestart = true;
            telemetry.Tip = "Windows 家庭版可能忽略策略，但停用服务仍然有效；不会影响 Windows 更新。";
            _all.Add(telemetry);

            Tweak ad = New("privacy.advertising-id", TweakCategory.Privacy, group, icon,
                "关闭广告 ID",
                "禁止应用使用广告标识符做个性化投放。",
                TweakRisk.Safe, true, false, false);
            ad.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled", 0));
            _all.Add(ad);

            Tweak history = New("privacy.activity-history", TweakCategory.Privacy, group, icon,
                "关闭活动历史记录",
                "停止收集本机活动并禁止上传到微软账户。",
                TweakRisk.Safe, true, false);
            history.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\System", "PublishUserActivities", 0));
            history.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\System", "UploadUserActivities", 0));
            _all.Add(history);

            Tweak feedback = New("privacy.feedback", TweakCategory.Privacy, group, icon,
                "关闭反馈请求",
                "不再弹出“告诉我们你的想法”等反馈提示。",
                TweakRisk.Safe, true, false, false);
            feedback.Add(CuDword("Software\\Microsoft\\Siuf\\Rules", "NumberOfSIUFInPeriod", 0));
            feedback.Tip = "不会影响系统错误上报，仅关闭主动反馈邀请。";
            _all.Add(feedback);

            Tweak tips = New("privacy.tips", TweakCategory.Privacy, group, icon,
                "关闭推荐与使用提示",
                "关闭开始菜单和设置里的建议、软文卡片和“技巧”内容。",
                TweakRisk.Safe, true, false, false);
            const string cdm = "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager";
            tips.Add(CuDword(cdm, "SubscribedContent-338389Enabled", 0));
            tips.Add(CuDword(cdm, "SoftLandingEnabled", 0));
            tips.Add(CuDword(cdm, "SystemPaneSuggestionsEnabled", 0));
            _all.Add(tips);

            Tweak web = New("privacy.web-search", TweakCategory.Privacy, "系统入口", "\uE721",
                "关闭开始菜单网络搜索",
                "不在开始菜单中展示 Bing 网页结果，只保留本地应用与文件。",
                TweakRisk.Safe, false, false, false);
            web.Add(CuDword("Software\\Policies\\Microsoft\\Windows\\Explorer", "DisableSearchBoxSuggestions", 1));
            _all.Add(web);

            Tweak cortana = New("privacy.cortana", TweakCategory.Privacy, "系统入口", "\uE99A",
                "禁用 Cortana 策略",
                "关闭 Cortana 以及相关语音助手入口。",
                TweakRisk.Advanced, false, true);
            cortana.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search", "AllowCortana", 0));
            _all.Add(cortana);

            Tweak location = New("privacy.location", TweakCategory.Privacy, "系统入口", "\uE81D",
                "关闭系统定位",
                "禁止 Windows 定位服务向应用提供位置。",
                TweakRisk.Advanced, false, true);
            location.Add(LmDword("SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors", "DisableLocation", 1));
            location.Tip = "天气、地图等依赖定位的应用需要手动选择城市。";
            _all.Add(location);

            Tweak recent = New("privacy.recent-docs", TweakCategory.Privacy, "系统入口", "\uE81C",
                "减少最近使用记录",
                "停止在开始菜单记录最近打开的程序和文档。",
                TweakRisk.Safe, false, false, false);
            recent.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_TrackProgs", 0));
            recent.Add(CuDword("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_TrackDocs", 0));
            _all.Add(recent);

            Tweak wer = New("privacy.wer", TweakCategory.Privacy, "系统入口", "\uE7BA",
                "关闭 Windows 错误报告",
                "禁止崩溃时生成并上传错误报告转储。",
                TweakRisk.Advanced, false, true);
            wer.Add(LmDword("SOFTWARE\\Microsoft\\Windows\\Windows Error Reporting", "Disabled", 1));
            wer.Tip = "排障时建议临时恢复，否则无法生成 WER 日志。";
            _all.Add(wer);
        }

        private void BuildPower()
        {
            const string group = "电源计划";
            const string icon = "\uE83F";

            Tweak high = New("power.high-performance", TweakCategory.Power, group, icon,
                "切换到高性能电源计划",
                "使用 Windows 自带高性能计划，插电时减少核心停泊和频率降档。",
                TweakRisk.Advanced, false, true);
            CommandChange highCmd = new CommandChange("切换高性能电源计划");
            highCmd.Cmd = "powercfg /setactive SCHEME_MIN";
            highCmd.RevertCmd = "powercfg /setactive SCHEME_BALANCED";
            high.Add(highCmd);
            high.Tip = "笔记本会明显增加发热和耗电；BoosterX 建议只在插电台式机或诊断卡顿时使用。";
            _all.Add(high);

            Tweak ultimate = New("power.ultimate", TweakCategory.Power, group, icon,
                "创建并启用卓越性能计划",
                "复制 Windows 隐藏的卓越性能方案，进一步降低延迟敏感负载的节能干预。",
                TweakRisk.Experimental, false, true);
            CommandChange ultimateCmd = new CommandChange("启用卓越性能电源计划");
            ultimateCmd.PowerShell =
                "$out = powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 2>$null; " +
                "if ($out) { $m=[regex]::Match(($out -join ' '),'[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}'); " +
                "if ($m.Success) { powercfg /setactive $m.Value } else { powercfg /setactive SCHEME_MIN } } else { powercfg /setactive SCHEME_MIN }";
            ultimateCmd.RevertCmd = "powercfg /setactive SCHEME_BALANCED";
            ultimate.Add(ultimateCmd);
            ultimate.Tip = "会显著提高空闲功耗；不少现代 CPU 上收益在误差范围内，建议对比 1% low 后再决定。";
            _all.Add(ultimate);

            Tweak usb = New("power.usb-suspend", TweakCategory.Power, "设备与处理器", "\uE945",
                "关闭 USB 选择性暂停（插电）",
                "阻止 USB 控制器在空闲时休眠，降低鼠标/键盘唤醒延迟。",
                TweakRisk.Advanced, false, true);
            CommandChange usbCmd = new CommandChange("关闭 USB 选择性暂停");
            usbCmd.Cmd = "powercfg /setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0 && powercfg /setactive SCHEME_CURRENT";
            usbCmd.RevertCmd = "powercfg /setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1 && powercfg /setactive SCHEME_CURRENT";
            usb.Add(usbCmd);
            usb.Tip = "仅影响交流电模式；可能小幅增加待机功耗，笔记本电池模式不变。";
            _all.Add(usb);

            Tweak pcie = New("power.pcie-aspm", TweakCategory.Power, "设备与处理器", "\uE950",
                "关闭 PCIe 链路省电（插电）",
                "减少显卡与 NVMe 的 PCIe ASPM 链路唤醒，改善部分平台的微卡顿。",
                TweakRisk.Advanced, false, true);
            CommandChange pcieCmd = new CommandChange("关闭 PCIe ASPM");
            pcieCmd.Cmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0 && powercfg /setactive SCHEME_CURRENT";
            pcieCmd.RevertCmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 2 && powercfg /setactive SCHEME_CURRENT";
            pcie.Add(pcieCmd);
            pcie.Tip = "SSD 和显卡温度可能略升；若出现睡眠唤醒异常请恢复。";
            _all.Add(pcie);

            Tweak parking = New("power.core-parking", TweakCategory.Power, "设备与处理器", "\uE950",
                "关闭 CPU 核心停泊（插电）",
                "让所有核心保持可调度，减少从停泊状态唤醒造成的帧时间抖动。",
                TweakRisk.Advanced, false, true);
            CommandChange parkingCmd = new CommandChange("关闭核心停泊");
            parkingCmd.Cmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 100 && powercfg /setactive SCHEME_CURRENT";
            parkingCmd.RevertCmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 5 && powercfg /setactive SCHEME_CURRENT";
            parking.Add(parkingCmd);
            parking.Tip = "会提高空闲功耗；现代 CPU 上收益因平台而异。";
            _all.Add(parking);

            Tweak fast = New("power.fast-startup", TweakCategory.Power, "启动与休眠", "\uE7E8",
                "关闭快速启动",
                "避免混合关机状态导致的驱动/更新异常，也让每次关机更干净。",
                TweakRisk.Advanced, false, true);
            fast.Add(LmDword("SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power", "HiberbootEnabled", 0));
            fast.RequiresRestart = true;
            fast.Tip = "开机可能慢几秒；如果双系统、外接显卡或驱动更新异常，建议关闭。";
            _all.Add(fast);

            Tweak hibernate = New("power.hibernate-off", TweakCategory.Power, "启动与休眠", "\uE7E8",
                "关闭休眠并释放 hiberfil.sys",
                "关闭休眠功能，回收与内存等大的系统盘空间。",
                TweakRisk.Advanced, false, true);
            CommandChange hib = new CommandChange("关闭休眠");
            hib.Cmd = "powercfg /hibernate off";
            hib.RevertCmd = "powercfg /hibernate on";
            hibernate.Add(hib);
            hibernate.Tip = "会同时禁用快速启动；需要休眠时再恢复。";
            _all.Add(hibernate);

            Tweak disk = New("power.disk-timeout", TweakCategory.Power, "启动与休眠", "\uE8B7",
                "延长硬盘休眠等待（插电）",
                "把插电时磁盘关闭时间设为 20 分钟，减少频繁启停造成的卡顿。",
                TweakRisk.Advanced, false, true);
            CommandChange diskCmd = new CommandChange("延长磁盘休眠时间");
            diskCmd.Cmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_DISK DISKIDLE 1200 && powercfg /setactive SCHEME_CURRENT";
            diskCmd.RevertCmd = "powercfg /setacvalueindex SCHEME_CURRENT SUB_DISK DISKIDLE 1200 && powercfg /setactive SCHEME_CURRENT";
            disk.Add(diskCmd);
            disk.Tip = "对 SSD 无影响，主要照顾机械硬盘。";
            _all.Add(disk);
        }
    }
}
