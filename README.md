# SigxorClipboard

Windows 上的剪贴板历史工具：自动记录最近三天的文本与图片，按全局快捷键（默认 `Ctrl+Space`）唤起纯 WPF 窗口，搜索、查看、复制回系统剪贴板、导出或清理。从燧岚工具箱（DevEnv）中独立出来的纯 WPF 应用，不使用 WebView2。面向用户的显示名为「燧岚剪贴板」。

## 特性

- **自动监听**：事件驱动（`WM_CLIPBOARDUPDATE`）+ 2 秒兜底轮询，文本与 PNG 图片自动落库；大图编码在线程池完成。
- **历史与预览**：左侧列表展示时间与摘要（图片显示尺寸、大小），右侧详情查看完整文本或图片；双击条目复制。
- **搜索与过滤**：关键词搜索，全部 / 文本 / 图片类型过滤。
- **清空与导出**：按今天 / 昨天 / 前天 / 全部清理当前类型的历史；导出可见文本历史。
- **保留策略**：只保留最近 3 天的记录，启动时与运行中每小时自动清理过期数据库记录与图片文件。
- **全局热键**：默认 `Ctrl+Space`，可在设置对话框录制新的组合键；注册失败有托盘气泡提示。
- **托盘常驻**：关闭窗口默认隐藏到托盘，单击托盘图标或按热键重新打开；托盘菜单支持显示主窗口、设置、退出。
- **可选开机自启**：写入当前用户 `Run` 键，启动后静默驻留托盘。
- **自动更新**：启动后静默检查 GitHub Releases 的 `latest.json` 清单，发现新版本提示确认后下载 exe、校验 SHA256 并由内嵌更新器替换重启；看门狗 30 秒内未就绪自动回滚到上一版本。主窗口「帮助 → 检查更新」、托盘菜单、设置与关于对话框均可手动触发检查；设置对话框可关闭「启动时自动检查更新」。
- **纯原生界面**：主窗口、设置窗、托盘全部是 WPF / WinForms 原生，无浏览器内核。

## 目录

| 目录 | 说明 |
|------|------|
| `SigxorClipboard/` | 纯 WPF 宿主：主窗口、设置窗、托盘、单实例、全局热键、剪贴板监听、历史服务 |
| `SigxorClipboard.Tests/` | xunit 单元测试（热键解析、设置导入、SQLite 历史库、图片尺寸解析） |
| `installer/` | NSIS 安装包脚本 |
| `scripts/` | 版本校验、递增、发布、NSIS 打包、停止进程与图标生成脚本 |
| `design/` | 应用图标与设计说明 |

数据目录：`文档\FNSoftware\SigxorClipboard\`（`settings.json`、`clipboard.db`、`clipboard_images/`、`crash.log`）。

首次启动会把改名前的 `文档\FNSoftware\SigXorClipboard\` 以及更早的 `文档\FNSoftware\DevEnv\Clipboard\` 与 `文档\FNSoftware\Clipboard\` 中的设置、数据库与图片只读导入到新目录，并从 `DevEnv\data.json` 的 `Config.ClipboardHotkey` 导入快捷键。

## 安装

从 [Releases](https://github.com/pengcunfu/sigxor-clipboard/releases) 下载：

- **NSIS 安装包** `SigxorClipboard-<版本>-win-x64-setup.exe`：双击安装，每用户安装无需管理员权限；开始菜单目录为 `SigxorClipboard`，只含「燧岚剪贴板」一个启动快捷方式（不再创建英文搜索别名快捷方式，升级时自动清理旧别名），不创建卸载快捷方式（卸载走 Windows「设置 > 应用」）；桌面快捷方式为可选组件且默认不勾选。卸载不会删除 `文档\FNSoftware\SigxorClipboard\` 中的用户数据。
- **单文件版** `SigxorClipboard-<版本>-win-x64.exe`：框架依赖单文件，下载后直接运行即可。

两种方式都需要目标机器已安装 .NET 10 Desktop Runtime（x64）。

## 常用命令

```bash
make run          # Debug 编译并启动
make build        # Release 编译整个解决方案
make test         # 单元测试
make verify       # 校验 VERSION / csproj / CHANGELOG 一致
make publish      # 单文件发布 -> publish/win-x64/
make installer    # 发布并用 NSIS 打安装包 -> publish/SigxorClipboard-<版本>-win-x64-setup.exe
make bump-version # 递增补丁版本并同步 VERSION / csproj / CHANGELOG
make clean        # 清理构建产物
```

本地构建安装包需要安装 NSIS 3.x（`makensis.exe` 在 PATH 中或位于默认安装目录），也可用 `-Makensis` 指定路径或设置 `MAKENSIS` 环境变量。

## 系统要求

- Windows 10 / 11 x64
- .NET 10 Desktop Runtime（框架依赖发布）

## 许可

Apache-2.0，见 [LICENSE](LICENSE) 与 [NOTICE](NOTICE)。
