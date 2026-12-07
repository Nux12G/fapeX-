<p align="center">
  <img src="assets/logo.png" width="112" alt="FapeX PLUS logo" />
</p>

<h1 align="center">FapeX PLUS</h1>

<p align="center">
  <b>给 Windows 10 / 11 做一次可回滚的减负调校</b><br />
  不用懂注册表，点几下就能优化；每一项先备份，不满意可以恢复。
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-4F8CFF" />
  <img alt=".NET Framework" src="https://img.shields.io/badge/.NET%20Framework-4.8-7B61FF" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-3DDC97" />
  <a href="https://github.com/Nux12G/fapeX-/actions/workflows/build.yml">
    <img alt="Build" src="https://github.com/Nux12G/fapeX-/actions/workflows/build.yml/badge.svg" />
  </a>
</p>

<p align="center">
  <a href="https://github.com/Nux12G/fapeX-/releases">下载最新版</a> ·
  <a href="DOWNLOAD.md">下载与签名说明</a> ·
  <a href="docs/功能清单.md">功能清单</a> ·
  <a href="docs/风险与后果.md">风险与后果</a> ·
  <a href="docs/Windows拦截与解除说明.md">Windows 拦截说明</a> ·
  <a href="PRIVACY.md">隐私</a> ·
  <a href="https://github.com/Nux12G/fapeX-/issues">反馈问题</a>
</p>

> **FapeX PLUS is a free, reversible Windows 10/11 tuning utility for people who don't want to edit the registry by hand.** Every change is backed up and can be reverted. No telemetry, no ads, no bundled software.

## 为什么做这个

网上的“优化教程”通常有两个问题：

- 只告诉你改什么，不告诉你**怎么退**；
- 对小白不友好，改坏系统后很难恢复。

FapeX PLUS 的做法是：

- **先备份，再修改**：注册表/服务读取修改前的真实值，保存快照；
- **逐项开关**：不搞不可见的黑盒优化；
- **可一键恢复**：单项撤销或恢复全部；
- **全中文、大字号、深色 UI**：给不想折腾的人用；
- **完全免费**：没有 PRO 付费墙、广告或捆绑。

## 功能

### 57 项可回滚优化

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
- **服务与启动**：服务启动类型调整；启动项启用/禁用；启动项建议检测，一键禁用更新器/后台助手，自动避开安全、驱动、音频、输入和反作弊项。
- **NVIDIA 一键优化（Windows 侧）**：检测 N 卡/驱动，应用游戏模式、关闭 Game DVR、开启 HAGS，并为选中的游戏设置 Windows 高性能 GPU 偏好。
- **NVIDIA 控制面板向导**：快捷打开控制面板/NVIDIA App，提供电源模式、低延迟、垂直同步、限帧、高性能 GPU 等半自动设置清单，可复制。
- **游戏内存守护（仅限单机游戏）**：指定游戏后监控内存压力；默认只提醒；检测到反作弊进程会自动暂停；不碰游戏、反作弊和系统关键进程。
- **工具箱**：进程优先级、内存整理、DNS 延迟测试、系统报告、电池报告、右键菜单工具、常用 Windows 工具、系统还原点、全部恢复。
- **外观**：深色/明亮、4 套强调色、字号 90%–130%、动画关闭/轻柔/丰富。
- **避坑指南**：把公开资料和作者实测整理成“能做/不能做”的清单。

## 安全边界

刻意不做的事：

- 不关闭 Microsoft Defender、防火墙、Windows Update；
- 不删除系统还原点、不批量卸载应用、不删除个人文件；
- 不提供“把鼠标事件队列改小”的开关；
- 不注入游戏、不读写游戏内存、不做宏；
- 不保证 FPS 提升，效果取决于硬件、驱动、游戏引擎和输入路径；
- 游戏内存守护仅限单机游戏，遇到反作弊会自动暂停。

> 系统优化有风险。首次使用建议先创建系统还原点，并逐项测试。详见 [风险与后果](docs/风险与后果.md)。

## 下载与使用

