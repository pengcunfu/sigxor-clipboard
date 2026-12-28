# Changelog

本文件记录各版本变更。发布新版本时请在此补充条目，并打 Git 标签（如 `v0.1.0`）触发 Release 工作流。

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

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
