using System;
using System.Collections.Generic;
using System.Linq;
using FapeXPlus.Models;

namespace FapeXPlus.Services
{
    public sealed class ServiceCatalog
    {
        public IList<ManagedService> Load()
        {
            List<ManagedService> list = new List<ManagedService>();
            Add(list, "DiagTrack", "连接用户体验和遥测", "Windows 诊断遥测服务；不需要诊断数据时可停用。", 4, 2, TweakRisk.Advanced);
            Add(list, "dmwappushservice", "设备管理 WAP 推送", "移动设备管理推送服务；普通个人电脑通常不需要。", 4, 3, TweakRisk.Advanced);
            Add(list, "MapsBroker", "下载的地图管理器", "为离线地图提供后台更新；不用离线地图可设为手动。", 3, 3, TweakRisk.Safe);
            Add(list, "WSearch", "Windows Search", "文件索引与搜索；机械硬盘或低配机器可设为手动。", 3, 2, TweakRisk.Advanced);
            Add(list, "SysMain", "SysMain（Superfetch）", "预读取常用程序；SSD 或内存紧张机器可设为手动。", 3, 2, TweakRisk.Advanced);
            Add(list, "Spooler", "Print Spooler", "打印后台处理；没有打印机时可设为手动，需要时再开。", 3, 2, TweakRisk.Advanced);
            Add(list, "Fax", "传真", "传统传真服务；绝大多数用户不需要。", 4, 3, TweakRisk.Safe);
            Add(list, "RemoteRegistry", "远程注册表", "允许远程修改注册表；出于安全考虑建议保持禁用。", 4, 4, TweakRisk.Safe);
            Add(list, "RetailDemo", "零售演示模式", "商店展示机使用的演示服务；个人电脑不需要。", 4, 3, TweakRisk.Safe);
            Add(list, "WMPNetworkSvc", "WMP 网络共享", "Windows Media Player 媒体共享；不用媒体共享可禁用。", 4, 3, TweakRisk.Advanced);

            foreach (ManagedService service in list)
            {
                service.CurrentStart = ServiceManager.GetStart(service.Name);
                service.Running = ServiceManager.IsRunning(service.Name);
            }

            return list;
        }

        private static void Add(List<ManagedService> list, string name, string display, string description,
            int recommended, int def, TweakRisk risk)
        {
            ManagedService item = new ManagedService();
            item.Name = name;
            item.DisplayName = display;
            item.Description = description;
            item.RecommendedStart = recommended;
            item.DefaultStart = def;
            item.Risk = risk;
            item.Selected = false;
            list.Add(item);
        }

        public Tweak CreateTweak(ManagedService service)
        {
            Tweak tweak = new Tweak();
            tweak.Id = "service." + service.Name;
            tweak.Name = "服务：" + service.DisplayName;
            tweak.Description = "将 " + service.Name + " 的启动类型调整为 " + service.RecommendedLabel + "。";
            tweak.Category = TweakCategory.System;
            tweak.Group = "服务优化";
            tweak.Risk = service.Risk;
            tweak.RequiresAdmin = true;
            tweak.RequiresRestart = true;
            tweak.Services.Add(new ServiceChange(service.Name, service.RecommendedStart,
                service.RecommendedStart == 4));
            return tweak;
        }
    }
}
