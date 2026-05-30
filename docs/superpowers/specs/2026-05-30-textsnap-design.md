# TextSnap — 极速截图取词工具

**日期:** 2026-05-30
**状态:** 设计定稿

## 概述

TextSnap 是一个 Windows 系统托盘工具，用于极速识别屏幕选中区域中的少量英文文字并自动复制到剪贴板。核心交互是「`Ctrl+Shift+X` → 鼠标框选 → 松手即复制」，无多余弹窗或确认步骤。

## 技术栈

- **语言/框架:** C# / .NET 8 — Windows Forms
- **OCR 引擎:** `Windows.Media.Ocr.OcrEngine`（仅英文，Windows 内置）
- **部署:** 自包含单文件 exe（`dotnet publish -r win-x64 -p:PublishSingleFile=true --self-contained true`）

## 架构

```
TextSnap.exe
├── Program.cs                — 应用程序入口
├── AppContext.cs             — NotifyIcon 托盘管理 + 全局热键注册
├── CaptureOverlay.cs         — 全屏透明遮罩窗口（选取交互）
├── OcrService.cs             — 调用 Windows.Media.Ocr 进行文字识别
└── Assets/
    └── shutter.wav           — 快门提示音（内嵌资源）
```

### 模块职责

| 模块 | 职责 |
|------|------|
| `AppContext` | 初始化托盘图标，注册 `Ctrl+Shift+X` 热键，管理应用生命周期 |
| `CaptureOverlay` | 响应热键后弹出的全屏无边框透明窗口，处理鼠标框选交互 |
| `OcrService` | 对图片执行 OCR，返回识别文字 |
| `Program` | `Main()` 入口，调用 `Application.Run(new AppContext())` |

## 交互流程

```
1. 用户启动 TextSnap.exe
   → 托盘图标出现，热键注册完成
   → 应用待命

2. 用户按下 Ctrl+Shift+X
   → Graphics.CopyFromScreen() 全屏截图（保存到 Bitmap）
   → 弹出 CaptureOverlay 全屏遮罩窗口
     - 窗口全屏、无边框、TopMost
     - 背景以半透明黑色遮罩覆盖桌面
     - 鼠标光标变为十字准星 (Cursors.Cross)

3. 用户框选区域
   - 鼠标左键按下: 记录起点
   - 鼠标拖动: Paint 事件实时绘制选区矩形（蓝色边框 + 半透明填充）
   - 鼠标左键松开: 确定终点

4. 松手自动触发:
   a. 从全屏截图中裁剪选中区域 → 新 Bitmap
   b. OcrService.RecognizeText(bitmap) → string
   c. Clipboard.SetText(result)
   d. 播放 shutter.wav 提示音
   e. 关闭 CaptureOverlay 窗口
   f. 回到托盘待命状态
```

## 关键实现细节

### DPI 感知

**必须启用 DPI 感知**，否则在高 DPI 显示器上全屏截图坐标与鼠标坐标会错位。在 `app.manifest` 或 `Program.cs` 中设置：

```csharp
// Program.cs 入口处
SetProcessDPIAware();  // 或使用 app.manifest 声明 dpiAware = true/pm
```

### 全局热键

使用 P/Invoke `User32.dll` 的 `RegisterHotKey` 方法，注册 `Ctrl+Shift+X`（MOD_CONTROL | MOD_SHIFT, VK_X）。无需 WPF 或第三方库。

### 截图交互

- `CaptureOverlay` 继承 `Form`，设置 `FormBorderStyle = None`，`WindowState = Maximized`，`TopMost = true`
- 实现三个鼠标事件：
  - `MouseDown` — 记录选区起点，设 `_isDragging = true`
  - `MouseMove` — 更新终点坐标，调用 `Invalidate()` 重绘
  - `MouseUp` — 触发识别流程
- 选区绘制：`OnPaint` 中先绘制半透明遮罩，再在选区上「挖空」还原桌面原色，并用蓝色边框高亮

### OCR 服务

```csharp
var engine = OcrEngine.TryCreateFromUserProfileLanguages();
// 强制英文:
var englishLang = new Language("en-US");
var engine = OcrEngine.TryCreateFromLanguage(englishLang);
```

识别结果取 `ocrResult.Text` 直接写入剪贴板。

### 提示音

内嵌 `shutter.wav` 为嵌入式资源，通过 `System.Media.SoundPlayer` 播放。

### 边缘情况：空识别结果

如果用户框选了不含文字的区域，`OcrEngine.RecognizeAsync` 返回的 `OcrResult.Text` 可能为空字符串。处理方式：

- **行为不变**：仍关闭遮罩层、播放提示音、写入空字符串到剪贴板（等同于清空剪贴板）
- 不做差异化反馈（不发出错误提示），维持「松手即了」的肌肉记忆

### 托盘菜单

右键菜单仅一项：「退出」，调用 `Application.ExitThread()`。

## 非功能需求

- **启动速度:** ≤ 1秒
- **OCR 延迟:** 对 ≤ 200×100 像素区域 ≤ 100ms
- **内存占用:** 常驻状态 ≤ 20MB
- **Python 环境:** 无需安装

## 明确不包含

- ❌ 无截图保存/历史记录
- ❌ 无编辑功能（画圈/箭头/标注）
- ❌ 无区域记忆/连续截图
- ❌ 无自动启动注册（用户可自行添加至启动项）
- ❌ 无多语言自动检测

## 构建与部署

```bash
dotnet new winforms -n TextSnap
cd TextSnap
# 编写代码...
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true
# 输出: bin/Release/net8.0-windows/win-x64/publish/TextSnap.exe
```
