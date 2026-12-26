# 梦心启动器

自用梦心启动器

## 源码说明（v0.1.0）

这份源码对应自制的「梦心启动器」前端，和原版 FufuLauncher / FocalorsLauncher 的 WinUI 前端不是同一套代码。

- `Source\`：自写的 C# WinForms 前端源码（希格雯主题界面、24 项功能面板、半透明背景、快速操作/连点器、CreateRemoteThread 注入逻辑等）。
- `Source\build.ps1`：一键编译脚本，使用 Windows 自带的 .NET Framework 4.x `csc.exe` 编译为 `梦心启动器.exe`。
- `Source\NativePluginSource.zip`：原生核心 `FufuLauncher.UnlockerIsland` 的开源源码（AGPL-3.0），本启动器未改核心 DLL，只改前端与注入方式。
- `Licenses\`：AGPL-3.0 与 FocalorsLauncher MIT 许可证。

## 编译方法

把 `Source` 文件夹放到一个 `梦心启动器` 目录下，然后运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\Source\build.ps1
```

编译结果会输出到上一级目录的 `梦心启动器.exe`。也可以指定输出路径：

```powershell
powershell -ExecutionPolicy Bypass -File .\Source\build.ps1 -OutExe D:\某处\梦心启动器.exe
```

## 和原版的主要区别

- 界面：自绘 C# WinForms（浅色奶油/蜜桃粉 + 希格雯元素），不是原版 WinUI。
- 功能面板：24 项开关、数值步进、恢复默认；另含快捷操作与连点器、背景透明度。
- 启动与注入：自行用 CreateRemoteThread 加载 `Core\FufuLauncher.UnlockerIsland.dll`，修复了旧 APC 注入导致游戏启动崩溃的问题。
- 版本号文案统一为 v0.1.0。
