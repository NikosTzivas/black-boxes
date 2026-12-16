"""Opens the real GTK windows under a virtual X server and walks through the main states.

Run in CI:  xvfb-run -a python3 linux/tests/smoke_gtk.py
Exit code 1 if any exception was raised inside a GTK callback.
"""
import os
import sys
import tempfile

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
os.environ["GDK_BACKEND"] = "x11"

import gi  # noqa: E402

gi.require_version("Gtk", "3.0")
from gi.repository import GLib, Gtk  # noqa: E402

from blackboxes import context  # noqa: E402
from blackboxes.model import Box, Context  # noqa: E402
from blackboxes.overlay import OverlayManager  # noqa: E402
from blackboxes.panel import Panel  # noqa: E402
from blackboxes.state import AppState  # noqa: E402

errors = []


def hook(kind, value, tb):
    import traceback
    errors.append("".join(traceback.format_exception(kind, value, tb)))
    sys.stderr.write(errors[-1])


sys.excepthook = hook

state = AppState(os.path.join(tempfile.mkdtemp(), "data.json"))
state.set_context(Context("smoke", "Smoke", "Smoke test"))
overlay = OverlayManager(state)
panel = Panel(state, Gtk.main_quit, wayland=True)
monitor = context.ContextMonitor(state)

state.new_template("Smoke")
state.set_editable_boxes(0, [Box(0.1, 0.1, 0.3, 0.2)])

steps = [
    lambda: state.start_editing(),
    lambda: state.set_editing(False),
    lambda: state.set_collapsed(True),
    lambda: state.set_collapsed(False),
    lambda: state.toggle_visible(),
    lambda: state.toggle_visible(),
    lambda: state.clear_selected_boxes(),
    lambda: state.delete(state.selected_id),
]


def run(i=0):
    if i < len(steps):
        steps[i]()
        GLib.timeout_add(250, run, i + 1)
    else:
        Gtk.main_quit()
    return False


GLib.timeout_add(500, run, 0)
GLib.timeout_add(15000, Gtk.main_quit)  # safety net
Gtk.main()
print("smoke test finished, errors:", len(errors))
sys.exit(1 if errors else 0)
