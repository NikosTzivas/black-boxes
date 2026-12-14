# Contributing

Thanks for your interest in Black Boxes! Bug reports, ideas and pull requests are welcome.

## Quick start

```bash
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
make run          # build build/BlackBoxes.app and open it
```

Requirements: macOS 14+ and the Xcode Command Line Tools (`xcode-select --install`). There are no third-party dependencies.

## Before you open a pull request

1. Open an issue first for anything bigger than a small fix, so we can agree on the direction.
2. Keep the change focused: one topic per pull request.
3. Make sure `make app` builds without errors.
4. Test by hand: draw a box, switch app / tab / desktop, quit and relaunch.
5. User-visible text goes through `L.t("key")` in `Strings.swift` with both English and Greek entries.

## Code style

- Swift, 4-space indent, no force unwraps unless the failure is truly impossible.
- Small files with one responsibility (see `docs/ARCHITECTURE.md`).
- Comments explain *why*, not *what*.
- Private macOS APIs must stay isolated in `Spaces.swift` and fail safely.

## Reporting bugs

Please include macOS version, Mac model, what you expected and what happened. If it is about a template not matching, include what the panel shows in the "Now:" line.

## Code of Conduct

By participating you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).
