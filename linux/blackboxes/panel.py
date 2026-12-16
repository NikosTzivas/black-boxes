"""The small pink control panel (GTK3). Can collapse to a pill."""
from __future__ import annotations

import os
from typing import Callable, Optional

import gi

gi.require_version("Gtk", "3.0")
gi.require_version("Gdk", "3.0")
from gi.repository import Gdk, GdkPixbuf, Gtk, Pango  # noqa: E402

from . import APP_NAME, __version__, strings  # noqa: E402
from .state import AppState  # noqa: E402

CSS = b"""
window.bb { background: transparent; }
.bb-card { background: #FFF9FB; border-radius: 22px; border: 1px solid #EDCCD9; }
.bb-header { background-image: linear-gradient(to bottom right, #F28FBA, #EB5C99);
             border-radius: 22px 22px 0 0; }
.bb-pill { border-radius: 40px; border: 1px solid rgba(255,255,255,0.4); }
.bb-title { color: white; font-weight: 700; font-size: 15px; }
.bb-hbtn { background: rgba(255,255,255,0.25); background-image: none; color: white;
           border: none; border-radius: 8px; padding: 2px 6px; min-height: 22px; min-width: 22px;
           box-shadow: none; }
.bb-count { color: #EB5C99; font-size: 34px; font-weight: 800; }
.bb-muted { color: #786670; font-size: 10px; }
.bb-label { color: #2B1A24; font-size: 12px; }
.bb-section { color: #786670; font-size: 10px; font-weight: 700; letter-spacing: 1px; }
.bb-status { background: #FFF0F5; border: 1px solid #EDCCD9; border-radius: 20px; padding: 3px 10px; }
.bb-status label { color: #2B1A24; font-weight: 700; font-size: 12px; }
.bb-primary { background-image: linear-gradient(to bottom right, #F28FBA, #EB5C99);
              color: white; border: 1px solid #EDCCD9; border-radius: 12px; padding: 8px;
              font-weight: 600; box-shadow: none; }
.bb-button { background: white; background-image: none; color: #BF4080; border: 1px solid #EDCCD9;
             border-radius: 12px; padding: 8px; font-weight: 600; box-shadow: none; }
.bb-danger { color: #BF3333; }
.bb-link { background: none; background-image: none; border: none; box-shadow: none;
           color: #EB5C99; font-weight: 600; padding: 0 2px; }
.bb-muted-link { background: none; background-image: none; border: none; box-shadow: none;
                 color: #786670; padding: 0 2px; }
.bb-row { background: white; border: 1px solid #EDCCD9; border-radius: 10px; padding: 8px 10px; }
.bb-row-selected { background: #FFE6F0; border-color: #EB5C99; }
.bb-name { color: #BF4080; font-weight: 600; font-size: 13px; }
.bb-warn { color: #D97306; font-size: 10px; }
.bb-warnbox { background: #FFF2DC; border: 1px solid #D97306; border-radius: 12px; padding: 8px; }
.bb-warnbox label { color: #2B1A24; font-size: 11px; }
"""

ICON_PATHS = (
    os.path.join(os.path.dirname(__file__), "assets", "icon.png"),
    "/usr/share/icons/hicolor/256x256/apps/blackboxes.png",
)


def _load_logo(size: int) -> Optional[GdkPixbuf.Pixbuf]:
    for path in ICON_PATHS:
        if os.path.exists(path):
            try:
                return GdkPixbuf.Pixbuf.new_from_file_at_size(path, size, size)
            except Exception:
                continue
    return None


def _icon_button(icon: str, text: str = "", css: str = "bb-button") -> Gtk.Button:
    btn = Gtk.Button()
    box = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=6)
    box.set_halign(Gtk.Align.CENTER)
    box.pack_start(Gtk.Image.new_from_icon_name(icon, Gtk.IconSize.BUTTON), False, False, 0)
    if text:
        label = Gtk.Label(label=text)
        box.pack_start(label, False, False, 0)
    btn.add(box)
    btn.set_relief(Gtk.ReliefStyle.NONE)
    for c in css.split():
        btn.get_style_context().add_class(c)
    return btn


