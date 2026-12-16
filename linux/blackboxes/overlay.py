"""Overlay windows.

Locked mode  - one override-redirect (unmanaged) window per monitor. Its *bounding shape* is
               exactly the union of the boxes, so only the boxes are visible, no compositor is
               needed, and its *input shape* is empty, so every click goes through.
Edit mode    - one fullscreen translucent window per monitor that takes mouse and keyboard.
"""
from __future__ import annotations

import math
from typing import List, Optional

import cairo
import gi

gi.require_version("Gtk", "3.0")
gi.require_version("Gdk", "3.0")
from gi.repository import Gdk, GLib, Gtk  # noqa: E402

from . import strings  # noqa: E402
from .model import Box, new_id  # noqa: E402
from .state import AppState  # noqa: E402

ACCENT = (0xEB / 255, 0x5C / 255, 0x99 / 255)


def monitor_geometries() -> List[Gdk.Rectangle]:
    display = Gdk.Display.get_default()
    return [display.get_monitor(i).get_geometry() for i in range(display.get_n_monitors())]


def _rect_int(x: float, y: float, w: float, h: float) -> cairo.RectangleInt:
    return cairo.RectangleInt(int(x), int(y), max(int(math.ceil(w)), 1), max(int(math.ceil(h)), 1))


# MARK: - Locked overlay


class LockedOverlay(Gtk.Window):
    def __init__(self, state: AppState, index: int, geometry: Gdk.Rectangle):
        super().__init__(type=Gtk.WindowType.POPUP)  # override-redirect: above everything
        self._state = state
        self._index = index
        self._geom = geometry
        self.set_app_paintable(True)
        self.set_decorated(False)
        self.set_accept_focus(False)
        self.set_skip_taskbar_hint(True)
        self.set_skip_pager_hint(True)
        self.set_default_size(geometry.width, geometry.height)
        self.move(geometry.x, geometry.y)
        self.connect("draw", self._on_draw)
        self.realize()
        self._apply_input_shape()

    def _apply_input_shape(self) -> None:
        # an empty input region = the window never receives mouse events (click-through)
        self.input_shape_combine_region(cairo.Region())

    def update(self) -> None:
        boxes = self._state.visible_boxes(self._index)
        if not boxes or self._state.editing:
            if self.get_visible():
                self.hide()
            return
        w, h = self._geom.width, self._geom.height
        rects = [_rect_int(b.x * w, b.y * h, b.w * w, b.h * h) for b in boxes]
        self.shape_combine_region(cairo.Region(rects))
        if not self.get_visible():
            self.show()
            self.move(self._geom.x, self._geom.y)
            self.resize(w, h)
            self._apply_input_shape()
        self.queue_draw()
        self.raise_to_top()

    def raise_to_top(self) -> None:
        gdk_window = self.get_window()
        if gdk_window is not None and self.get_visible():
            gdk_window.raise_()

    def _on_draw(self, _widget, cr) -> bool:
        w, h = self._geom.width, self._geom.height
        cr.set_source_rgb(0, 0, 0)
        for b in self._state.visible_boxes(self._index):
            cr.rectangle(b.x * w, b.y * h, b.w * w, b.h * h)
        cr.fill()
        return True


# MARK: - Edit overlay


