# Kevin GPT Pet · Kevin 的 GPT 桌面伙伴

![Kevin GPT Pet](docs/preview.png)

Windows 上的白发紫瞳 GPT 形象桌宠，支持拖拽、抛掷、摸头安抚、窗口跟随，以及本机 Codex 聊天的工作状态联动。

**这是 `1y149/Kevin` 中的独立定制项目。它不是 claudia-pet、CrossPet、dsh-pet 或 Desktop_Ash 的官方版本，也不是 OpenAI 官方产品。** 代码来源与本项目改动见 [NOTICE.md](NOTICE.md)。

## 下载与运行

- [下载 Kevin GPT Pet v1.0.0](https://github.com/1y149/Kevin/releases/tag/kevin-gpt-pet-v1.0.0)
- [观看约 69 秒功能演示](https://github.com/1y149/Kevin/releases/download/kevin-gpt-pet-v1.0.0/Kevin-GPT%E6%A1%8C%E5%AE%A0-%E6%BC%94%E7%A4%BA.mp4)

从上述专属 Release 下载 `Kevin-GPT桌宠-v1.0.0-Windows-x64.zip` 和 `SHA256SUMS.txt`，完整解压后双击 **启动Kevin GPT桌宠.cmd**。不要只拿出 EXE；角色、网页、图标和 WebView2 依赖需要一起保留。

Windows x64、.NET Framework 4.8、Microsoft Edge WebView2 Runtime。Windows 11 通常已具备；程序会检查 WebView2 是否存在。

## 一句话交给 AI 安装

复制下面整句话，发给能下载文件、操作本机的 AI 助手：

```text
请按 https://github.com/1y149/Kevin/tree/main/GPT桌宠 的说明，在这台 Windows 电脑安装 Kevin GPT Pet：从 kevin-gpt-pet-v1.0.0 专属 Release 下载 Windows x64 包和 SHA256SUMS.txt，校验一致后完整解压到独立文件夹，检查 .NET Framework 4.8 和 WebView2，缺少时使用微软官方安装包补齐，启动「启动Kevin GPT桌宠.cmd」；如果能确定当前本机 Codex 聊天 UUID，就按说明绑定这个聊天，否则保持默认无绑定；保留现有桌宠与聊天配置，不读取或上传对话正文，最后告诉我安装位置、退出方法和联动状态。
```

AI 需要有本机文件和程序操作能力；只有网页聊天能力的助手无法代为完成安装。

## 能做什么

- 独立待在桌面上，或在位置设置中选择贴着 Codex / ChatGPT 桌面窗口；随窗口移动、缩放、最小化与恢复。
- 单击摸头、拖动摆放、快速松手抛掷、碰边反弹和落地回弹。
- 普通拖动、轻放、碰撞不增加怒气；持续大幅来回晃动才会逐步生气，摸头可安抚。
- 12 个独立二维姿态，配合呼吸、摇摆、弹跳与粒子效果；部分相近状态共用姿态。走路素材为姿势，并非完整行走帧序列。
- 默认不显示名字牌；右键设置；`Ctrl+Alt+H` 隐藏或显示。

演示视频是编排的功能说明画面；窗口跟随和本地事件驱动已在实际 Windows 程序中验证。

## 可选：绑定自己的本地 Codex 聊天

公开包默认**不绑定任何人的聊天**。不绑定也能使用日常互动。

1. 将随包的 `gpt.example.json` 复制到 `程序/data/gpt.json`。
2. 将 `sessionId` 填为自己的本地 Codex 聊天 UUID。
3. 重新启动桌宠，在设置的联动页查看接入状态。

聊天 UUID 对应本机 `%USERPROFILE%/.codex/sessions/` 中 rollout 文件名末尾的 UUID；使用 `CODEX_HOME` 时按该目录查找。本项目只按 UUID 找对应日志，映射任务开始、工具调用、等待回答、完成和中断等事件。读文件、修改文件和命令执行按工具类别映射，批量调用只显示其中一种姿态。

它不会把对话正文、工具参数或执行输出写入桌宠状态文件，不需要 API key。支持有本机 rollout 记录的 Codex 聊天，不适用于浏览器 ChatGPT 网页或云端线程。一个实例绑定一个聊天，更换 UUID 后需重启。

## 与上游如何区分

| 项目 | 本项目的关系 |
| --- | --- |
| Kevin GPT Pet | 本目录维护的 GPT 形象、Codex 接入、交互修复与公开打包版本；版本从 1.0.0 开始 |
| claudia-pet 0.5.2 / CrossPet | Windows/WebView2 桌宠框架的代码来源，保留原版权与 MIT 许可 |
| dsh-pet | 物理实现、角色结构与交互参考，保留代码许可 |
| Desktop_Ash | 本地 rollout 事件读取思路参考，保留 MIT 许可 |

本项目使用独立的 EXE 名、互斥量、管道与更新标签，不会把其他 Kevin 子项目的版本当作桌宠更新。内部部分 `Claudia` 类名与 `claude` 角色 ID 作为代码兼容标识保留，不代表角色身份。

## 构建与检查

在本目录使用 PowerShell 7：

```powershell
pwsh -NoProfile -File scripts/build.ps1
pwsh -NoProfile -File scripts/build.ps1 -CodexTests -Out build/gpt-tests
./build/gpt-tests/KevinGptPet.exe
node scripts/test-drag-gesture.cjs
node scripts/test-physics.cjs
```

产物在 `dist/KevinGptPet/`。构建脚本使用 PowerShell 自带 Roslyn 和系统 .NET Framework，不要求安装 .NET SDK；首次构建下载固定版 WebView2 SDK `1.0.3537.50`。

角色渲染与设置页检查为 `scripts/test-character.cjs`、`scripts/test-settings.cjs`，需要本机 Playwright 与 Edge。

## 许可与素材

代码按 [MIT](LICENSE) 发布，保留上游版权。人物和头像依据提供的参考形象经 AI 辅助绘制，**不自动适用代码 MIT 许可**；见 [人物素材说明](characters/LICENSE.md)、[图标与提示词](icon/README.md)、[第三方来源](NOTICE.md)。

问题反馈请到 [1y149/Kevin Issues](https://github.com/1y149/Kevin/issues)，标题注明 `[Kevin GPT Pet]`，以便与同仓库其他项目区分。