1. 打开 [Releases](https://github.com/Nux12G/fapeX-/releases) 下载最新版；
2. 完整解压 ZIP，不要直接在压缩包里运行；
3. 双击 `FapeX PLUS.exe`，UAC 选择“是”；
4. 如果被 Windows 拦截，先看 [Windows 拦截与解除说明](docs/Windows拦截与解除说明.md)。

> 当前构建未购买商业代码签名证书。SmartScreen/智能应用控制可能提示；**关闭智能应用控制不可逆**，请先阅读说明再决定。

## 从源码构建

不需要安装 .NET SDK。Windows 10/11 自带 .NET Framework 4.8 和 C# 编译器。

```powershell
git clone https://github.com/Nux12G/fapeX-.git
cd fapeX-
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

可选参数：

- 测试版（不请求管理员）：`.\scripts\build.ps1 -TestMode`
- 仅编译、不发布到根目录：`.\scripts\build.ps1 -NoPublish`
- 构建目录自动使用无空格路径，避免系统自带 `csc.exe` 的 Win32 资源临时文件问题；
- 每次发布前旧 exe 会备份到 `backups/bin/`。

GitHub Actions 会在 `windows-latest` 上自动构建；工作流见 [`.github/workflows/build.yml`](.github/workflows/build.yml)。

## 代码签名与 SignPath

项目已准备好 **SignPath** 签名工作流：

- artifact configuration：`.signpath/artifact-configuration.xml`
- GitHub Actions：`.github/workflows/build.yml`
- 接入步骤：[docs/SignPath接入指南.md](docs/SignPath接入指南.md)

签名步骤需要项目维护者自行申请 [SignPath Foundation](https://signpath.org/apply)、安装 SignPath GitHub App 并配置仓库 Variables/Secret。**在配置完成前，Release 构建仍未签名。**

> 代码签名不等于自动通过 Smart App Control。长期分发建议使用签名 + 稳定信誉，或上架 Microsoft Store。

## 项目结构

```text
FapeX PLUS/
├─ assets/                  # logo、赞赏码等资源
├─ src/FapeXPlus/           # C# 源码、运行时 XAML
├─ scripts/                 # 构建、图标生成脚本
├─ docs/                    # 功能、风险、签名与 Windows 拦截说明
├─ .github/workflows/       # GitHub Actions 构建/签名
├─ .signpath/               # SignPath artifact configuration
├─ backups/bin/             # 本地构建时的旧 exe 备份（不提交）
└─ FapeXData/               # 首次运行生成（设置、日志、回滚备份，不提交）
```

生成物 `FapeX PLUS.exe` 不纳入 Git 仓库，Release 由构建工作流生成。

## 数据与隐私

程序是便携式的，首次运行在 exe 同目录创建 `FapeXData/`：

```text
FapeXData/
├─ Backup/          # 逐项注册表/服务快照
├─ Logs/            # 本地日志
├─ Reports/         # 系统/电池报告
├─ Cache/
└─ settings.xml     # 外观、字号、动画等设置
```

- 不上传遥测；
- 不包含广告 SDK；
- 不收集个人文件；
- 报告只包含系统配置摘要。

## 贡献

欢迎提交 Issue 和 PR。提交前请：

1. 说明 Windows 版本、硬件和复现步骤；
2. 不要提交 `FapeXData/`、日志、个人路径或证书；
3. 修改优化项时，同时说明回滚方式和可能后果；
4. 不要加入关闭安全中心、绕过反作弊或静默安装的代码。

## 致谢

- 创作者：**抖音 Nux_（无畏契约） × 不会编程之人**
- 抖音主页：<https://www.douyin.com/user/MS4wLjABAAAAtdckNueQ8uue936E0OwyQtX8zTt4kvH78bMVclt-zBk>
- 功能设计参考 BoosterX 公开 Wiki 与 Windows 官方文档；本项目为独立实现，不包含 BoosterX 的代码或资源。
- 与 Microsoft、NVIDIA、BoosterX 无隶属关系。

## License

[MIT](LICENSE)
