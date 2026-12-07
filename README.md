# FapeX PLUS

> 面向 Windows 10 / 11 的可回滚系统性能调校工具。UI 重做、字号加大、动画可调，所有 PRO 功能默认解锁。

## 怎么启动

1. 打开本文件夹。
2. 双击根目录的 **`FapeX PLUS.exe`**。
3. Windows 会弹出 UAC 管理员权限请求，点击“是”。优化系统服务、注册表需要管理员权限。
4. 如果 Windows SmartScreen 提示“已保护你的电脑”：
   - 点击“更多信息”；
   - 点击“仍要运行”。
   - 这是未购买代码签名证书的本地工具都会遇到的情况，不是病毒提示。

启动后建议先看 **避坑指南**，再决定要不要开进阶项。所有优化都不会自动执行。

## 数据与回滚

程序采用便携式数据目录，首次运行会在 exe 同目录创建：

```text
FapeXData/
├─ Backup/          # 逐项注册表/服务原始快照 + 注册表 .reg 导出
├─ Logs/            # 本地日志
├─ Reports/         # 系统报告、电池报告
├─ Cache/
└─ settings.xml     # 外观、字号、动画等设置
```

如果你把 exe 放在不可写目录（例如 `Program Files`），程序会自动回退到
`%LocalAppData%\FapeX PLUS`，不会因为权限问题崩溃。

### 怎么撤销

- 单项撤销：在对应功能页，把开关关掉。程序会按原始快照精确恢复。
- 全部撤销：**工具箱 → 内存与还原 → 恢复全部优化**。
- 服务页也有 **恢复** 按钮，只恢复通过 FapeX 改过的服务启动类型。
- 额外保险：工具箱 → **创建还原点**；或设置页 → **创建还原点**。
- 备份目录可以直接打开：工具箱底部 **打开备份文件夹**。

> 先备份，再改动。FapeX 不靠猜 Windows 默认值，而是读取修改前的真实值。

## 已实现功能

### 优化项目（57 项，逐项开关 + 快照）

| 分类 | 数量 | 代表功能 |
| --- | ---: | --- |
| 系统优化 | 16 | 菜单延迟、启动排队、前台调度、视觉特效、后台应用、搜索索引、SysMain、NTFS、Edge 预加载、任务栏入口 |
| 游戏与图形 | 9 | 游戏模式、Game DVR、Game Bar、HAGS、MMCSS、网络限流、FSO（实验）、计时器、Power Throttling |
| 鼠标与输入 | 8 | 关闭鼠标加速、6/11 指针速度、指针轨迹、悬停延迟、自动跳默认按钮、Raw Input 后台节流 |
| 网络优化 | 6 | TCP 自动调优、Nagle、RSS、网络限流、LLMNR、传递优化 |
| 隐私与安全 | 10 | 遥测、广告 ID、活动历史、反馈、推荐内容、网络搜索、Cortana、定位、最近记录、WER |
| 电源与性能 | 8 | 高性能/卓越性能、USB 选择性暂停、PCIe ASPM、核心停泊、快速启动、休眠、磁盘休眠 |

### 其他模块

- **一键优化**：日常轻量 / 电竞竞技 / 极致性能 / 安静办公，四套方案，逐项备份。
- **清理空间**：临时文件、系统临时文件、缩略图、错误报告、D3D 缓存、Prefetch（进阶）、回收站、DNS。
- **服务与启动**：10 个可管理服务，启动类型调整；启动项启用/禁用（StartupApproved，不删除项目）。
- **工具箱**：进程优先级、内存整理、DNS 延迟测试、系统报告、电池报告、右键菜单工具、常用 Windows 工具、系统还原点、全部恢复。
- **外观**：深色/明亮、4 套强调色、字号 90%–130%、动画 关闭/轻柔/丰富。
- **避坑指南**：把 BoosterX 官方说明与 B站实测结论整理成“能做/不能做”的清单。
- **PRO**：页面上的 PRO 标记全部可用，不需要额外解锁。

## 安全边界（刻意不做的事）

- 不关闭 Microsoft Defender、防火墙、Windows Update。
- 不删除系统还原点、不批量卸载应用、不删除个人文件。
- 不提供“把鼠标事件队列改小”的开关。BoosterX 已把 `MouseDataQueueSize` 标为过时：改小不会降低延迟，反而可能丢事件。
- 全局 FSO 关闭标为实验性，默认隐藏，必须开启专家模式并二次确认。
- 不保证 FPS 提升。是否有效取决于硬件、驱动、游戏引擎和输入路径，建议对比 1% low 与帧时间，而不是只看平均帧率。

## 项目结构

```text
FapeX PLUS/
├─ FapeX PLUS.exe          # 成品，双击即用（根目录）
├─ 启动说明.txt
├─ README.md
├─ assets/                 # logo.png / logo.ico
├─ src/FapeXPlus/          # C# 源码、运行时 XAML
├─ scripts/                # 构建、图标生成脚本
├─ docs/                   # 功能清单、回滚与安全说明
├─ backups/bin/            # 每次发布前的旧 exe 备份
└─ FapeXData/              # 首次运行后生成（设置、日志、回滚备份）
```

## 重新编译

不需要安装 .NET SDK。Windows 10/11 自带 .NET Framework 4.8 和 C# 编译器。

```powershell
# 在项目根目录
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

- 测试版（不请求管理员）：`.\scripts\build.ps1 -TestMode`
- 仅编译、不发布到根目录：`.\scripts\build.ps1 -NoPublish`
- 构建目录自动使用无空格路径，避免系统自带 csc 的 Win32 资源临时文件问题。
- 每次发布前旧 exe 会备份到 `backups/bin/`。

## 参考与说明

- [BoosterX 官方 Wiki（简体中文）](https://wiki.boosterx.org/zh-cn/)
- [B站：BoosterX 亲测优化指南](https://www.bilibili.com/video/BV1yraR6CEXy)
- 本项目是独立实现，不包含 BoosterX 的代码或资源；功能设计参考公开资料与 Windows 官方文档。
- 系统优化存在硬件/驱动差异，请以自己的实测结果为准。使用前建议创建还原点。
