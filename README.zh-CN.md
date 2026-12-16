<p align="center"><img src="assets/logo.png" width="74" alt="流光窗境"></p>

<h1 align="center">LumaPane · 流光窗境</h1>

<p align="center">为 Windows 版 Codex 桌面应用增添动态壁纸。</p>

<p align="center"><a href="README.md">English</a> · <a href="https://github.com/Lucky648/LumaPane/releases/latest">下载 v2.1</a> · <a href="docs/demo.mp4">16 秒图库演示</a> · <a href="QUICKSTART.md">使用指南</a></p>

![流光窗境中文图库，正在预览极光来信](docs/gallery-zh.png)

选中一幅画，点击「应用到 Codex」，再切回 Codex。雨丝落在城市上空，流星掠过山脊，海面闪着微光。输入时，画面自动变淡。切换到其他应用时，背景收起，停止解码。

## 三种素材来源

1. **27 幅原创风景**。程序为 1920 × 1080 的插画实时绘制动态效果。无需安装 Steam 或 Wallpaper Engine。
2. **本地图片和视频**。拖入文件或文件夹，点击预览区的调整图标，单独设置焦点、缩放、速度和不透明度倍率。视频使用 Windows 自带的媒体组件，推荐 H.264 MP4。
3. **创意工坊收藏**。自动发现本机 Steam 库，每分钟扫描新增素材。点开顶部「…」可查看[原版 27 项清单](collections/LumaPane-Original-Collection.json)及来源。原版清单包含 26 个 Workshop 项目和 1 幅 Pixabay 插画的链接。部分场景包支持静态底图，网页项目仅显示预览图。

## 使用与设置

在 [Releases](https://github.com/Lucky648/LumaPane/releases) 选择安装版或完整解压便携版，均已内置原创图库。独立壁纸包可按需下载。适用 Windows 10/11 x64，建议使用 .NET Framework 4.8。程序未签名。

默认开场 5 秒，每 30 分钟切换壁纸，空闲 30 秒后恢复完整动态。在[播放设置](docs/options-zh.png)可以调整这些数值。快捷键和登录启动默认关闭。需要截图时点击「纯净模式」。原版星夜领航员正在运行时，LumaPane 仅预览，避免双层覆盖。

助手使用独立透明窗口，不修改 Codex 文件或账户设置。输入状态依据操作时间与鼠标位置估算。收藏与偏好保存在本机，分享导出的收藏清单前请核对文件名。

## 源码与来源

Windows x64 下准备好 Python 3.9 以上版本及 .NET Framework 编译器，执行 `python build/release.py` 即可在新的 dist 目录内构建、比对安装包内容、执行隔离测试并生成校验值。已包含插画，重新生成时需另装 Pillow 和 NumPy。

本项目由 [Lucky648](https://github.com/Lucky648) 使用 OpenAI Codex 辅助开发。2026 年 11 月 18 日，初版「星夜领航员」实现了从线稿逐渐上色的开场画面。12 月 16 日，项目加入动态图库和智能轮播，随后以 LumaPane 的名称筹备开源。

[GPL-3.0-only](LICENSE) · [项目署名](NOTICE) · [第三方来源](THIRD_PARTY_NOTICES.md) · [贡献指南](CONTRIBUTING.md)

本项目独立开发，与 OpenAI 无隶属关系。
