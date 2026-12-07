# OV 代码签名证书获取指南

> 本文是工程/采购流程说明，不是法律或 CA 官方承诺。价格和材料要求会随 CA、国家/地区、证书年限变化。

## 1. OV 和 EV 的区别

| 类型 | 验证 | 价格量级 | SmartScreen/SAC |
| --- | --- | --- | --- |
| OV | 组织身份、电话、域名等 | 约 $200–500/年 | 签名后逐步积累信誉 |
| EV | 更严格的组织/身份审核 | 约 $400–900/年 | 通常更容易建立初始信任，但不保证 100% 通过 SAC |

代码签名**不等于自动通过 Smart App Control**。SAC 还会看云端信誉；Microsoft Store 上架是最稳的路径。

## 2. 申请条件

OV/EV 代码签名通常发给**合法注册的组织**，一般需要：

- 营业执照/公司注册证明
- 组织名称、地址、电话
- 申请人身份证明
- 企业邮箱/域名验证
- 有时需要授权函、发票地址、D-U-N-S 编号（看 CA）
- 证书私钥必须放在 **FIPS 140-2 Level 2 硬件令牌/HSM** 或 CA 的云签名服务里

个人/学生通常不能直接申请标准 OV/EV 代码签名。可以考虑：

- 注册个体户/公司后再申请
- 开源项目使用 SignPath 等免费/低价签名服务
- 上架 Microsoft Store
- 先不签名，明确告知用户风险（不推荐商业发行）

## 3. 可选的 CA / 服务

国际 CA：

- DigiCert
- Sectigo
- GlobalSign
- Entrust
- Certum
- SSL.com

中国区通常通过授权代理商购买，注意确认：

- 是否为 CA 官方授权
- 证书是否带硬件令牌/云签名
- 是否支持 `signtool`
- 是否包含时间戳服务
- 后续吊销/换证流程

开源项目可关注：

- SignPath（开源免费签名）
- Certum Open Source Code Signing
- Azure Trusted Signing（需组织验证，部分地区/主体可申请）

不要买来源不明的“便宜代码签名”，可能是盗用/即将吊销的证书。

## 4. 购买和验证流程

1. 选 CA/代理商和 OV 或 EV 产品；
2. 提交组织资料、申请人信息、电话和域名；
3. 接听 CA 的验证电话，回复邮件；
4. 完成组织/身份审核；
5. 收到硬件令牌或云签名账号；
6. 安装中间证书/令牌驱动；
7. 用 `signtool` 签名；
8. 用 `signtool verify` 验证；
9. 保持同一张证书持续签名，积累信誉。

## 5. 签名命令

USB 令牌/本机证书：

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /a "FapeX PLUS.exe"
signtool verify /pa /v "FapeX PLUS.exe"
```

指定证书 thumbprint：

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /sha1 <证书指纹> "FapeX PLUS.exe"
```

要签：

- 主 exe
- 安装包
- 自动更新包
- 如果有多个辅助 exe，也一起签

时间戳很重要：证书过期后，已带可信时间戳的签名仍然有效。

## 6. 签名后仍然被拦截怎么办

1. 确认签名链完整：`signtool verify /pa /v`
2. 确认使用的是 SHA-256，带 RFC3161 时间戳
3. 提交 Microsoft Defender/SmartScreen 误报
4. 保持同一证书、稳定版本号、官网和隐私政策
5. 新证书没有信誉时，SAC/SmartScreen 仍可能拦截
6. 最稳的方案：Microsoft Store 或企业签名分发

## 7. 现实建议

- 只是给朋友内测：不必买证书，附风险说明即可。
- 想公开下载：先买 OV，准备官网/隐私政策/更新日志。
- 想商业出售：优先 EV 或 Microsoft Store，并准备 EULA、退款政策、支持渠道。
- 想开源：优先申请 SignPath/开源签名，成本最低。
