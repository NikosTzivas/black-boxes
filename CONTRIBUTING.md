# Contributing

Thanks for your interest in Black Boxes! Bug reports, ideas and pull requests are welcome.

## Quick start

```bash
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
```

| Platform | Folder | Build and run |
|---|---|---|
| macOS 14+ | `Sources/BlackBoxes` | `make run` (needs Xcode Command Line Tools) |
| Windows 10+ | `windows/BlackBoxes` | `dotnet run --project windows/BlackBoxes` (needs .NET 8 SDK) |
| Linux (X11) | `linux/blackboxes` | `cd linux && ./run.sh` (needs GTK 3, pycairo, python-xlib) |

Linux has unit tests for the matching rules that need no GUI: `python3 -m unittest discover -s linux/tests`.

## Before you open a pull request

1. Open an issue first for anything bigger than a small fix, so we can agree on the direction.
2. Keep the change focused: one topic per pull request.
3. Make sure the platform you changed builds (CI builds all three).
4. Test by hand: draw a box, switch app / window / desktop, quit and relaunch.
5. User-visible text goes through the localization layer (`Strings.swift`, `Strings.cs`, `strings.py`) with both English and Greek entries.

## Code style

- Swift / C# / Python, 4-space indent, no force unwraps unless the failure is truly impossible.
- Small files with one responsibility (see `docs/ARCHITECTURE.md`).
- Comments explain *why*, not *what*.
- Private or fragile OS APIs must stay isolated (`Spaces.swift`, `Native.cs`) and fail safely.

## Reporting bugs

Please include macOS version, Mac model, what you expected and what happened. If it is about a template not matching, include what the panel shows in the "Now:" line.

## Code of Conduct

By participating you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).
