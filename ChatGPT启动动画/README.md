# ChatGPT · 序章 / PROLOGUE

为 Windows 上的 ChatGPT / Codex 桌面入口加一段可交互的启动动画。

**从一个光标，到无限可能。** 黑幕开场 → 暖白纸感 → 墨色轨道 → 几何构建 → 创造开始。包含英语旁白、中文主标题与英文小字。

![启动动画预览](docs/preview.png)

## 下载与安装

从 [Releases](https://github.com/1y149/Kevin/releases/tag/chatgpt-prologue-v1.2.0) 下载 `ChatGPT-Prologue-v1.2.0-win-x64.zip`，完整解压，双击 **安装启动动画.exe**。

安装后照常打开原来的 **ChatGPT / Codex 图标**。不会额外创建一个“启动动画”桌面图标。

- 自动连接当前用户桌面和开始菜单已有的 ChatGPT / Codex 快捷方式。
- 若只有 Microsoft Store 注册的应用而没有普通快捷方式，会在开始菜单添加一个 ChatGPT 入口。
- 原入口先备份，名称和图标保留。程序安装在 `%LOCALAPPDATA%\ChatGPTPrologue`，不需要管理员权限。
- 已安装其它入口包装器时，请先用原包装器恢复入口，再安装本版本。

## 一句话交给 AI 安装

复制下面整句话，发给能下载文件并运行本机程序的 AI 助手；只提供网页聊天的 AI 需要你配合完成本机步骤。

```text
请按 https://github.com/1y149/Kevin/tree/main/ChatGPT启动动画 的说明，帮我在这台 Windows 电脑安装 ChatGPT 启动动画：从对应 Release 下载 Windows x64 安装包和 SHA256SUMS.txt，校验通过后完整解压并运行「安装启动动画.exe」，保留原入口备份，完成后告诉我如何跳过动画和恢复原入口。
```

## 按键与声音

| 操作 | 效果 |
| --- | --- |
| Enter / 空格 | 确认开始，播放中推进下一章，终幕进入应用 |
| Esc / 右上角“直接进入” | 停止旁白并直接进入应用，不等待终幕 |
| 按住 Shift 再打开 | 跳过全部动画 |
| 声音 开 / 关 | 同时控制英语口播与合成提示音 |
| × | 关闭动画，不打开应用 |

五段英语旁白随包提供，不调用在线 TTS。首句固定合成语速，以连续英文朗读；正常推进会给台词留出时间，主动跳章或 Esc 可以打断。标题和说明下方配有英文小字。

Windows 启动器允许自己的离线音频自动播放。直接用浏览器打开 `启动动画.html` 时，浏览器可能要求先点击或按键才允许出声。

## 恢复原入口

双击下载包里的 **恢复原入口.exe**，或运行 `%LOCALAPPDATA%\ChatGPTPrologue\恢复原入口.exe`。

恢复会把原快捷方式按备份的原始字节还原。若某个入口安装后又被你改过，会停止并说明原因，避免覆盖新改动。程序文件和备份保留，方便重新安装或手工归档。

## 适用范围

Windows 10 / 11 **x64**、.NET Framework 4.8、[Microsoft WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。

这是一款独立的入口启动器：不修改 ChatGPT / Codex 安装文件、权限、注册表或服务。只有安装器接入的快捷方式会播放动画；商店注册入口、任务栏中直接固定的原应用、安装目录 EXE、其它未接入入口仍可直接打开原应用。

动画章节表达创作过程，不读取真实的应用启动进度或权限。不是 OpenAI 官方插件。

## 源码与构建

开发者在 Windows PowerShell 或 PowerShell 中运行：

```powershell
& '.\scripts\构建.ps1'
& '.\tests\安装恢复测试.ps1'
```

使用系统 .NET Framework 的 C# 编译器，不需要 npm 或 .NET SDK。首次构建从 NuGet 下载固定的 **Microsoft.Web.WebView2 1.0.2903.40**，校验 SHA-256 后解压；GSAP **3.12.5** 与英语音频随源码提供。

输出在 `build\ChatGPT序章`。`src` 是原生启动器、安装与恢复逻辑，`app` 是独立的离线动画；直接打开 `app\启动动画.html` 即可预览。

`scripts\生成英语口播.ps1` 可以用本机 Microsoft Zira Desktop 重新生成音频。它不是运行或正常构建的必要步骤。

## English

An interactive, offline startup sequence for ChatGPT / Codex desktop shortcuts on Windows. Includes English narration, bilingual typography, keyboard feedback, and instant bypass. Run the installer from the extracted Windows release, then use your original app shortcut. **Esc** enters the app immediately; hold **Shift** while opening to skip the sequence. Run the restore executable to put the original shortcuts back.

## 许可与致谢

本项目原创代码、画面及台词使用 [MIT](LICENSE)。第三方组件保留各自许可，详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。灵感来自 [dsh-startup-screen](https://github.com/6shenhonghong9/dsh-startup-screen) 的仪式感与技术档案风格，未使用其录音。
