# HideTrayIcons

[English](README_EN.md) | **简体中文**

一个轻量、单文件、零外部依赖的 Windows 托盘图标隐藏工具。专为想要在任务栏溢出区（`^`）里**彻底隐藏**特定第三方软件托盘图标的场景打造——即使软件本身没有“关闭托盘图标”选项，也能干净隐藏，同时保留随时**鼠标中键秒查看**与 **Ctrl+中键图形化配置**的能力。

## 特性

- **单文件便携**：基于 Windows 内置 .NET Framework 4.x 编译为单个 ~40 KB 的 `HideTrayIcons.exe`，无需安装运行时或第三方依赖。
- **彻底隐藏（兼容定时刷新图标）**：通过 Win32 `Shell_NotifyIconW(NIM_MODIFY, NIS_HIDDEN)` 在任务栏主托盘和溢出区双侧隐藏图标，保留程序注册状态，避免像 `NIM_DELETE` 那样触发部分软件定时重注册。
- **鼠标中键临时查看**：中键点击任务栏 `^`（显示隐藏的图标）按钮，立即临时恢复全部被隐藏的图标并自动展开溢出面板；面板收起约 1 秒后（或再次中键点击 `^`）自动藏回。
- **Ctrl + 中键图形化设置**：`Ctrl + 中键` 点击 `^`（或再次双击 `HideTrayIcons.exe`）打开高 DPI WinForms 设置窗口：
  - 实时勾选 / 取消勾选要隐藏的第三方托盘图标（即时生效，自动排除 `explorer` 系统托盘图标）；
  - 内置 **开机自动启动** 复选框（写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，无需管理员权限）。
- **文本规则热加载**：配置保存在同目录 `targets.txt`，支持注释 `#` 与末尾通配符 `*`（如 `SomeApp*`），修改后约 5 秒内自动生效。

## 系统兼容性

- ✅ **Windows 10**（经典 `Shell_TrayWnd` / `NotifyIconOverflowWindow` / `ToolbarWindow32` 通知区域）。
- ✅ **Windows 11 搭配经典托盘增强工具**（如 **StartAllBack**、**ExplorerPatcher** 启用经典任务栏 / 通知区域）。
- ❌ **不适用于 Windows 11 22H2+ 原生 XAML 托盘**：原生 Win11 已移除经典 `ToolbarWindow32` 通知区域控件（改用 `TopLevelWindowForOverflowXamlIsland`），因此无法通过本工具的 `ToolbarWindow32` 扫描与 `^` 按钮钩子控制。

## 快速上手

1. 从 [Releases](../../releases) 下载 `HideTrayIcons.exe`（或 `HideTrayIcons-v1.0.0-win-x64.zip` 解压后使用）。
2. 双击运行 `HideTrayIcons.exe`：
   - 首次运行（同目录尚无 `targets.txt` 时）会自动生成配置模板并弹出设置窗口；
   - 勾选想隐藏的图标即可立即隐藏，勾选左下角 **开机自动启动** 后关闭窗口，程序会在后台轻量守护。

## 快捷键与交互

| 操作 | 效果 |
| --- | --- |
| **中键点击 `^` 按钮** | 临时恢复所有已隐藏图标并展开溢出区；关闭溢出区约 1 秒后自动重新隐藏（再次中键立即切回） |
| **Ctrl + 中键点击 `^` 按钮** | 打开 / 前置“托盘图标隐藏设置”窗口 |
| **再次双击 `HideTrayIcons.exe`** | 若后台已在运行，自动打开设置窗口 |

> 注：低级鼠标钩子仅在光标命中任务栏 `^`（`显示隐藏的图标`）按钮矩形区域时拦截中键，不影响浏览器、编辑器或其他任何窗口的中键功能。若同时运行全局劫持 `MButton` 的 AutoHotkey 等工具，建议为其热键排除 `Shell_TrayWnd` 等任务栏窗口（例如 `#HotIf !WinActive` / 鼠标悬停排除），以免在任务栏区域抢占无修饰符的中键事件。

## 配置文件（`targets.txt`）

程序会在同目录读写 `targets.txt`（UTF-8），也可参考 [targets.example.txt](targets.example.txt)：

```txt
# 每行一个进程名（不含 .exe，不区分大小写）
# 支持末尾通配符 *
WeChat
SomeApp*
```

## 命令行与管理脚本

`HideTrayIcons.exe` 支持以下命令行参数：

- `--autostart` / `--daemon`：后台静默启动守护（已有实例时静默退出）
- `--settings`：通知运行中的守护打开设置窗口
- `--reveal`：通知运行中的守护切换临时显示状态
- `--once`：执行一次隐藏扫描并输出结果后退出
- `--restore [pattern]`：恢复指定规则（或全部规则）的隐藏图标
- `--status`：输出当前托盘图标分布与隐藏状态摘要
- `--stop`：优雅停止后台守护进程
- `--version` / `-v`：打印版本号

仓库中的 [scripts/manage.ps1](scripts/manage.ps1) 封装了常用操作：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action status
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action install
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action uninstall
```

## 从源码编译

只需系统自带的 64 位 .NET Framework 4.x `csc.exe`（Windows 10/11 默认内置）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
```

## 工作原理简述

1. **扫描与隐藏**：通过 `FindWindow` / `EnumChildWindows` 定位 `Shell_TrayWnd` 与 `NotifyIconOverflowWindow` 下的 `ToolbarWindow32`，读取 `TBBUTTON` 与 `TRAYDATA` 获取每个托盘图标对应的 `(hWnd, uID)` 及所属进程名，对匹配规则的图标调用 `Shell_NotifyIconW(NIM_MODIFY, NIF_STATE | NIS_HIDDEN)`。
2. **快捷触发**：使用 `SetWindowsHookEx(WH_MOUSE_LL)` 在 Per-Monitor DPI 感知下监听 `WM_MBUTTONDOWN`，仅命中 `^` 按钮时按 `Ctrl` 状态分别触发临时展开（`SendInput` 点击展开并用定时器监视面板关闭）或打开 WinForms 设置界面。
3. **开机自启**：读写 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `HideTrayIcons` 键值，全程无需 UAC 提权。

## License

[MIT](LICENSE) © 2026 Doubi250
