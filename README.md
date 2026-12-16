<div align="center">

<img src="docs/assets/icon.png" width="120" alt="Black Boxes icon">

# Black Boxes

**Hide what's private on your screen — in cafés, trains and shared offices.**

macOS · Windows · Linux (X11)

Draw black boxes over your screen, save them as templates, and let Black Boxes show them only in the right app, tab and desktop.

[![Build](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml/badge.svg)](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml)
![Platform](https://img.shields.io/badge/macOS%20%C2%B7%20Windows%20%C2%B7%20Linux-black)
![Swift](https://img.shields.io/badge/Swift-F05138?logo=swift&logoColor=white)
![C#](https://img.shields.io/badge/C%23-512BD4?logo=dotnet&logoColor=white)
![Python](https://img.shields.io/badge/Python-3776AB?logo=python&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-E05C99)
![Status](https://img.shields.io/badge/status-early%20beta-orange)

**English** · [Ελληνικά](README.el.md)

<img src="docs/assets/banner.png" alt="Black Boxes banner" width="720">

</div>

---

## Why

You work on a laptop in public. An API key in a terminal, a bank balance in a tab, a private chat in the corner: anyone behind you can read it. Privacy screens help, but they don't hide *only the part you care about*.

Black Boxes puts opaque boxes over exactly those areas, and remembers **where** they belong, so they don't get in your way anywhere else.

## Features

| | |
|---|---|
| ⬛ **Draw boxes** | Drag to draw, move, resize and delete boxes on any screen. |
| 💾 **Templates** | Save sets of boxes with a name and switch them on or off. |
| 🧭 **Context aware** | A template shows only in the **app**, **tab** (title match) and **desktop (Space)** where you made it. |
| 🔎 **Keyword auto-hide** *(experimental, macOS + Windows)* | Type words like `password, token`. Black Boxes finds them on screen with OCR and hides them to the end of the line. |
| 🫥 **Click-through** | Boxes never block your mouse or keyboard. |
| 🪟 **Tiny control panel** | A small pink window you can collapse to a pill. Shown only while the app is active. |
| 🌍 **English and Greek UI** | Follows your system language. |
| 💻 **Three platforms** | Native app for each: Swift (macOS), C# / WPF (Windows), Python / GTK (Linux). |

## Install

There are no signed releases yet. Download a build from the
[Releases](https://github.com/NikosTzivas/black-boxes/releases) page when one exists, or build from source.

### macOS (14 or newer)

```bash
xcode-select --install        # once, if you have no developer tools
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
make run                      # builds build/BlackBoxes.app and opens it
```

macOS asks for two permissions. Black Boxes works without them but with less precision:

| Permission | Used for | Needed |
|---|---|---|
| **Accessibility** | Reading the active app and its tab title, so boxes follow the right tab. | Recommended |
| **Screen Recording** | Taking a screenshot to find keywords with OCR. The image stays in memory and is never saved or sent. | Only for keyword hiding |

After rebuilding, macOS may treat the app as new. If the panel shows a permission warning although it is enabled, remove the entry in *System Settings → Privacy & Security* and add it again.

### Windows (10 version 2004 or newer, 11)

Needs the [.NET 8 SDK](https://dotnet.microsoft.com/download):

```powershell
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
dotnet run --project windows/BlackBoxes -c Release
```

To make a single `BlackBoxes.exe` that needs no .NET installed:

```powershell
dotnet publish windows/BlackBoxes -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o dist
```

No special permissions are needed. The panel is a normal window with a tray icon; closing it hides it to the tray.
Keyword hiding uses the built-in Windows OCR, so an OCR language must be installed (English usually is).

### Linux (X11)

```bash
# 1. dependencies
sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-3.0 python3-xlib   # Debian / Ubuntu
# sudo dnf install python3-gobject gtk3 python3-cairo python3-xlib         # Fedora
# sudo pacman -S python-gobject gtk3 python-cairo python-xlib              # Arch

# 2. run
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes/linux
./run.sh            # or ./install.sh to add it to your application menu
```

Editing boxes needs a compositing window manager (GNOME, KDE, XFCE with compositing, Cinnamon, i3 + picom, …).

## How to use

1. Open the app. The pink panel appears in a corner (on Windows and Linux it is also in the taskbar).
2. Press **Edit boxes**, drag on the screen to draw boxes. `Delete` removes the selected box, `Esc` finishes.
3. Boxes are saved to the template and tied to the current app, tab and desktop.
4. Switch away: the boxes disappear. Come back: they return.
5. Optional (macOS and Windows): add **keywords** to a template to hide matching text automatically.

> **Tip:** if a template stops matching (for example a site changed its tab title), press **Re-capture** in the template settings.

## How it works

```mermaid
flowchart LR
    CM["👁️ Context Monitor<br/><i>which app, tab and desktop is active</i>"]
    KS["🔎 Keyword Scanner<br/><i>OCR finds your keywords</i>"]
    ST[("🗂️ AppState<br/><i>templates · boxes · scopes</i>")]
    OV["🖥️ Overlay windows<br/><i>one per screen · click-through · above everything</i>"]
    US["🙋 You: draw and edit boxes"]

    CM -- "① app · title · desktop" --> ST
    KS -- "② keyword rectangles" --> ST
    US -- "draw · edit" --> ST
    ST -- "③ which boxes match?" --> OV

    classDef watch fill:#e0f2fe,stroke:#0284c7,color:#0c4a6e
    classDef state fill:#fce7f3,stroke:#db2777,color:#831843
    classDef draw fill:#1f2937,stroke:#111827,color:#f9fafb
    classDef user fill:#f3f4f6,stroke:#9ca3af,color:#374151
    class CM,KS watch
    class ST state
    class OV draw
    class US user
```

More detail and diagrams in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Limitations — please read

Black Boxes is an **early beta** and it is honest about what it is:

**All platforms**
- **It protects against people looking at your screen, not against software.** It is **not a security boundary**. Whether recordings contain the boxes depends on how the capture is made (see below).
- **Never rely on it alone** for something that would really hurt if seen.

**macOS** (developed and tested here, Apple Silicon, macOS 14+)
- Whole-display sharing and recording show the boxes. *Window* or *tab* capture (Zoom "share window", Chrome tab sharing, OBS window capture) bypasses the overlay, and an app with Screen Recording permission can capture windows individually.
- Desktop (Space) detection uses a private API that may break in a future macOS. When it fails, the desktop is treated as unknown.
- The overlay is one window for all desktops, so after a desktop swipe there can be a short delay before boxes follow.
- Ad-hoc signed, not notarized.

**Windows** (new, written without access to a Windows machine: expect rough edges)
- Boxes are shown in screen sharing and recordings. Boxes created by **keyword hiding** are drawn in a window that is *excluded from capture* (otherwise the OCR could not read the text underneath), so they do **not** appear in shared screens.
- Windows has no "show on all desktops" flag for ordinary windows, so the overlay is moved to the current virtual desktop when you switch. There can be a short delay.
- Exclusive-fullscreen games and some protected video surfaces draw above or around the overlay.
- Per-window titles come from the window title bar, so browser tabs are matched by the active tab title (for example `Inbox - Mail - Google Chrome`).

**Linux** (new, written without access to a Linux desktop: expect rough edges)
- Works on **X11**. On **Wayland** the app runs through XWayland and only sees X11 / XWayland windows. Native Wayland windows are not detected and the overlay may not appear above them.
- **No keyword hiding yet.**
- Editing boxes needs a compositing window manager.
- Screen sharing: boxes are real windows, so whole-screen capture shows them; per-window capture does not.

**Keyword OCR (macOS and Windows) is experimental.** It runs about every 1–2 seconds, so new text can be visible briefly. It works best on English text. On macOS it also matches inside words (`key` finds `keyboard`).

## Roadmap

- [ ] Global hotkey to hide everything instantly (panic button)
- [ ] One overlay window per desktop to remove the swipe delay (macOS)
- [ ] Keyword hiding on Linux
- [ ] Native Wayland support (layer-shell)
- [ ] Match browser tabs by URL
- [ ] Signed and notarized releases
- [ ] Import / export templates

Ideas and pull requests are welcome, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Project structure

```
Sources/BlackBoxes/     macOS app (Swift, AppKit + SwiftUI)
windows/BlackBoxes/     Windows app (C#, WPF)
linux/blackboxes/       Linux app (Python, GTK 3 + python-xlib)
docs/                   architecture, assets
scripts/  Makefile      macOS build
.github/workflows/      CI for all three platforms
```

The three apps share the same ideas and file layout (state, overlay, context monitor, panel) but no code. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

Your templates are stored locally and never leave your computer:

| | |
|---|---|
| macOS | `~/Library/Application Support/BlackBoxes/data-v2.json` |
| Windows | `%APPDATA%\BlackBoxes\data-v1.json` |
| Linux | `~/.config/blackboxes/data-v1.json` |

## License

[MIT](LICENSE) © 2026 Nikos Tzivas