def _set_button(btn: Gtk.Button, icon: str, text: str) -> None:
    child = btn.get_child()
    if child is not None:
        btn.remove(child)
    box = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=6)
    box.set_halign(Gtk.Align.CENTER)
    box.pack_start(Gtk.Image.new_from_icon_name(icon, Gtk.IconSize.BUTTON), False, False, 0)
    box.pack_start(Gtk.Label(label=text), False, False, 0)
    btn.add(box)
    btn.show_all()


def _label(text: str, css: str = "bb-label", wrap: bool = True) -> Gtk.Label:
    lab = Gtk.Label(label=text)
    lab.set_xalign(0)
    lab.set_line_wrap(wrap)
    lab.get_style_context().add_class(css)
    return lab


def ask_name(parent: Gtk.Window, default: str) -> Optional[str]:
    dialog = Gtk.Dialog(title=strings.t("prompt.title"), transient_for=parent, modal=True)
    dialog.set_keep_above(True)
    dialog.add_button(strings.t("prompt.cancel"), Gtk.ResponseType.CANCEL)
    ok = dialog.add_button(strings.t("prompt.create"), Gtk.ResponseType.OK)
    dialog.set_default_response(Gtk.ResponseType.OK)
    area = dialog.get_content_area()
    area.set_spacing(8)
    area.set_border_width(14)
    area.pack_start(Gtk.Label(label=strings.t("prompt.info"), xalign=0), False, False, 0)
    entry = Gtk.Entry()
    entry.set_text(default)
    entry.set_activates_default(True)
    area.pack_start(entry, False, False, 0)
    ok.grab_default()
    dialog.show_all()
    response = dialog.run()
    text = entry.get_text().strip()
    dialog.destroy()
    return text if response == Gtk.ResponseType.OK and text else None


