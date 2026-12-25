# Sorah

Sorah 是一个个人开源项目，旨在使用 .NET 10 与 Avalonia UI 实现一个跨平台的第三方酷狗音乐播放器。

## 技术栈

| 层次 | 名称 | 版本 |
| --- | --- | --- |
| 运行时 / 语言 | .NET SDK (C#) | .NET 10.0 LTS (`net10.0` / SDK `10.0.405`) |
| UI 框架 | Avalonia UI (`Avalonia` / `Avalonia.Desktop` / `Avalonia.Themes.Fluent` / `Avalonia.Themes.Fluent2` / `Avalonia.Fonts.Inter`) | `12.2.2` |
| UI 诊断支持 | `AvaloniaUI.DiagnosticsSupport` (仅 Debug) | `2.2.3` |
| MVVM 框架 | `CommunityToolkit.Mvvm` | `8.4.2` |
| 音频引擎 | `ManagedBass` | `4.0.2` |
| 依赖注入 | `Microsoft.Extensions.DependencyInjection` | `11.0.1` |
| 网络与序列化 | .NET 内置 `HttpClient` + `System.Text.Json` | 内置 |

## 项目结构

```text
sorah/
├── Sorah.slnx                  # 解决方案文件
└── src/
    ├── Sorah/                  # Avalonia 桌面端主应用
    │   ├── Assets/             # 静态资源
    │   ├── Models/             # 数据模型
    │   ├── ViewModels/         # MVVM 视图模型
    │   ├── Views/              # Avalonia 视图
    │   ├── App.axaml(.cs)      # 应用入口与生命周期
    │   ├── Program.cs          # 启动配置
    │   └── Sorah.csproj
    └── KuGouMusic.Sdk/         # 酷狗音乐 API 封装类库
        └── KuGouMusic.Sdk.csproj
```

## 开发与构建

### 环境要求

- [.NET 10.0 SDK](https://dotnet.microsoft.com/)（当前开发机：`10.0.405`）
- IDE：推荐使用 [JetBrains Rider](https://www.jetbrains.com/rider/) 直接打开根目录下的 `Sorah.slnx`

### 常用命令

```bash
# 还原依赖
dotnet restore

# 构建解决方案
dotnet build Sorah.slnx

# 运行桌面客户端
dotnet run --project src/Sorah
```

### 音频引擎原生库说明

项目使用 `ManagedBass`（`4.0.2`）作为底层音频引擎。在目标平台上运行音频播放功能时，需要确保对应的 BASS 原生动态库（macOS 为 `libbass.dylib`、Windows 为 `bass.dll`、Linux 为 `libbass.so`）位于应用程序输出目录或系统库搜索路径中。

## 致谢与参考

- 项目中的酷狗音乐 SDK（`src/KuGouMusic.Sdk`）基于 JavaScript 版开源项目 [KuGouMusicApi](https://github.com/MakcRe/KuGouMusicApi/tree/main) 移植实现。

## 免责声明

本项目为个人开源学习与技术探索项目，与酷狗音乐（KuGou Music）官方无任何关联。所有接口及数据均仅用于学习交流，请勿用于任何商业或侵权用途。
