# Sigewinne-Launcher（梦心启动器）

Sigewinne-Launcher 是面向《原神》7.3 的本地增强启动器，中文界面名仍为「梦心启动器」。界面采用自绘 WinForms 希格雯主题，集中管理 25 项本地功能，并通过注入开源原生核心提供游戏内能力；当前版本为 v0.1.2。

## 项目说明（v0.1.2）

这部分源码对应自制的 Sigewinne-Launcher 前端，和原版 FufuLauncher / FocalorsLauncher 的 WinUI 前端不是同一套代码。v0.1.2 新增关闭确认弹窗（可选择后台最小化到系统托盘或退出程序），重绘「背景外观」卡片标题图标，并加入以 2K（2560×1440）为 1.0 基准的 4K / 1080p 分辨率缩放适配；25 项功能与 v0.1.1 保持一致。

## 文件列表

- `README.md`：项目说明、文件列表、编译方法与和原版的主要区别。
- `AGENTS.md`：项目长期协作约束与版本规则。
- `CHANGELOG.md`：版本变更记录。
- `package.json`：项目元数据与构建脚本入口。
- `LICENSE`：AGPL-3.0 许可证；`Licenses\` 内含 AGPL-3.0 与 FocalorsLauncher MIT 许可证。
- `.gitattributes`：文本文件换行规范化配置。
- `.github/workflows/codeql.yml`：CodeQL 扫描工作流，使用 Windows runner 追踪 `Source\build.ps1` 的真实编译。
- `Source\`：自写的 C# WinForms 前端源码（希格雯主题界面、25 项功能面板、关闭确认弹窗、半透明背景、快速操作/连点器、分辨率缩放、CreateRemoteThread 注入逻辑等）。
- `Source\build.ps1`：一键编译脚本，使用 Windows 自带的 .NET Framework 4.x `csc.exe` 编译为 `梦心启动器.exe`。
- `Source\NativePluginSource.zip`：原生核心 `FufuLauncher.UnlockerIsland` 的开源源码（AGPL-3.0），本启动器未改核心 DLL，只改前端与注入方式。

## 编译方法

把 `Source` 文件夹放到一个 `Sigewinne-Launcher` 目录下，然后运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\Source\build.ps1
```

编译结果会输出到上一级目录的 `梦心启动器.exe`。也可以指定输出路径：

```powershell
powershell -ExecutionPolicy Bypass -File .\Source\build.ps1 -OutExe D:\某处\梦心启动器.exe
```

编译环境：64 位 Windows 10/11，系统自带 .NET Framework 4.x 的 `csc.exe`。

## 和原版的主要区别

- 界面：自绘 C# WinForms（浅色奶油/蜜桃粉 + 希格雯元素），不是原版 WinUI。
- 功能面板：25 项开关、数值步进、恢复默认；新增第 25 项「禁用镜头碰撞处理」（`DisableCameraCollision`，位于「视角与镜头」分区）；另含快捷操作与连点器、背景透明度。
- 生效条件：「隐藏草地」「无差别隐藏草」改为远距离传送后生效。
- 启动与注入：自行用 CreateRemoteThread 加载 `Core\FufuLauncher.UnlockerIsland.dll`，修复了旧 APC 注入导致游戏启动崩溃的问题。
- 版本号文案统一为 v0.1.2。