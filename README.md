<p align="center"><img src="assets/logo.png" width="74" alt="LumaPane"></p>

<h1 align="center">LumaPane</h1>

<p align="center">Live wallpapers for Codex Desktop on Windows</p>

<p align="center"><a href="README.zh-CN.md">简体中文</a> · <a href="https://github.com/Lucky648/LumaPane/releases/latest">Download v2.1</a> · <a href="docs/demo.mp4">16-second gallery demo</a> · <a href="QUICKSTART.md">Quick start</a></p>

![LumaPane showing Aurora Post and the featured scene collection](docs/gallery-en.png)

Choose a landscape, click **Apply**, then switch back to Codex. Rain falls over a skyline, meteors cross the sky and reflections move on the water. The background dims as you type and hides when you switch apps.

## Three ways to fill your gallery

1. **Start with 27 scenes.** Original 1920 × 1080 illustrations come with live effects. No Steam account or Wallpaper Engine installation is required.
2. **Bring your own files.** Drop a picture, video or folder on the gallery. Set the focal point, motion speed, zoom and opacity for each scene. Windows Media Foundation handles video playback. H.264 MP4 is recommended.
3. **Find your subscriptions.** LumaPane reads local Steam library locations and refreshes the gallery every minute. The [original collection](collections/LumaPane-Original-Collection.json) lists the 26 Steam Workshop items and the Pixabay illustration that inspired the private edition. Open **… → Browse 27 original credits** for the source pages. Some scene packages support still images only. Web projects show thumbnails.

## Get started

Choose the installer or extract the entire portable ZIP from [Releases](https://github.com/Lucky648/LumaPane/releases). Both packages include all 27 scenes. The standalone wallpapers ZIP is optional. Use Windows 10/11 x64 with .NET Framework 4.8 recommended. The app is unsigned.

The tray app draws a click-through layer over the active Codex window. It leaves the Codex installation and account settings untouched. It uses recent input timing and pointer movement to estimate activity. Wallpaper selections and settings stay on the device. Sharing favorites exports IDs and filenames, so review the list before sharing.

[Playback settings](docs/options-en.png) let you adjust the default 5-second intro, 30-minute cycle and 30-second idle threshold. Optional shortcuts and launch at sign-in start disabled. **Hide** removes the layer for screen sharing. If Starlight is already running, LumaPane stays in preview mode until you exit Starlight.

## Build and test

On Windows x64 with Python 3.9+ and the .NET Framework compiler, run `python build/release.py` from a fresh checkout. The script creates a new `dist` directory, compiles the app and installer, compares extracted files, runs isolated desktop checks and creates SHA-256 hashes. Choose a fresh output folder and optionally add an H.264 test file with `python build/release.py dist-next sample.mp4`. Artwork is checked in. Regeneration with `python build/art.py` requires Pillow and NumPy.

## Origin

Created by [Lucky648](https://github.com/Lucky648) with OpenAI Codex. The project began as **星夜领航员 · Starlight Assistant** on November 18, 2026. The first version turned a sketch into a full-color opening scene. A dynamic gallery followed on December 16, 2026. LumaPane carries this idea into the open-source edition.

[GPL-3.0-only](LICENSE) · [Attribution](NOTICE) · [Third-party credits](THIRD_PARTY_NOTICES.md) · [Contributing](CONTRIBUTING.md)

An independent project, unaffiliated with OpenAI.
