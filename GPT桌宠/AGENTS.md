# 项目事实

- 独立项目：Kevin GPT Pet；仓库路径 `GPT桌宠/`，不修改相邻 ChatGPT 启动动画项目。
- Windows x64，.NET Framework 4.8，WinForms/WPF + WebView2；PowerShell 7 自带 Roslyn 编译。
- 构建：`pwsh -NoProfile -File scripts/build.ps1`；输出 `dist/KevinGptPet/`。
- 事件与更新标签检查：`scripts/build.ps1 -CodexTests -Out build/gpt-tests`，然后运行 `build/gpt-tests/KevinGptPet.exe`。
- 拖动与物理：`node scripts/test-drag-gesture.cjs`、`node scripts/test-physics.cjs`。
- 不能提交 `data/`、本地聊天ID、rollout、日志、缓存、凭据、编译产物或个人路径。公开包默认无聊天绑定。
- 程序/互斥量/管道使用 KevinGptPet；更新只识别 `kevin-gpt-pet-v*`，不能读取其他项目的版本。
- 保留上游 MIT 版权、来源和参考关系；不能将定制版写成上游或 OpenAI 官方产品。
- 角色图像、图标与代码许可分开说明；不把原版 Claudia 美术说明套到本定制形象。
