焰 · Pyra HD   |   Windows 独立版 v1.4.0

直接运行 PyraHD.exe。程序内含动画原稿，无需网络、安装程序或 Codex。
运行环境为 Windows 10 或 11，使用系统的 .NET Framework 4.8。

互动
  左键拖动移动位置，滚轮缩放。单击招手，双击跳跃。
  招手时会眨眼并闪出星光，跳跃高度随屏幕上方空间调整，跑步时脚下会弹出火星。
  默认转头看鼠标，停留片刻后回到待机。
  右键勾选「跟着鼠标走」可开启移动跟随。希望固定位置时取消勾选。
  右键「指尖弹火」立即播放。保持「待机时玩火」开启时，
  鼠标停下约 3 秒且达到动作冷却时间后，会自动弹火 6.64 秒。
  启动后最快约 6 秒出现一次，后续间隔至少约 27 秒。
  右键「播放动作」可点播招手、跳跃、工作、等待等动作。

画面
  右键「大小」可选择预设。动态模式建议使用 320 至 520 像素。
  想看大立绘，可选择「显示模式」中的「高清站姿」或「招手原画」。
  静态模式不自动播放动作，切回「动态陪伴」即可恢复。
  最大显示高度受屏幕可用区域限制。放大超过原始帧的尺寸会有一定柔化。

管理
  桌宠或托盘图标的右键菜单可暂时隐藏、置顶、回到右下角或退出。
  双击托盘图标或再次运行程序，可以把她唤回主屏幕右下角。
  退出时设置保存在 %LOCALAPPDATA%\PyraHD\preferences.txt。
  程序不注册开机自启，也不访问或修改 Codex 桌宠。

构建
  在 Windows PowerShell 中切换到源文件目录后运行
  & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" '@assets.rsp' /target:winexe /out:PyraHD.exe Companion.cs Renderer.cs Motion.cs Flame.cs Actions.cs
  使用 /target:exe /define:TEST 并加入 Checks.cs 可运行测试，输出单独命名为 Check.exe。
  同人作品，角色相关权利归原权利人所有。