class EditOverlay(Gtk.Window):
    def __init__(self, state: AppState, index: int):
        super().__init__(type=Gtk.WindowType.TOPLEVEL)
        self._state = state
        self._index = index
        self._selected: Optional[str] = None
        self._draft = None            # (x, y, w, h) in pixels
        self._drag = None             # ("draw"|"move"|"resize", ...)
        self.set_decorated(False)
        self.set_app_paintable(True)
        self.set_skip_taskbar_hint(True)
        self.set_keep_above(True)
        self.set_can_focus(True)
        screen = self.get_screen()
        visual = screen.get_rgba_visual()
        if visual is not None and screen.is_composited():
            self.set_visual(visual)
        self.add_events(Gdk.EventMask.BUTTON_PRESS_MASK | Gdk.EventMask.BUTTON_RELEASE_MASK |
                        Gdk.EventMask.POINTER_MOTION_MASK | Gdk.EventMask.KEY_PRESS_MASK)
        self.connect("draw", self._on_draw)
        self.connect("button-press-event", self._on_press)
        self.connect("motion-notify-event", self._on_motion)
        self.connect("button-release-event", self._on_release)
        self.connect("key-press-event", self._on_key)
        self.fullscreen_on_monitor(screen, index)

    # geometry helpers

    def _size(self):
        return max(self.get_allocated_width(), 1), max(self.get_allocated_height(), 1)

    def _to_rect(self, b: Box):
        w, h = self._size()
        return b.x * w, b.y * h, b.w * w, b.h * h

    def _normalize(self, r, box_id: str) -> Box:
        w, h = self._size()
        return Box(r[0] / w, r[1] / h, r[2] / w, r[3] / h, box_id)

    def _clamp(self, r):
        w, h = self._size()
        x0 = max(0.0, r[0])
        y0 = max(0.0, r[1])
        x1 = min(float(w), r[0] + r[2])
        y1 = min(float(h), r[1] + r[3])
        return x0, y0, max(0.0, x1 - x0), max(0.0, y1 - y0)

    @staticmethod
    def _inside(r, px, py) -> bool:
        return r[0] <= px <= r[0] + r[2] and r[1] <= py <= r[1] + r[3]

    @staticmethod
    def _corner_anchor(r, px, py):
        """If (px, py) is near a corner: the OPPOSITE corner (the fixed point while resizing)."""
        x, y, w, h = r
        corners = [(x, y), (x + w, y), (x, y + h), (x + w, y + h)]
        opposite = [(x + w, y + h), (x, y + h), (x + w, y), (x, y)]
        for c, o in zip(corners, opposite):
            if math.hypot(px - c[0], py - c[1]) <= 14:
                return o
        return None

    def _replace(self, box_id: str, r) -> None:
        boxes = self._state.editable_boxes(self._index)
        for i, b in enumerate(boxes):
            if b.id == box_id:
                boxes[i] = self._normalize(r, box_id)
                self._state.set_editable_boxes(self._index, boxes)
                return

    # drawing

    def _on_draw(self, _widget, cr) -> bool:
        w, h = self._size()
        cr.set_operator(cairo.OPERATOR_SOURCE)
        cr.set_source_rgba(0, 0, 0, 0.12)   # faint tint: whole screen is clickable
        cr.paint()
        cr.set_operator(cairo.OPERATOR_OVER)

        for b in self._state.editable_boxes(self._index):
            x, y, bw, bh = self._to_rect(b)
            selected = b.id == self._selected
            cr.rectangle(x, y, bw, bh)
            cr.set_source_rgba(0, 0, 0, 0.6)
            cr.fill_preserve()
            if selected:
                cr.set_source_rgb(*ACCENT)
            else:
                cr.set_source_rgba(1, 1, 1, 0.8)
            cr.set_line_width(2)
            cr.stroke()
            if selected:
                for cx, cy in ((x, y), (x + bw, y), (x, y + bh), (x + bw, y + bh)):
                    cr.arc(cx, cy, 6, 0, 2 * math.pi)
                    cr.set_source_rgb(1, 1, 1)
                    cr.fill_preserve()
                    cr.set_source_rgb(*ACCENT)
                    cr.stroke()

        if self._draft is not None:
            x, y, dw, dh = self._draft
            cr.rectangle(x, y, dw, dh)
            cr.set_source_rgba(0, 0, 0, 0.5)
            cr.fill_preserve()
            cr.set_source_rgb(*ACCENT)
            cr.set_line_width(2)
            cr.stroke()

        self._draw_hint(cr, w)
        return True

    def _draw_hint(self, cr, w) -> None:
        sel = self._state.selected
        text = strings.t("edit.hint", sel.name if sel else "")
        cr.select_font_face("Sans", cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
        cr.set_font_size(14)
        ext = cr.text_extents(text)
        pw, ph = ext.width + 32, 32
        px, py = w / 2 - pw / 2, 40
        cr.set_source_rgba(*ACCENT, 0.95)
        cr.rectangle(px, py, pw, ph)
        cr.fill()
        cr.set_source_rgb(1, 1, 1)
        cr.move_to(px + 16, py + 21)
        cr.show_text(text)

    # mouse + keyboard

    def _on_press(self, _w, event) -> bool:
        if event.button != 1:
            return False
        self.grab_focus()
        px, py = event.x, event.y
        boxes = self._state.editable_boxes(self._index)

        if self._selected:
            sel = next((b for b in boxes if b.id == self._selected), None)
            if sel is not None:
                anchor = self._corner_anchor(self._to_rect(sel), px, py)
                if anchor is not None:
                    self._drag = ("resize", sel.id, anchor)
                    return True

        for b in reversed(boxes):
            r = self._to_rect(b)
            if self._inside(r, px, py):
                self._selected = b.id
                self._drag = ("move", b.id, (px - r[0], py - r[1]))
                self.queue_draw()
                return True

        self._selected = None
        self._drag = ("draw", (px, py))
        self._draft = (px, py, 0.0, 0.0)
        self.queue_draw()
        return True

    def _on_motion(self, _w, event) -> bool:
        if not self._drag:
            return False
        px, py = event.x, event.y
        kind = self._drag[0]
        if kind == "draw":
            sx, sy = self._drag[1]
            self._draft = self._clamp((min(sx, px), min(sy, py), abs(px - sx), abs(py - sy)))
            self.queue_draw()
        elif kind == "move":
            box_id, (ox, oy) = self._drag[1], self._drag[2]
            box = next((b for b in self._state.editable_boxes(self._index) if b.id == box_id), None)
            if box is None:
                return True
            _, _, bw, bh = self._to_rect(box)
            w, h = self._size()
            x = max(0.0, min(w - bw, px - ox))
            y = max(0.0, min(h - bh, py - oy))
            self._replace(box_id, (x, y, bw, bh))
        elif kind == "resize":
            box_id, (ax, ay) = self._drag[1], self._drag[2]
            r = self._clamp((min(ax, px), min(ay, py), abs(px - ax), abs(py - ay)))
            if r[2] >= 10 and r[3] >= 10:
                self._replace(box_id, r)
        return True

    def _on_release(self, _w, event) -> bool:
        if event.button != 1:
            return False
        if self._drag and self._drag[0] == "draw" and self._draft is not None:
            x, y, dw, dh = self._draft
            if dw >= 10 and dh >= 10:
                boxes = self._state.editable_boxes(self._index)
                nb = self._normalize((x, y, dw, dh), new_id())
                boxes.append(nb)
                self._selected = nb.id
                self._state.set_editable_boxes(self._index, boxes)
        self._draft = None
        self._drag = None
        self.queue_draw()
        self._state.persist()
        return True

    def _on_key(self, _w, event) -> bool:
        if event.keyval == Gdk.KEY_Escape:
            self._state.set_editing(False)
            return True
        if event.keyval in (Gdk.KEY_Delete, Gdk.KEY_BackSpace) and self._selected:
            boxes = [b for b in self._state.editable_boxes(self._index) if b.id != self._selected]
            self._selected = None
            self._state.set_editable_boxes(self._index, boxes)
            self._state.persist()
            return True
        return False


# MARK: - Manager


class OverlayManager:
    def __init__(self, state: AppState):
        self._state = state
        self._locked: List[LockedOverlay] = []
        self._edit: List[EditOverlay] = []
        self._rebuild()
        state.subscribe(self._refresh)
        display = Gdk.Display.get_default()
        display.connect("monitor-added", lambda *_: self._rebuild())
        display.connect("monitor-removed", lambda *_: self._rebuild())
        # unmanaged windows can end up under a window that was just raised: lift them again
        GLib.timeout_add(500, self._keep_on_top)

    def _rebuild(self) -> None:
        for w in self._locked + self._edit:
            w.destroy()
        self._locked, self._edit = [], []
        geoms = monitor_geometries()
        self._state.set_screen_count(len(geoms))
        self._locked = [LockedOverlay(self._state, i, g) for i, g in enumerate(geoms)]
        self._refresh()

    def _refresh(self) -> None:
        if self._state.editing and not self._edit:
            self._edit = [EditOverlay(self._state, i) for i in range(len(self._locked))]
            for w in self._edit:
                w.show_all()
            self._focus_pointer_monitor()
        elif not self._state.editing and self._edit:
            old, self._edit = self._edit, []
            # destroy later: this may run inside the key handler of the window itself
            GLib.idle_add(self._destroy_all, old)

        for w in self._edit:
            w.queue_draw()
        for w in self._locked:
            w.update()

    @staticmethod
    def _destroy_all(windows) -> bool:
        for w in windows:
            w.destroy()
        return False

    def _focus_pointer_monitor(self) -> None:
        display = Gdk.Display.get_default()
        seat = display.get_default_seat()
        pointer = seat.get_pointer() if seat else None
        target = 0
        if pointer is not None:
            _screen, x, y = pointer.get_position()
            for i, g in enumerate(monitor_geometries()):
                if g.x <= x < g.x + g.width and g.y <= y < g.y + g.height:
                    target = i
                    break
        if target < len(self._edit):
            self._edit[target].present()

    def _keep_on_top(self) -> bool:
        if not self._state.editing:
            for w in self._locked:
                w.raise_to_top()
        return True
