# 隐私说明 / Privacy Policy

FapeX PLUS 是一个本地 Windows 工具。

## 收集什么

**不收集。**

- 不需要注册账号；
- 不上传遥测、使用统计或崩溃报告；
- 不读取个人文件内容；
- 不上传注册表快照、服务列表或系统报告；
- 不包含广告 SDK；
- 不包含第三方分析 SDK。

## 本地保存什么

程序在 exe 同目录创建 `FapeXData/`（不可写时回退到 `%LocalAppData%` 或 `%AppData%`）：

- `Backup/`：修改前的注册表/服务快照，用于撤销；
- `Logs/`：本地运行日志；
- `Reports/`：你主动生成的系统/电池报告；
- `Cache/`：临时缓存；
- `settings.xml`：外观、字号、动画等设置。

这些文件只保存在本机，不会自动上传。

## 外部链接

程序中的“作者抖音主页”“BoosterX Wiki”“NVIDIA 下载页”等按钮会在你点击后用默认浏览器打开外部网站。打开后适用对应网站的隐私政策。

## 删除数据

退出程序后，直接删除 exe 同目录的 `FapeXData/` 即可。删除前请确认不再需要其中的回滚备份。

## 联系

通过 GitHub Issues 联系：

<https://github.com/Nux12G/fapeX-/issues>

最后更新：2026-12-07
