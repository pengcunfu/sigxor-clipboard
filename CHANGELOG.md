# Changelog

本文件记录各版本变更。发布新版本时请在此补充条目，并打 Git 标签（如 `v0.1.0`）触发 Release 工作流。

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

## [Unreleased]

### Changed
- 产品标识按 `BRAND-01`、`BRAND-07` 由 `SigXorClipboard` 改为 `SigxorClipboard`（工程、解决方案、命名空间、程序集、exe、安装目录、注册表卸载项与自启值、单实例名同步）；数据目录改为 `文档\FNSoftware\SigxorClipboard\`，首次启动只读导入旧目录 `文档\FNSoftware\SigXorClipboard\` 的设置并只读复制其数据库与图片，不改动旧目录；安装与卸载按 `BRAND-08` 清理旧标识的开始菜单目录、快捷方式、安装目录、自启值、应用键与卸载项
- 安装程序开始菜单目录统一为无空格的 `SigXorClipboard`，目录内创建「燧岚剪贴板」与「SigXor Clipboard」两个启动快捷方式，开始菜单搜索中英文名称都能找到
- 安装程序不再创建开始菜单卸载快捷方式，卸载改走 Windows「设置 > 应用」；桌面快捷方式改为可选组件且默认不勾选
- 安装与卸载时清理旧版「燧岚剪贴板」「熔岩剪贴板」开始菜单目录、旧卸载快捷方式与历史桌面快捷方式
- 安装程序按 `BRAND-05` 调整开始菜单入口：目录 `SigxorClipboard` 内只创建「燧岚剪贴板.lnk」一个启动快捷方式，不再创建英文搜索别名「Sigxor Clipboard.lnk」；安装与卸载同时清理旧版 `Sigxor Clipboard` / `SigXor Clipboard` 英文别名快捷方式与历史桌面快捷方式

## [0.1.1] - 2026-12-28

### Added
- 自研自动更新：启动后延迟静默检查 GitHub Releases 的 `latest.json` 清单（走 `releases/latest/download/` 静态地址，不调用 GitHub API 免限流），发现新版本提示确认后下载 exe、校验 SHA256，由内嵌 `--updater` 进程备份并替换 exe 后重启；30 秒看门狗未收到就绪标记则自动回滚到上一版本
- 手动检查更新入口：主窗口「帮助 → 检查更新」、托盘菜单「检查更新」、设置对话框与关于对话框的「检查更新」按钮
- 设置新增「启动时自动检查更新」开关（默认开启）；环境变量 `SIGXORCLIPBOARD_UPDATE_MANIFEST` 可覆盖清单地址用于本地联调
- 发布流水线生成并上传 `latest.json` 更新清单，更新重启后通过托盘气泡提示「已更新 / 已回滚」

## [0.1.0] - 2026-12-28

### Added
- 从燧岚工具箱（DevEnv）独立出剪贴板历史功能，新建纯 WPF 项目 SigXorClipboard，不依赖 WebView2
- 保留事件驱动的剪贴板监听（`WM_CLIPBOARDUPDATE` + 2 秒兜底轮询、大图 PNG 后台编码、去重签名）
- 保留 SQLite 历史库与最近三天保留策略，启动与每小时清理过期记录及图片文件
- 纯 WPF 主窗口：搜索、文本 / 图片类型过滤、历史列表与详情（图片尺寸 / 大小 / 文件名）、双击或右键复制 / 删除、按今天 / 昨天 / 前天 / 全部清空、导出文本、状态栏统计与操作反馈
- 历史记录新增「另存为」：列表右键、详情右键与文件菜单均可打开保存对话框，图片另存为 PNG，文本另存为 UTF-8 文本文件
- 全局快捷键（默认 Ctrl+Space，可在设置对话框录制）唤起窗口；托盘图标与菜单（显示主窗口 / 设置 / 退出）、关闭隐藏到托盘、单实例唤醒、可选开机自启
- 首次启动从 DevEnv `data.json` 的 `Config.ClipboardHotkey` 与旧 `config.json` 导入快捷键与开机自启，并把旧 `DevEnv\Clipboard` / `Clipboard` 数据目录的数据库与图片只读复制到新目录
- 数据目录为 文档\FNSoftware\SigXorClipboard（设置、历史库、图片、crash.log）
- 集成 NSIS 安装包：每用户安装无需管理员权限，开始菜单与可选桌面快捷方式、卸载程序与控制面板卸载项，卸载时保留用户数据
- 版本管理三处同步（VERSION / csproj / CHANGELOG），提供 bump-version、verify-version 与 GitHub Actions 发布流水线

### Fixed
- 复制历史条目（文本 / 图片）不再由剪贴板监听重复记为副本，而是把原条目时间戳更新为现在并移到历史最前
