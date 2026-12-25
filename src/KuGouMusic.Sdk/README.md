# KuGouMusic.Sdk

面向 .NET 10 的酷狗音乐 API 类库，基于开源项目 [KuGouMusicApi](https://github.com/MakcRe/KuGouMusicApi/tree/main) 移植实现，仅使用 .NET 内置基础库（零第三方 NuGet 依赖）。

## 已移植接口清单

| 模块 | C# 方法 | 原版 JS 来源 | 签名方式 | 说明 |
| --- | --- | --- | --- | --- |
| Auth | `Auth.CreateQrCodeKeyAsync` | `module/login_qr_key.js` | `web` | 获取酷狗 App/Web 扫码登录 Key |
| Auth | `Auth.BuildQrCodeLoginUrl` | `module/login_qr_create.js` | 无 | 拼接二维码扫码链接 |
| Auth | `Auth.CheckQrCodeAsync` | `module/login_qr_check.js` | `web` | 轮询扫码状态并在确认后写入 Session |
