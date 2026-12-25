# 北京时间小窗 · Beijing Clock Widget

C# WinForms 手写的桌面小窗时钟：单 exe、不联网（天气为本地演算的动态装饰层）、不写注册表。

当前版本：**v1.3.14**（单 exe，下载即用）

## 功能

**时钟**
- 北京时间，12 / 24 小时制可切
- 桌面小窗常驻，可拖动摆放、置顶

**动态天气装饰层（纯自绘）**
- 雾、雨、雪、阳光、彩虹，可叠加
- 玻璃质感背景下与背景联动，透明档下同样可读

**闹钟**
- 设定时刻响铃，弹窗提醒 + 铃声
- 可设置重复 / 稍后再响

**主题**
- 内置主题库，整套配色切换（主色 / 辅色 / 玻璃层一起换）
- 玻璃设置面板单独调透明度

## 目录

```
source/
  BjClock.cs           主窗体、时钟绘制、天气层（雾/雨/雪/阳光/彩虹动效引擎）
  AlarmForm.cs         闹钟设置与列表
  RingAlert.cs         响铃提醒窗
  ThemeLibForm.cs      主题库窗口
  Palette.cs           调色板与配色表
  GlassSettings.cs     玻璃 / 透明度设置
  AssemInfo.cs         版本信息
  clock.ico            窗口图标
```

## 编译

```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe ^
  /platform:anycpu /optimize+ /out:北京时间小窗.exe /win32icon:source\clock.ico ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  source\BjClock.cs source\AlarmForm.cs source\RingAlert.cs source\ThemeLibForm.cs ^
  source\Palette.cs source\GlassSettings.cs source\AssemInfo.cs
```

## 说明

- 仅支持 Windows。
- 天气为界面装饰动画，不是真实气象数据。
- 编译产物、界面截图与旧备份未随本仓库发布。

MIT License
