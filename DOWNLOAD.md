# 下载 FapeX PLUS

## 官方下载

- **最新 Release（v1.3.0）**：<https://github.com/Nux12G/fapeX-/releases/tag/v1.3.0>
  - `FapeX_PLUS_v1.3.0.zip`：完整分享包，推荐下载
  - `FapeX_PLUS_v1.3.0.exe`：单文件程序
- **全部 Releases**：<https://github.com/Nux12G/fapeX-/releases>
- **GitHub Actions 构建产物**：<https://github.com/Nux12G/fapeX-/actions/workflows/build.yml>
  - 需要登录 GitHub 才能下载 artifact。

### SHA-256

```text
FapeX_PLUS_v1.3.0.exe
90933E330D85F449904E1CB6CF77AE3B7FF388E62BC318ADC11376419AFE38CD

FapeX_PLUS_v1.3.0.zip
BC275FB1865A503671454DD723A0450BF79A4E8B246CDAAF38D6D99F330822F9
```

## 代码签名

FapeX PLUS 使用 **SignPath Foundation** 为官方构建提供代码签名。

- SignPath Foundation：<https://signpath.org/>
- SignPath signing workflow：<https://github.com/Nux12G/fapeX-/blob/main/.github/workflows/build.yml>
- Artifact configuration：<https://github.com/Nux12G/fapeX-/blob/main/.signpath/artifact-configuration.xml>

在 SignPath 申请审核通过、仓库配置签名变量并发布签名构建之前，部分构建可能仍是未签名版本。未签名版本可能触发 SmartScreen 或 Windows 智能应用控制（SAC）提示。

## 系统要求

- Windows 10 / 11
- .NET Framework 4.8（Windows 10/11 自带）
- 管理员权限（注册表、服务、部分系统设置需要）
- 约 100 MB 可用空间（含本地备份和日志）

## 安装

1. 从 Release 下载 ZIP；
2. 完整解压到普通文件夹，不要直接在压缩包里运行；
3. 双击 `FapeX PLUS.exe`；
4. UAC 选择“是”；
5. 首次使用建议先创建系统还原点。

## 被 Windows 拦截

- SmartScreen：点“更多信息 → 仍要运行”。
- 智能应用控制（SAC）：没有“仍要运行”，需要按官方步骤关闭 SAC，或使用已签名版本。

关闭 SAC 可能不可逆，请先阅读：

<https://github.com/Nux12G/fapeX-/blob/main/docs/Windows拦截与解除说明.md>

## 从源码构建

```powershell
git clone https://github.com/Nux12G/fapeX-.git
cd fapeX-
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

## 校验

Release 页面会提供 SHA-256。下载后可在 PowerShell 中校验：

```powershell
Get-FileHash .\FapeX_PLUS.exe -Algorithm SHA256
```

## 隐私

FapeX PLUS 不上传遥测，不包含广告 SDK，不收集个人文件。详见 [PRIVACY.md](PRIVACY.md)。
