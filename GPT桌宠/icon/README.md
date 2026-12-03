# GPT 桌宠图标

本定制版使用白发、紫瞳、龙角的 GPT 人物头像，替换上游 Claudia 抱 Clawd 图标。
通过内置 image_gen，以本项目 characters/claude/idle.png 为角色参考生成透明头像；随后仅做 PNG / WebP / ICO 格式与尺寸转换。

- AppIcon.png：透明头像原图。
- icon-source.webp：同一头像的无损 WebP。
- AppIcon.ico：16、20、24、32、40、48、64、128、256 像素版本。

scripts/build.ps1 把 ICO 嵌入 EXE；托盘读取程序旁的 AppIcon.ico，两处使用相同的 GPT 图标。

## 实际生成提示词

Edit the supplied GPT desktop pet character into a polished Windows tray/application icon. The supplied image is the character identity reference and edit target. Preserve precisely her white/silver hair with pale lavender shadows, purple eyes, two small white dragon horns, central hair tuft, pointed ears and the white knot hair ornament on her right side. Keep the same chibi anime linework, proportions and personality. Reframe to a large, centered HEAD AND VERY SMALL SHOULDERS portrait, with the head filling almost all of the square, so it remains recognizable at 16px and 24px. Friendly calm expression. Keep the horns, tuft and ornament wholly inside a small transparent safety margin. Crisp silhouette and slightly stronger muted deep-purple outline for tiny-size readability, pearl-white and lavender color palette. No text, no letters, no product logos, no orange or red-haired characters, no plush toy, no full body, no wings spreading beyond the portrait, no badge or circular colored background. Fully transparent background with clean alpha; no gray field, glow or drop shadow outside the silhouette. Produce one square icon portrait.
