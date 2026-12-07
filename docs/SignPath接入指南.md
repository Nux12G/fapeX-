# SignPath 接入指南

项目已经准备好 GitHub Actions 构建和 SignPath 工作流，但**签名账号必须由项目所有者本人申请和授权**，我无法代替你注册或通过审核。

## 1. 申请 SignPath Foundation

1. 确认 GitHub 仓库是 **public**，并已添加 `LICENSE`（本项目使用 MIT）。
2. 打开 [SignPath Foundation 申请页](https://signpath.org/apply)。
3. 填写：
   - GitHub 仓库地址：`https://github.com/Nux12G/fapeX-`
   - 项目描述、许可证、维护者信息
   - 说明这是开源、免费的 Windows 工具
4. 等待审核。SignPath Foundation 面向开源项目；如果以后要商业售卖，应使用付费 CA/EV，而不是 Foundation。

## 2. 在 SignPath 中创建项目

审核通过后：

1. 创建 organization/project；
2. 安装 [SignPath GitHub App](https://github.com/apps/signpath)，授权该仓库；
3. 在 SignPath 中创建 **signing policy**（例如 `release-signing`）；
4. 创建 **artifact configuration**，可以直接上传本仓库的：

```text
.signpath/artifact-configuration.xml
```

它期望 GitHub Artifact 解压后根目录有 `FapeXPlus.exe`，并对其做 Authenticode 签名。

## 3. 配置 GitHub Variables 和 Secret

进入 GitHub 仓库：

**Settings → Secrets and variables → Actions**

### Variables

- `SIGNPATH_ORGANIZATION_ID`
- `SIGNPATH_PROJECT_SLUG`
- `SIGNPATH_SIGNING_POLICY_SLUG`
- `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG`

### Secret

- `SIGNPATH_API_TOKEN`

SignPath API Token 只放在 GitHub Secret 中，**不要提交到仓库**。

## 4. 触发构建

推送 `main` 分支，或手动运行：

**Actions → Build and Sign → Run workflow**

工作流会：

1. 使用 Windows runner 的 .NET Framework 编译器构建 `FapeXPlus.exe`；
2. 上传未签名 artifact；
3. 如果配置了 SignPath 变量，提交签名请求；
4. 等待审核/签名完成；
5. 上传 `FapeXPlus-signed` artifact。

## 5. 常见问题

### 一直跳过签名

检查 `SIGNPATH_PROJECT_SLUG` 是否配置在 **Variables**，而不是 Secrets。工作流用变量判断是否执行签名步骤。

### SignPath 报 artifact 不匹配

确认 GitHub Artifact 解压后根目录文件名为 `FapeXPlus.exe`。如果不是，修改 `.signpath/artifact-configuration.xml` 的 `path`。

### 签名成功但仍然 SmartScreen/SAC

代码签名不等于立即获得信誉。保持同一证书、稳定发布、提交 Microsoft 误报；最稳的是 Microsoft Store。

### 商业发行

SignPath Foundation 的免费签名面向开源项目。商业售卖请使用 OV/EV 证书，并遵守证书/EULA 条款。
