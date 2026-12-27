AnimatedScreenSnippets
======================

Quick screen snippets you can share.

AnimatedScreenSnippets is a small Windows tray app for capturing a selected area of your screen and saving it as a lightweight clip (GIF/WebP/AVIF/WebM/AVI).

GitHub: https://github.com/Hoivil/Animated-Screen-Snippets

Why
---
- Faster than a full screen-recording workflow for short clips
- Good for bug repros, quick UI demos, and chat/README snippets
- Portable single-folder app

How to use
----------
1. Run `AnimatedScreenSnippets.exe`
2. Press `Ctrl+Shift+R` (default) to select an area
3. Record, then press `Enter` to save (`Esc` to cancel)

Formats
-------
- GIF works out of the box
- WebP / AVIF / WebM / AVI require `ffmpeg.exe`
  - place `ffmpeg.exe` next to `AnimatedScreenSnippets.exe`, or
  - use Settings -> Download FFmpeg

Notes
-----
- Default save folder: `Pictures\Screen Snippets`
- Settings are stored in `settings.ini` next to the exe
- WebM/AVI can include audio (optional)

Build (Windows)
---------------
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Development
-----------
Built with AI assistance. In fact, ngl, AI just kinda did it while I watched from my corner chair. Kept telling him where to rub and what to pinch for like a week, but still. Feel free to throw me some breadcrumbs 
https://pay.caravelpay.app/l/lnk_4B7VKFDZSO4BVKN5VARZ

License
-------
MIT — see `LICENSE`.
