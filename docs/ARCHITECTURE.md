# Architecture

Black Boxes has **one native app per platform**, all with the same architecture. This document describes the macOS app in detail, then lists what differs on Windows and Linux.

| | macOS | Windows | Linux |
|---|---|---|---|
| Language / UI | Swift, AppKit + SwiftUI | C#, WPF | Python, GTK 3 |
| Overlay | transparent borderless window per screen | two topmost layered windows per screen | unmanaged X11 window per monitor, shaped to the boxes |
| Click-through | `ignoresMouseEvents` | `WS_EX_TRANSPARENT` | empty X11 input shape |
| Foreground app / title | NSWorkspace + Accessibility API | `GetForegroundWindow` (no permission) | EWMH properties via python-xlib |
| Desktop detection | private CGS call | `IVirtualDesktopManager` (documented COM) | `_NET_CURRENT_DESKTOP` |
| Keyword OCR | ScreenCaptureKit + Vision | screen copy + `Windows.Media.Ocr` | not yet |
| Dependencies | none | .NET 8 | GTK 3, pycairo, python-xlib |

## Big picture

```mermaid
flowchart LR
    CM[ContextMonitor<br/>app · tab title · desktop] --> S[(AppState)]
    KS[KeywordScanner<br/>screenshot + OCR] --> S
    P[PanelView<br/>SwiftUI] <--> S
    S --> O[OverlayController<br/>one window per screen]
    S <--> D[(data-v2.json)]
```

`AppState` is the single source of truth. Everything else either **writes facts** into it (the monitor and scanner), **edits** it (the panel and the box editor) or **renders** it (the overlay).

## Components

| File | Responsibility |
|---|---|
| `Model.swift` | `Box`, `Template`, `Scope` data types (all `Codable`). |
| `AppState.swift` | State, the matching rules, persistence to JSON. |
| `Overlay.swift` | `OverlayWindow` per screen and `BoxesView` (drawing + editing). |
| `ContextMonitor.swift` | Polls the frontmost app, its window title (Accessibility API) and the desktop. |
| `KeywordScanner.swift` | ScreenCaptureKit screenshot, Vision OCR, keyword rectangles. |
| `Panel.swift` / `PanelView.swift` | Floating control panel and its SwiftUI content. |
| `Spaces.swift` | Private CoreGraphics calls to read the current desktop. |
| `Strings.swift` | English / Greek texts. |

## When is a template shown?

```mermaid
flowchart TD
    A[Template] --> B{Enabled?}
    B -- no --> X[Hidden]
    B -- yes --> C{Same app?}
    C -- no --> X
    C -- yes --> D{Tab title matches<br/>or unknown?}
    D -- no --> X
    D -- yes --> E{Same desktop<br/>or unknown?}
    E -- no --> X
    E -- yes --> V[Shown]
```

"Unknown" (no Accessibility permission, failed title read, desktop API failure) **fails open**: the boxes are shown rather than hidden, because showing too much is safer than leaking.

### Title matching

Tab titles change constantly (`(183) Chat | #general`). Before comparing, `cleanTitle` strips unread counters such as `(183)` or `[5]`, leading bullets and extra spaces. The filter is split on `| — •` and **every** segment must appear in the title (case-insensitive).

## Overlay windows

- One borderless transparent `NSWindow` per screen at level `.screenSaver`, so it is above the menu bar and full-screen apps.
- `collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]`: the same window exists on every desktop. That is why the boxes can lag for a moment after a desktop swipe, and why a per-desktop window is on the roadmap.
- **Locked mode:** `ignoresMouseEvents = true` (click-through).
- **Edit mode:** the window takes mouse and keyboard. `Esc` ends editing, `Delete` removes the selected box.
- Boxes are stored in **normalized coordinates** (0…1, top-left origin) per screen index, so they survive resolution changes.

## Keyword scanner

```mermaid
sequenceDiagram
    participant T as Timer (1.2 s)
    participant SC as ScreenCaptureKit
    participant V as Vision OCR
    participant S as AppState
    T->>S: active keywords?
    S-->>T: ["password", "token"]
    T->>SC: screenshot (own windows excluded)
    SC-->>T: CGImage
    T->>V: recognize text lines
    V-->>T: lines + bounding boxes
    T->>S: rectangles from keyword to end of line
```

Our own windows are excluded from the screenshot. Otherwise the black boxes would cover the text and the scanner would stop finding it.

## Context monitor

Polls every 0.12 s on the main run loop (`.common` mode), and also reacts to app-activation and Space-change notifications. Reading the window title can block, so it runs on a background queue with a 0.25 s Accessibility timeout. If a read fails (for example a file dialog is open) the **last known title is kept**, so the boxes do not jump to the wrong tab.

When Black Boxes itself is frontmost (edit mode, dialogs), the previous real context is kept.

## Persistence

`~/Library/Application Support/BlackBoxes/data-v2.json`, written after each change. Nothing is sent over the network. Detected keyword rectangles are never persisted.

## Known limitations

See the *Limitations* section in the [README](../README.md#limitations--please-read).

## Windows specifics

- **Two overlay layers per screen.** Static boxes live in one window; keyword boxes live in a second window that is excluded from screen capture (`SetWindowDisplayAffinity` with `WDA_EXCLUDEFROMCAPTURE`). The OCR copies the screen, so it must not see its own boxes. Side effect: keyword boxes are not visible in screen sharing.
- **Virtual desktops.** Ordinary windows belong to exactly one desktop. `IVirtualDesktopManager.MoveWindowToDesktop` works for windows of the calling process, so the overlays are moved to the desktop of the foreground window whenever it changes.
- **Shell windows** (taskbar, Alt+Tab, Start) are ignored as "foreground", otherwise clicking the taskbar would hide boxes while the app is still visible.
- **DPI.** The manifest declares PerMonitorV2 and the overlays are placed with `SetWindowPos` in physical pixels.

## Linux specifics

- **Shape instead of transparency.** The overlay window is override-redirect (unmanaged, so it is above panels and fullscreen windows) and its X11 *bounding shape* is the union of the boxes. Nothing but the boxes is ever drawn, so no compositor is needed, and the empty *input shape* makes it click-through.
- Unmanaged windows can end up below a window that was just raised, so they are re-raised twice a second.
- **Editing** uses a separate fullscreen translucent toplevel window per monitor (needs a compositor).
- **Wayland.** The app forces `GDK_BACKEND=x11`. Under Wayland it only sees XWayland windows.
