"""Application entry point."""
from __future__ import annotations

import os
import sys

import gi

# The overlay relies on X11 features (shaped, unmanaged windows). Under Wayland we run through
# XWayland, where it works for X11 / XWayland windows only.
os.environ.setdefault("GDK_BACKEND", "x11")

gi.require_version("Gtk", "3.0")
gi.require_version("Gdk", "3.0")
from gi.repository import Gio, GLib, Gtk  # noqa: E402

from . import APP_ID, context  # noqa: E402
from .overlay import OverlayManager  # noqa: E402
from .panel import Panel  # noqa: E402
from .state import AppState  # noqa: E402


class BlackBoxesApp(Gtk.Application):
    def __init__(self) -> None:
        super().__init__(application_id=APP_ID, flags=Gio.ApplicationFlags.FLAGS_NONE)
        self._state = None
        self._overlay = None
        self._monitor = None
        self._panel = None

    def do_activate(self) -> None:
        if self._panel is not None:       # second launch: bring the panel back
            self._panel.present_again()
            return
        if not context.available():
            sys.stderr.write("Black Boxes needs python-xlib:  pip install python-xlib  "
                             "(or your distro's python3-xlib package)\n")
        self._state = AppState()
        self._overlay = OverlayManager(self._state)
        self._monitor = context.ContextMonitor(self._state)
        wayland = os.environ.get("XDG_SESSION_TYPE", "").lower() == "wayland"
        self._panel = Panel(self._state, self._quit, wayland)
        self.add_window(self._panel)

    def _quit(self) -> None:
        if self._state is not None:
            self._state.persist()
        self.quit()


def main() -> int:
    app = BlackBoxesApp()
    GLib.set_prgname("blackboxes")
    return app.run(sys.argv)
