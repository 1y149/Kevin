# 来源与边界

Kevin GPT Pet 是 1y149/Kevin 仓库中的独立定制项目，初始公开版本 1.0.0。它不是 claudia-pet、CrossPet、dsh-pet 或 Desktop_Ash 的官方发行版，也不是 OpenAI 官方产品。

代码基于 kirito1207/claudia-pet 0.5.2，其自身基于 CrossPet；保留 MIT 版权与许可。物理实现沿用 dsh-pet 代码，原许可在 upstream 中保留；Codex 事件读取方式参考 Desktop_Ash（MIT）。

本定制新增：Codex 本地事件桥接、OpenAI 桌面窗口识别、默认无名字牌、便携数据目录、持续摇晃判定与普通碰撞不加怒气、GPT 自定义人物与头像、独立的程序/管道/互斥量/更新标签。

人物和头像依据用户提供的参考形象，经 AI 辅助绘制。未随本定制分发上游 Claudia / Clawd 人物图或其软件图标。人物设计与图片不自动适用代码 MIT 许可，详情见 characters/LICENSE.md。原始上游出处文档保存在 upstream，不应把其中旧版美术说明当作本定制的素材来源。

| 来源 | 用途 | 许可记录 |
| --- | --- | --- |
| https://github.com/kirito1207/claudia-pet | Windows/WebView2 桌宠框架基底 | LICENSE |
| https://github.com/lokicorvus/crosspet | 基础代码与窗口机制 | upstream/CrossPet-LICENSE |
| https://github.com/PC2005-cloud/dsh-pet | 拖拽物理与实现参考 | upstream/dsh-pet-LICENSE |
| https://github.com/capturingthe3rd/Desktop_Ash | 本地 rollout 事件读取方式参考 | upstream/Desktop_Ash-LICENSE |
| https://github.com/openai/codex | 事件协议参考 | 上游协议文档 |

内部 Namespace Claudia、character ID claude 等标识为代码兼容而保留，不代表角色身份或官方关联。
