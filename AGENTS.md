# Sorah Agent Guidelines

项目简介、技术栈、目录结构及常用构建命令见 [README.md](README.md)。

## 编码与架构约定

- **代码风格**：遵循根目录 `.editorconfig` 与项目 `.csproj` 配置。
- **MVVM 分层**：`Views`（`*.axaml` / `*.axaml.cs`）不包含业务逻辑与 SDK/音频调用；`ViewModels` 与 `KuGouMusic.Sdk` 不引用 Avalonia UI 类型；跨线程回到 UI 时使用 `Dispatcher.UIThread`。
- **SDK 零依赖原则**：`src/KuGouMusic.Sdk` 仅使用 .NET 10 内置库（`HttpClient`、`System.Text.Json`、`System.Security.Cryptography` 等），不引入第三方 NuGet 包；对外通过 `KuGouClient` 与 `I*Service` 接口暴露，保持对 DI 友好。

## KuGouMusic.Sdk 接口清单维护规范

- `KuGouMusic.Sdk` 已移植接口清单位于 `src/KuGouMusic.Sdk/README.md`，**每次新增、修改或删除 SDK 接口时必须同步更新**。
- 沿用该文件现有的精简表格结构，**不要把每个参数细节抄进文档**，参数与默认值以 C# 签名和 XML 注释为准，避免文档与代码不同步。