class Panel(Gtk.Window):
    COLLAPSED = (270, 64)
    EXPANDED_W = 350

    def __init__(self, state: AppState, on_quit: Callable[[], None], wayland: bool):
        super().__init__(type=Gtk.WindowType.TOPLEVEL)
        self._s = state
        self._quit = on_quit
        self._wayland = wayland
        self._detail_for: Optional[str] = None
        self._collapsed_shown: Optional[bool] = None

        self.set_title(APP_NAME)
        self.set_decorated(False)
        self.set_resizable(False)
        self.set_app_paintable(True)
        self.get_style_context().add_class("bb")
        screen = self.get_screen()
        visual = screen.get_rgba_visual()
        if visual is not None and screen.is_composited():
            self.set_visual(visual)
        logo = _load_logo(256)
        if logo is not None:
            self.set_icon(logo)

        provider = Gtk.CssProvider()
        provider.load_from_data(CSS)
        Gtk.StyleContext.add_provider_for_screen(
            screen, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION)

        self._outer = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        self._outer.set_margin_top(6)
        self._outer.set_margin_bottom(6)
        self._outer.set_margin_start(6)
        self._outer.set_margin_end(6)
        self._outer.get_style_context().add_class("bb-card")
        self.add(self._outer)

        self._build_header()
        self._build_body()

        self.connect("delete-event", self._on_delete)
        self.connect("key-press-event", self._on_key)
        state.subscribe(self.refresh)
        self.refresh()
        self._place_initial()
        self.show_all()
        self._apply_collapse(force=True)

    # MARK: window placement

    def _work_area(self) -> Gdk.Rectangle:
        display = Gdk.Display.get_default()
        monitor = display.get_primary_monitor() or display.get_monitor(0)
        return monitor.get_workarea()

    def _place_initial(self) -> None:
        wa = self._work_area()
        w = self.COLLAPSED[0] if self._s.collapsed else self.EXPANDED_W
        self.move(wa.x + wa.width - w - 12, wa.y + 40)

    def present_again(self) -> None:
        self.deiconify()
        self.present()

    def _on_delete(self, *_args) -> bool:
        self.iconify()  # never quit by accident: the boxes would disappear
        return True

    def _on_key(self, _w, event) -> bool:
        if event.keyval == Gdk.KEY_Escape and self._s.editing:
            self._s.set_editing(False)
            return True
        return False

    def _drag(self, _widget, event) -> bool:
        if event.button == 1:
            self.begin_move_drag(1, int(event.x_root), int(event.y_root), event.time)
            return True
        return False

    # MARK: header

    def _build_header(self) -> None:
        ebox = Gtk.EventBox()
        ebox.connect("button-press-event", self._drag)
        self._header = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=8)
        self._header.set_size_request(-1, 50)
        self._header.set_margin_start(12)
        self._header.set_margin_end(10)
        ebox.add(self._header)
        ebox.get_style_context().add_class("bb-header")
        self._header_box = ebox

        logo = _load_logo(34)
        if logo is not None:
            self._header.pack_start(Gtk.Image.new_from_pixbuf(logo), False, False, 0)
        title = Gtk.Label(label=APP_NAME)
        title.get_style_context().add_class("bb-title")
        self._header.pack_start(title, False, False, 0)

        self._btn_minimize = _icon_button("window-minimize-symbolic", css="bb-hbtn")
        self._btn_minimize.connect("clicked", lambda *_: self.iconify())
        self._btn_collapse = _icon_button("list-remove-symbolic", css="bb-hbtn")
        self._btn_collapse.connect("clicked", lambda *_: self._s.set_collapsed(not self._s.collapsed))
        self._header.pack_end(self._btn_minimize, False, False, 0)
        self._header.pack_end(self._btn_collapse, False, False, 0)
        self._outer.pack_start(ebox, False, False, 0)

    # MARK: body

    def _build_body(self) -> None:
        self._body = Gtk.ScrolledWindow()
        self._body.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        self._body.set_min_content_height(420)
        self._body.set_min_content_width(self.EXPANDED_W - 12)
        vbox = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=10)
        vbox.set_border_width(14)
        self._body.add(vbox)

        # status
        top = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=6)
        self._count = Gtk.Label(label="0")
        self._count.get_style_context().add_class("bb-count")
        top.pack_start(self._count, False, False, 0)
        unit = _label(strings.t("count.label"), "bb-muted")
        unit.set_yalign(1)
        top.pack_start(unit, False, False, 0)
        self._status_box = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL)
        self._status_box.get_style_context().add_class("bb-status")
        self._status_label = Gtk.Label(label="")
        self._status_box.pack_start(self._status_label, False, False, 0)
        top.pack_end(self._status_box, False, False, 0)
        vbox.pack_start(top, False, False, 0)

        self._now = _label("", "bb-muted")
        vbox.pack_start(self._now, False, False, 0)

        # actions
        self._edit_btn = _icon_button("document-edit-symbolic", strings.t("btn.edit"), "bb-primary")
        self._edit_btn.connect("clicked", self._on_edit)
        vbox.pack_start(self._edit_btn, False, False, 0)

        row = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=8, homogeneous=True)
        self._hide_btn = _icon_button("view-conceal-symbolic", strings.t("btn.hide"))
        self._hide_btn.connect("clicked", lambda *_: self._s.toggle_visible())
        self._clear_btn = _icon_button("user-trash-symbolic", strings.t("btn.clear"), "bb-button bb-danger")
        self._clear_btn.connect("clicked", lambda *_: self._s.clear_selected_boxes())
        row.pack_start(self._hide_btn, True, True, 0)
        row.pack_start(self._clear_btn, True, True, 0)
        vbox.pack_start(row, False, False, 0)

        if self._wayland:
            warn = Gtk.Box()
            warn.get_style_context().add_class("bb-warnbox")
            warn.pack_start(_label(strings.t("warn.wayland")), True, True, 0)
            vbox.pack_start(warn, False, False, 0)

        # templates
        head = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL)
        head.pack_start(_label(strings.t("section.templates").upper(), "bb-section"), False, False, 0)
        add = _icon_button("list-add-symbolic", strings.t("btn.new"), "bb-link")
        add.connect("clicked", self._on_new)
        head.pack_end(add, False, False, 0)
        vbox.pack_start(head, False, False, 0)

        self._list = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=6)
        vbox.pack_start(self._list, False, False, 0)
        self._detail = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=6)
        vbox.pack_start(self._detail, False, False, 0)

        # footer
        foot = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL)
        foot.pack_start(_label("v" + __version__, "bb-muted"), False, False, 0)
        quit_btn = _icon_button("application-exit-symbolic", strings.t("btn.quit"), "bb-muted-link")
        quit_btn.connect("clicked", lambda *_: self._quit())
        foot.pack_end(quit_btn, False, False, 0)
        vbox.pack_start(foot, False, False, 0)

        self._outer.pack_start(self._body, True, True, 0)

    # MARK: collapse

    def _apply_collapse(self, force: bool = False) -> None:
        collapsed = self._s.collapsed
        if not force and self._collapsed_shown == collapsed:
            return
        self._collapsed_shown = collapsed
        ctx = self._header_box.get_style_context()
        if collapsed:
            self._body.hide()
            ctx.add_class("bb-pill")
            _set_button(self._btn_collapse, "list-add-symbolic", "")
            self._outer.set_size_request(self.COLLAPSED[0] - 12, -1)
            self.resize(1, 1)
        else:
            self._body.show()
            ctx.remove_class("bb-pill")
            _set_button(self._btn_collapse, "list-remove-symbolic", "")
            self._outer.set_size_request(self.EXPANDED_W - 12, -1)
            self.resize(1, 1)
        for b in (self._btn_collapse,):
            b.get_style_context().add_class("bb-hbtn")

    # MARK: refresh

    def refresh(self) -> None:
        s = self._s
        self._apply_collapse()
        self._count.set_text(str(s.shown_count))
        self._now.set_text(strings.t("now.line", s.context.app_name or "—", s.context.title or "—"))
        if s.editing:
            self._status_label.set_text(strings.t("status.editing"))
        elif s.boxes_visible:
            self._status_label.set_text(strings.t("status.active"))
        else:
            self._status_label.set_text(strings.t("status.hidden"))
        _set_button(self._edit_btn,
                    "object-select-symbolic" if s.editing else "document-edit-symbolic",
                    strings.t("btn.done" if s.editing else "btn.edit"))
        _set_button(self._hide_btn,
                    "view-conceal-symbolic" if s.boxes_visible else "view-reveal-symbolic",
                    strings.t("btn.hide" if s.boxes_visible else "btn.show"))
        self._clear_btn.set_sensitive(s.selected is not None)
        self._rebuild_list()
        # the settings area holds text entries: rebuild only when the selection changes,
        # otherwise typing would lose focus on every keystroke
        if self._detail_for != s.selected_id:
            self._rebuild_detail()

    # MARK: handlers

    def _on_edit(self, *_args) -> None:
        if self._s.editing:
            self._s.set_editing(False)
        else:
            self._s.start_editing()

    def _on_new(self, *_args) -> None:
        name = ask_name(self, strings.t("template.default", len(self._s.templates) + 1))
        if name:
            self._s.new_template(name)

    # MARK: template list

    def _scope_summary(self, t) -> str:
        parts = [t.scope.app_name or strings.t("scope.anyapp")]
        if t.scope.title_contains:
            parts.append("“%s”" % t.scope.title_contains)
        if t.scope.workspace:
            parts.append(strings.t("scope.desktop"))
        return " · ".join(parts)

    def _rebuild_list(self) -> None:
        for child in self._list.get_children():
            self._list.remove(child)
        if not self._s.templates:
            self._list.pack_start(_label(strings.t("empty.templates"), "bb-muted"), False, False, 0)
        for t in self._s.templates:
            self._list.pack_start(self._row(t), False, False, 0)
        self._list.show_all()

    def _row(self, t) -> Gtk.Widget:
        selected = self._s.selected_id == t.id
        live = self._s.is_active(t)
        count = sum(len(v) for v in t.layout.values())

        ebox = Gtk.EventBox()
        ebox.connect("button-release-event", lambda *_: self._s.select(t.id))
        card = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=8)
        ctx = card.get_style_context()
        ctx.add_class("bb-row")
        if selected:
            ctx.add_class("bb-row-selected")

        dot = Gtk.Label(label="●")
        dot.override_color(Gtk.StateFlags.NORMAL,
                           Gdk.RGBA(0.18, 0.72, 0.36, 1) if live else Gdk.RGBA(0.7, 0.67, 0.69, 1))
        card.pack_start(dot, False, False, 0)

        info = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        name = _label("%s  ·  %d" % (t.name, count), "bb-name", wrap=False)
        name.set_ellipsize(Pango.EllipsizeMode.END)
        info.pack_start(name, False, False, 0)
        scope = _label(self._scope_summary(t), "bb-muted", wrap=False)
        scope.set_ellipsize(Pango.EllipsizeMode.END)
        info.pack_start(scope, False, False, 0)
        why = self._s.mismatch_reason(t)
        if why:
            info.pack_start(_label("✗ " + why, "bb-warn"), False, False, 0)
        card.pack_start(info, True, True, 0)

        sw = Gtk.CheckButton()
        sw.set_active(t.enabled)
        sw.connect("toggled", lambda b: self._s.mutate(t.id, lambda x: setattr(x, "enabled", b.get_active())))
        card.pack_start(sw, False, False, 0)

        delete = _icon_button("window-close-symbolic", css="bb-muted-link")
        delete.connect("clicked", lambda *_: self._s.delete(t.id))
        card.pack_start(delete, False, False, 0)

        ebox.add(card)
        return ebox

    # MARK: settings of the selected template

    def _rebuild_detail(self) -> None:
        for child in self._detail.get_children():
            self._detail.remove(child)
        t = self._s.selected
        self._detail_for = self._s.selected_id
        if t is None:
            return
        tid = t.id

        self._detail.pack_start(_label(strings.t("section.settings").upper(), "bb-section"), False, False, 6)

        name = Gtk.Entry()
        name.set_text(t.name)
        name.connect("changed", lambda e: self._s.mutate(tid, lambda x: setattr(x, "name", e.get_text())))
        self._detail.pack_start(name, False, False, 0)

        app = Gtk.CheckButton(label=strings.t("toggle.app", t.scope.app_name or "—"))
        app.set_active(bool(t.scope.wm_class))
        app.connect("toggled", self._on_app_toggled, tid)
        self._detail.pack_start(app, False, False, 0)

        self._detail.pack_start(_label(strings.t("label.title")), False, False, 0)
        title = Gtk.Entry()
        title.set_text(t.scope.title_contains or "")
        title.connect("changed", lambda e: self._s.mutate(
            tid, lambda x: setattr(x.scope, "title_contains", e.get_text() or None)))
        self._detail.pack_start(title, False, False, 0)

        space = Gtk.CheckButton(label=strings.t("toggle.space"))
        space.set_active(bool(t.scope.workspace))
        space.connect("toggled", lambda b: self._s.mutate(
            tid, lambda x: setattr(x.scope, "workspace", (self._s.workspace or None) if b.get_active() else None)))
        self._detail.pack_start(space, False, False, 0)

        recapture = _icon_button("view-refresh-symbolic", strings.t("btn.recapture"))
        recapture.connect("clicked", lambda *_: self._on_recapture(tid))
        self._detail.pack_start(recapture, False, False, 6)
        self._detail.show_all()

    def _on_app_toggled(self, button: Gtk.CheckButton, tid: str) -> None:
        ctx = self._s.context
        on = button.get_active()
        self._detail_for = None  # the label shows the app name: rebuild after the change

        def change(x) -> None:
            if on and ctx.wm_class:
                x.scope.wm_class = ctx.wm_class
                x.scope.app_name = ctx.app_name
            else:
                x.scope.wm_class = None
                x.scope.app_name = None

        self._s.mutate(tid, change)

    def _on_recapture(self, tid: str) -> None:
        self._detail_for = None
        self._s.recapture(tid)
