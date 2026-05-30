# TextSnap

极速截图取词工具 — 一键框选屏幕文字，松手自动复制到剪贴板。

## 用法

1. 下载 `TextSnap.exe`（需要 [.NET 8 运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)）
2. 双击运行，系统托盘出现图标
3. 按下 `Ctrl+Shift+X`
4. 鼠标框选需要识别的文字区域
5. **松手自动复制** — 直接 `Ctrl+V` 粘贴

## 界面

```
┌─ TextSnap  ──── [📌] [✕] ─┐
│                              │
│  按下 Ctrl+Shift+X           │
│  框选区域 → 松手自动复制      │
│                              │
│         [ 退  出 ]           │
└──────────────────────────────┘
```

- **📌 置顶** — 窗口钉在最上层
- **✕ 关闭** — 退出程序
- 拖动标题栏移动窗口

## 快捷键

| 按键 | 功能 |
|------|------|
| `Ctrl+Shift+X` | 触发截图 |
| `ESC` | 取消截图 |

## 技术栈

- C# / .NET 8 / WinForms
- `Windows.Media.Ocr` 内置 OCR 引擎
- 单 exe 发布（~23MB，框架依赖模式）

## 构建

```bash
dotnet publish TextSnap/TextSnap.csproj -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false
```

### 自测试

```bash
dotnet run --project TextSnap/TextSnap.csproj -- --test
```

### 生成图标

```bash
dotnet run --project TextSnap/TextSnap.csproj -- --gen-icon
```

## 许可证

MIT
