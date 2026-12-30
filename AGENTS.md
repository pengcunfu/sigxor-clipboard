# AGENTS.md

给在本仓库工作的 AI 编码助手（Claude Code / Cursor / Codex 等）的说明，人类贡献者同样适用。
写代码前先读本页；与 `Makefile`、`scripts/verify-version.ps1` 冲突时以脚本实际校验为准。

## 项目

**SigxorClipboard**：从燧岚工具箱（DevEnv）独立出来的 Windows 剪贴板历史工具，纯 WPF（`net10.0-windows`），不使用 WebView2。解决方案是 `SigxorClipboard.slnx`。

- `SigxorClipboard/`：WPF 宿主（主窗口、设置窗、托盘、单实例、全局热键、剪贴板监听、历史服务、SQLite 持久化）
- `SigxorClipboard.Tests/`：xunit 单元测试，引用宿主工程，只测纯函数 / 序列化 / 临时 SQLite 文件
- `scripts/`：发布与版本脚本
- `design/`：应用图标与设计说明

## 常用命令

```bash
make run           # Debug 编译并启动
make build         # Release 全量构建
make test          # 单元测试
make verify        # 校验 VERSION / csproj / CHANGELOG 一致
make publish       # 单文件发布 -> publish/win-x64/
make bump-version  # 递增补丁版本并同步 VERSION / csproj / CHANGELOG
make clean         # 清理构建产物
```

## 硬性约定

1. **提交信息用中文**：`类型: 标题` 加详细正文，类型用 `功能:` `修复:` `重构:` `性能:` `文档:` `样式:` `测试:` `杂项:`；**绝不添加 AI 署名**（`Co-Authored-By:`、`Generated with ...`、`Signed-off-by:`）。
2. **`Makefile` 保持纯 ASCII**：`LC_ALL=C grep -c '[^ -~\t]' Makefile` 必须为 `0`，中文写进脚本或文档。
3. **版本号三处同改**：`VERSION`、`SigxorClipboard/SigxorClipboard.csproj`（`Version` / `AssemblyVersion` / `FileVersion` / `InformationalVersion`）、`CHANGELOG.md`；改完跑 `make verify`。
4. **数据目录**：用户数据在 `文档\FNSoftware\SigxorClipboard\`（`settings.json`、`clipboard.db`、`clipboard_images/`、`crash.log`）；不要写到 `%LOCALAPPDATA%`。首次启动只读导入改名前的 `文档\FNSoftware\SigXorClipboard\`（`settings.json` 设置、`clipboard.db` 与 `clipboard_images/` 只读复制），以及更早的 `文档\FNSoftware\DevEnv\Clipboard\` 与 `文档\FNSoftware\Clipboard\`，不修改、不删除旧目录。
5. **品牌**：产品 / 程序集 / 进程 / 产物名为 `SigxorClipboard`，界面显示名「燧岚剪贴板」；命名空间根 `SigxorClipboard`。开始菜单目录统一用无空格的 `SigxorClipboard`，目录内只放「燧岚剪贴板」一个启动快捷方式（不创建英文搜索别名快捷方式，安装与卸载清理旧版「Sigxor Clipboard」/「SigXor Clipboard」别名快捷方式）。
6. **界面结构**：纯 WPF 原生界面——`Views/MainWindow` 与 `Views/SettingsWindow`；托盘使用 WinForms `NotifyIcon`，因此工程同时开启 `UseWPF` 与 `UseWindowsForms`，WinForms 的隐式 using 已移除，需要时显式写 `using Forms = System.Windows.Forms;`。
7. **WPF 细则**：颜色只使用 `App.xaml` 里的资源画刷 key；窗口 `Icon="/Resources/icon.ico"`；页面级 XAML 异常是静默的，排查看 `文档\FNSoftware\SigxorClipboard\crash.log`。
8. **服务层逻辑改动配测试**：格式化断言锁 `InvariantCulture`；一个被测类型一个文件。
9. **剪贴板监听是事件驱动**：`ClipboardWatcher` 用 `AddClipboardFormatListener` / `WM_CLIPBOARDUPDATE`，事件路径保留 2 秒兜底轮询；大图 PNG 编码在线程池执行，编码完成后再回到 UI 线程触发 `Captured`。不要恢复 400 ms 常驻轮询或把编码放回 UI 线程。
10. **全局热键生命周期**：`Services/GlobalHotkeyService` 通过 `RegisterHotKey` 注册到专用隐藏消息窗（`App.EnsureHotkeyHost`）；录制快捷键期间 `HotkeyCaptureState` 会挂起热键，结束后恢复；设置对话框保存前会先试注册，失败则提示并留在对话框。
11. **历史保留**：只保留最近 3 天（`HistoryService.RetentionDays`），启动时与每小时清理一次；删除记录时同步清理对应图片文件。
12. **安装包**：`installer/SigxorClipboard.nsi` 含中文，必须保存为 UTF-8 with BOM；每用户安装到 `%LOCALAPPDATA%\Programs\SigxorClipboard`，卸载清除 HKCU Run 的 `SigxorClipboard` 自启值与卸载注册表键，保留用户数据目录；开始菜单目录为 `SigxorClipboard`，只含「燧岚剪贴板」一个启动快捷方式，不创建英文别名快捷方式与卸载快捷方式（卸载走 Windows「设置 > 应用」）；桌面快捷方式为可选组件且默认不勾选；安装与卸载清理旧中文目录、旧卸载快捷方式、历史桌面快捷方式、旧英文搜索别名快捷方式（`Sigxor Clipboard` / `SigXor Clipboard`），以及旧标识 `SigXorClipboard` 遗留的开始菜单目录、快捷方式、安装目录、自启值、应用键与卸载项（`BRAND-08`）。
