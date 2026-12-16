"""Which app / window / workspace am I in?  Reads X11 (EWMH) properties with python-xlib.

Works on X11 and for XWayland windows. A pure Wayland window is not visible to X11, so
there the context stays "unknown" and templates are shown everywhere (fail open).
"""
from __future__ import annotations

import os
from typing import Optional

from gi.repository import GLib

from .model import Context
from .state import AppState

try:
    from Xlib import X, display as xdisplay, error as xerror
except ImportError:  # reported by the app on start
    X = None
    xdisplay = None
    xerror = None

# Panels, menus and tooltips must not count as "left the app"
_IGNORED_TYPES = (
    "_NET_WM_WINDOW_TYPE_DOCK", "_NET_WM_WINDOW_TYPE_DESKTOP", "_NET_WM_WINDOW_TYPE_MENU",
    "_NET_WM_WINDOW_TYPE_DROPDOWN_MENU", "_NET_WM_WINDOW_TYPE_POPUP_MENU",
    "_NET_WM_WINDOW_TYPE_TOOLTIP", "_NET_WM_WINDOW_TYPE_NOTIFICATION",
    "_NET_WM_WINDOW_TYPE_COMBO", "_NET_WM_WINDOW_TYPE_DND",
)


def available() -> bool:
    return xdisplay is not None


class ContextMonitor:
    def __init__(self, state: AppState):
        self._state = state
        self._pid = os.getpid()
        self._d = None
        self._root = None
        self._atoms = {}
        try:
            self._d = xdisplay.Display()
            self._root = self._d.screen().root
            for name in ("_NET_ACTIVE_WINDOW", "_NET_WM_NAME", "_NET_WM_PID",
                         "_NET_CURRENT_DESKTOP", "_NET_WM_WINDOW_TYPE", "UTF8_STRING"):
                self._atoms[name] = self._d.intern_atom(name)
            self._ignored = {self._d.intern_atom(n) for n in _IGNORED_TYPES}
        except Exception:
            self._d = None
        self._timer = GLib.timeout_add(150, self._tick)
        self._tick()

    def _prop(self, window, name):
        try:
            p = window.get_full_property(self._atoms[name], X.AnyPropertyType)
            return p.value if p is not None else None
        except Exception:
            return None

    def _tick(self) -> bool:
        if self._d is None:
            return True
        try:
            self._poll()
        except Exception:
            # window vanished while reading, or the X connection hiccuped: try again next tick
            pass
        return True  # keep the timer running

    def _poll(self) -> None:
        # workspace (virtual desktop)
        cur = self._prop(self._root, "_NET_CURRENT_DESKTOP")
        if cur is not None and len(cur) > 0:
            self._state.set_workspace(str(int(cur[0])))

        active = self._prop(self._root, "_NET_ACTIVE_WINDOW")
        if active is None or len(active) == 0 or int(active[0]) == 0:
            return
        window = self._d.create_resource_object("window", int(active[0]))

        pid = self._prop(window, "_NET_WM_PID")
        if pid is not None and len(pid) > 0 and int(pid[0]) == self._pid:
            return  # our own windows: keep the last real context

        types = self._prop(window, "_NET_WM_WINDOW_TYPE")
        if types is not None and any(int(a) in self._ignored for a in types):
            return

        wm_class = ""
        app_name = ""
        try:
            cls = window.get_wm_class()
            if cls:
                app_name = cls[0]
                wm_class = cls[1] if len(cls) > 1 else cls[0]
        except Exception:
            pass

        title: Optional[str] = None
        raw = self._prop(window, "_NET_WM_NAME")
        if raw is not None:
            try:
                title = bytes(raw).decode("utf-8", "replace") if not isinstance(raw, str) else raw
            except Exception:
                title = None
        if title is None:
            try:
                name = window.get_wm_name()
                if isinstance(name, bytes):
                    name = name.decode("latin-1", "replace")
                title = name
            except Exception:
                title = None
        if title is not None and not title.strip():
            title = None

        if title is None and self._state.context.wm_class == wm_class:
            title = self._state.context.title  # a failed read keeps the last known title

        self._state.set_context(Context(wm_class, app_name or wm_class, title))
