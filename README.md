<div align="center">

<img src="docs/assets/icon.png" width="120" alt="Black Boxes icon">

# Black Boxes

**Hide what's private on your Mac screen — in cafés, trains and shared offices.**

Draw black boxes over your screen, save them as templates, and let Black Boxes show them only in the right app, tab and desktop.

[![Build](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml/badge.svg)](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml)
![Platform](https://img.shields.io/badge/macOS-14%2B-black?logo=apple)
![Swift](https://img.shields.io/badge/Swift-5.9-F05138?logo=swift&logoColor=white)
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
| 🔎 **Keyword auto-hide** *(experimental)* | Type words like `password, token`. Black Boxes finds them on screen with OCR and hides them to the end of the line. |
| 🫥 **Click-through** | Boxes never block your mouse or keyboard. |
| 🪟 **Tiny control panel** | A small pink window you can collapse to a pill. Shown only while the app is active. |
| 🌍 **English and Greek UI** | Follows your system language. |

## Install

There are no signed releases yet, so build from source (about one minute):

```bash
# 1. Command Line Tools (skip if you already have Xcode or the tools)
xcode-select --install

# 2. Get the code
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes

# 3. Build and launch
make run
```

`make app` builds `build/BlackBoxes.app`. Drag it to `/Applications` if you like.

### Permissions

macOS asks for two permissions. Black Boxes works without them but with less precision:

| Permission | Used for | Needed |
|---|---|---|
| **Accessibility** | Reading the active app and its tab title, so boxes follow the right tab. | Recommended |
| **Screen Recording** | Taking a screenshot to find keywords with OCR. The image stays in memory and is never saved or sent. | Only for keyword hiding |

After rebuilding, macOS may treat the app as new. If the panel shows a permission warning although it is enabled, remove the entry in *System Settings → Privacy & Security* and add it again.

## How to use

1. Open the app. The pink panel appears in a corner.
2. Press **Edit boxes**, drag on the screen to draw boxes. `Delete` removes the selected box, `Esc` finishes.
3. Boxes are saved to the template and tied to the current app, tab and desktop.
4. Switch away: the boxes disappear. Come back: they return.
5. Optional: add **keywords** to a template to hide matching text automatically.

> **Tip:** if a template stops matching (for example a site changed its tab title), press **Re-capture** in the template settings.

## How it works

```
 ┌────────────┐   app · tab title · desktop    ┌──────────────┐
 │ Context    │ ─────────────────────────────▶ │  AppState    │
 │ Monitor    │                                │ (templates)  │
 └────────────┘                                └──────┬───────┘
 ┌────────────┐   keyword rectangles                  │ which boxes match?
 │ Keyword    │ ─────────────────────────────▶        ▼
 │ Scanner    │                              ┌──────────────────┐
 └────────────┘                              │ Overlay windows  │  one per screen,
                                             │ (click-through)  │  above everything
                                             └──────────────────┘
```

More detail and diagrams in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Limitations — please read

Black Boxes is an **early beta** and it is honest about what it is:

- **It protects against people looking at your screen, not against software.** Whole-display screen sharing and recording also show the boxes. But *window* or *tab* capture (Zoom "share window", Chrome tab sharing, OBS window capture) bypasses the overlay, and an app with Screen Recording permission can capture windows individually. It is **not a security boundary**.
- **Keyword OCR is experimental.** It runs about every 1–2 seconds, so new text can be visible briefly. It matches inside words (`key` also matches `keyboard`) and works best on English text.
- **Desktop detection uses a private macOS API** (the same one used by many window managers). It may break in a future macOS version. When it fails, Black Boxes treats the desktop as unknown and does not restrict by desktop.
- When you swipe between desktops there can be a short delay before boxes follow.
- Developed and tested on Apple Silicon with macOS 14+. Intel is untested.
- The app is ad-hoc signed, not notarized.

## Roadmap

- [ ] Global hotkey to hide everything instantly (panic button)
- [ ] One overlay window per desktop to remove the swipe delay
- [ ] Match browser tabs by URL
- [ ] Signed and notarized releases
- [ ] Import / export templates

Ideas and pull requests are welcome, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Project structure

```
Sources/BlackBoxes/
├── main.swift            app entry point
├── Model.swift           Box, Template, Scope
├── AppState.swift        state, matching rules, persistence
├── Overlay.swift         transparent click-through windows + editor
├── ContextMonitor.swift  frontmost app, tab title, desktop
├── KeywordScanner.swift  screenshot + Vision OCR
├── Panel.swift           floating control panel window
├── PanelView.swift       SwiftUI interface
├── Spaces.swift          desktop (Space) detection
└── Strings.swift         English / Greek texts
```

Your templates live in `~/Library/Application Support/BlackBoxes/data-v2.json`. Nothing leaves your Mac.

## License

[MIT](LICENSE) © 2026 Nikos Tzivas
