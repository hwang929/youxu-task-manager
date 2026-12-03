# 有绪 · 个人与工作任务

有绪是一款 Windows 桌面任务管理应用，用于分别管理个人和工作事项。支持今日计划、本周计划、卡片/列表/看板视图、优先级与状态管理、任务提醒、完成记录、草稿、撤销和本机备份。

## 运行要求

- Windows 10 或 Windows 11
- .NET Framework 4.8

## 从源码构建

在 Windows PowerShell 中运行：

```powershell
./build.ps1
```

构建脚本使用 Windows 系统的 C# 编译器和 WPF 程序集，不需要下载第三方依赖。成功后会在项目目录生成 `TaskSprite.exe`。

## 使用和数据

双击 `TaskSprite.exe` 启动。任务数据、设置、草稿和备份保存在程序旁的 `data/` 目录；该目录已列入 `.gitignore`，不会提交到 Git。应用不进行云端同步。

提醒由本机运行中的应用检查。退出、关机或休眠期间不会弹窗；应用重新启动时会补查提醒。提醒时间按北京时间（UTC+8）处理。

## 许可

本项目按 MIT License 发布，详见 [LICENSE](LICENSE)。
