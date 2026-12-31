# Sigewinne-Launcher 项目约束（AGENTS.md）

每次接手本项目，请先完整阅读本文件并遵守以下长期约束；新的长期约束请继续写入本文件。

## 版本规则

- 版本号格式为 `vX.Y.Z`，当前版本为 `v0.1.2`。
- 小版本更新：递增最后一位版本号，例如 `v0.1.2` → `v0.1.3`。
- 大版本适配：递增第二位版本号，例如 `v0.1.2` → `v0.2.0`。
- 修改版本号时，同步更新界面、关于页、README、包名和更新公告中的版本文案。

## 交付与命名

- 项目名和工程名统一使用 `Sigewinne-Launcher`；中文界面名仍为「梦心启动器」，现有 exe 文件名 `梦心启动器.exe` 保持不变，除非用户明确要求改名。
- 源码包命名为 `Sigewinne-Launcher-Source code_v0.x.x.zip`，交付到 `D:\梦心启动器分享\yuanma`。
- 发行版包命名为 `Sigewinne-Launcher_v0.x.x.zip`，交付到 `D:\梦心启动器分享`。
- 每次版本更新同时提供源码包和发行版包。
- 每次版本更新后，生成约 500 字以内的中文更新公告，分节与语气参照项目交付要求，内容以实际变更为准。

## 文档与结构

- 文档同步维护 `README.md`、`CHANGELOG.md`、`package.json`、`AGENTS.md`；`Source\NativePluginSource.zip` 为原生核心开源源码，核心未修改时保持原样。
- 文档、目录和压缩包内部结构可按版本需要调整，不作为长期固定约定，由执行者按实际情况处理。
- 发行包内必须包含主程序、`Core`、`quick.ini`、`appearance.ini`、`settings.ini`、`README.md`、`Licenses`、`Source`，且不含日志、`heartbeat.log` 或本机游戏路径。
- 源码包内必须包含 `AGENTS.md`、`README.md`、`LICENSE`、`.gitattributes`、`CHANGELOG.md`、`package.json`、`Licenses`、`Source`，不包含编译临时文件或本机私有配置。
- 编译脚本：`Source\build.ps1`，输出 `梦心启动器.exe`；交付前确认编译通过、核心配置覆盖全部功能项、版本文案一致。