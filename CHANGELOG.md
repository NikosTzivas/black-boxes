# Changelog

All notable changes are documented here. Format based on [Keep a Changelog](https://keepachangelog.com/), versions follow [SemVer](https://semver.org/).

## [Unreleased]

### Added
- **Windows version** (C# / WPF): overlay, editor, templates, app / window-title / virtual-desktop scoping, keyword hiding with Windows OCR, tray icon.
- **Linux version** (Python / GTK 3, X11): overlay, editor, templates, app / window-title / workspace scoping.
- CI builds for macOS, Windows and Linux, and a Linux GUI smoke test under a virtual X server.

### Fixed
- CI used a `macos-14` runner label that is not available; it now uses `macos-latest`.

## [0.1.0] - 2026-12-14

First public release (early beta).

### Added
- Transparent, click-through overlay with black boxes on every screen.
- Box editor: draw, move, resize, delete.
- Templates with name, on/off switch and persistence.
- Context scoping by app, tab title and desktop (Space).
- Keyword auto-hide using ScreenCaptureKit and Vision OCR (experimental).
- Small floating control panel that collapses to a pill.
- English and Greek interface.
- Build script, Makefile and GitHub Actions workflow.
