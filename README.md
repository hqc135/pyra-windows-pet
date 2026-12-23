# 焰 · Pyra HD for Windows

[Codex 桌宠版 ↗](https://github.com/hqc135/pyra-codex-pet) · 在 Codex 中使用焰的动态桌宠。

《异度神剑 2》焰的非官方 Windows 高清桌宠。她会跟着光标转头，挥手时眨眼，闲下来还会在指尖弹火。程序离线运行，动画素材已内置。

**[下载 PyraHD.exe](https://github.com/hqc135/pyra-windows-pet/releases/latest/download/PyraHD.exe)** · [高清动作预览](https://github.com/hqc135/pyra-windows-pet/releases/latest/download/PyraHD-Motion.mp4) · [源码包](https://github.com/hqc135/pyra-windows-pet/releases/download/v1.4.0/PyraHD-Source.zip?rev=d3346a2) · [SHA-256](https://github.com/hqc135/pyra-windows-pet/releases/download/v1.4.0/SHA256SUMS?rev=d3346a2) · [发布页](https://github.com/hqc135/pyra-windows-pet/releases/latest)

![招手、跳跃、向右跑和向左跑](preview/windows-motion.gif)

## 开始使用

在安装了 .NET Framework 4.8 的 Windows 10 或 11 上，将 PyraHD.exe 保存到固定目录，双击运行。升级时先从托盘退出旧版，再替换程序。偏好设置保存在 `%LOCALAPPDATA%\PyraHD\preferences.txt`。

| 操作 | 效果 |
| --- | --- |
| 单击 / 双击 | 眨眼招手 / 跳跃 |
| 左键拖动 / 滚轮 | 移动位置 / 调整大小 |
| 右键 → 跟着鼠标走 | 开启或关闭移动跟随 |
| 右键 → 指尖弹火 | 立即播放 6.64 秒的玩火动作 |
| 双击托盘图标 | 唤回主屏幕右下角 |

如需登录后自动启动，按 Win + R，输入 `shell:startup`，将 PyraHD.exe 的快捷方式放进打开的文件夹。删除快捷方式即可取消。更多选项见[使用说明](README.txt)。

![指尖弹火](preview/fire.gif)

## Build & test

A standalone, offline Windows desktop companion. Download PyraHD.exe from [Releases](https://github.com/hqc135/pyra-windows-pet/releases). Click to wave, double-click to jump, drag to move, and scroll to resize.

在 64 位 Windows 上从仓库根目录运行以下 PowerShell 命令。测试程序会创建临时窗口并在当前目录写入测试帧。

~~~powershell
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc '@assets.rsp' /target:winexe /out:PyraHD.exe Companion.cs Renderer.cs Motion.cs Flame.cs Actions.cs
& $csc '@assets.rsp' /target:exe /define:TEST /out:Check.exe Companion.cs Renderer.cs Motion.cs Flame.cs Actions.cs Checks.cs
.\Check.exe
~~~

## 来源与许可

本仓库从 [原仓库提交 6d6d3e5 的 Windows 目录](https://github.com/hqc135/pyra-codex-pet/tree/6d6d3e5706301366bbc0ca52e5fa9632e8023a7e/windows) 独立发布。代码和文档采用 [MIT 许可](LICENSE)。角色、插画、图标与动画素材不在 MIT 授权范围内。本项目为 AI 辅助创作的非官方同人作品，相关权利归各自权利人所有。
