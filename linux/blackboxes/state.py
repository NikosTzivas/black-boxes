"""Single source of truth. The panel and the overlay windows listen for changes.

This module must not import GTK so that the matching rules can be unit tested anywhere.
"""
from __future__ import annotations

import json
import os
import re
import tempfile
from dataclasses import asdict
from typing import Callable, List, Optional

from . import strings
from .model import Box, Context, Scope, Template


def config_dir() -> str:
    base = os.environ.get("XDG_CONFIG_HOME") or os.path.join(os.path.expanduser("~"), ".config")
    path = os.path.join(base, "blackboxes")
    os.makedirs(path, exist_ok=True)
    return path


def clean_title(s: str) -> str:
    """Strip volatile parts of a window title: "(183)", "[5]", leading bullets, extra spaces."""
    t = re.sub(r"\(\d+\+?\)|\[\d+\+?\]", " ", s)
    t = re.sub(r"^[\s•●·*]+", "", t)
    t = re.sub(r"\s+", " ", t)
    return t.strip()


def title_matches(filter_text: str, title: str) -> bool:
    """Every segment of the filter ("Chat | #channel") must appear in the title."""
    f = clean_title(filter_text).lower().replace(" - ", "|")
    t = clean_title(title).lower()
    segments = [p.strip() for p in re.split(r"[|—•]", f) if p.strip()]
    return all(seg in t for seg in segments)


class AppState:
    def __init__(self, path: Optional[str] = None):
        self.templates: List[Template] = []
        self.selected_id: Optional[str] = None
        self.editing = False
        self.boxes_visible = True
        self.collapsed = False
        self.context = Context()
        self.workspace = ""
        self.screen_count = 1
        self._listeners: List[Callable[[], None]] = []
        self._path = path or os.path.join(config_dir(), "data-v1.json")
        self._load()

    # MARK: observers

    def subscribe(self, fn: Callable[[], None]) -> None:
        self._listeners.append(fn)

    def notify(self) -> None:
        for fn in list(self._listeners):
            fn()

    # MARK: persistence

    def _load(self) -> None:
        try:
            with open(self._path, "r", encoding="utf-8") as f:
                data = json.load(f)
            self.templates = [Template.from_dict(t) for t in data.get("templates", [])]
            self.selected_id = data.get("selected_id")
        except FileNotFoundError:
            pass
        except (ValueError, KeyError, TypeError, OSError):
            # a damaged file must never stop the app: keep a backup and start empty
            try:
                os.replace(self._path, self._path + ".bak")
            except OSError:
                pass

    def persist(self) -> None:
        data = {"templates": [asdict(t) for t in self.templates], "selected_id": self.selected_id}
        try:
            fd, tmp = tempfile.mkstemp(dir=os.path.dirname(self._path), suffix=".tmp")
            with os.fdopen(fd, "w", encoding="utf-8") as f:
                json.dump(data, f, indent=2, ensure_ascii=False)
            os.replace(tmp, self._path)
        except OSError:
            pass  # disk full / read-only: keep running with the in-memory state

    # MARK: lookups

    @property
    def selected(self) -> Optional[Template]:
        return next((t for t in self.templates if t.id == self.selected_id), None)

    def is_active(self, t: Template) -> bool:
        return self.mismatch_reason(t) is None

    def mismatch_reason(self, t: Template) -> Optional[str]:
        """Why a template is NOT shown right now (None = it is shown)."""
        if not t.enabled:
            return strings.t("why.disabled")
        s = t.scope
        if s.wm_class and s.wm_class.lower() != self.context.wm_class.lower():
            return strings.t("why.app", self.context.app_name)
        # unknown title -> fail open (show the boxes)
        if s.title_contains and self.context.title is not None \
                and not title_matches(s.title_contains, self.context.title):
            return strings.t("why.tab", self.context.title)
        if s.workspace and self.workspace and s.workspace != self.workspace:
            return strings.t("why.space")
        return None

    # MARK: boxes

    def editable_boxes(self, screen: int) -> List[Box]:
        t = self.selected
        return list(t.layout.get(str(screen), [])) if t else []

    def set_editable_boxes(self, screen: int, boxes: List[Box]) -> None:
        t = self.selected
        if t is None:
            return
        t.layout[str(screen)] = boxes
        self.notify()

    def visible_boxes(self, screen: int) -> List[Box]:
        if not self.boxes_visible:
            return []
        out: List[Box] = []
        for t in self.templates:
            if self.is_active(t):
                out.extend(t.layout.get(str(screen), []))
        return out

    @property
    def shown_count(self) -> int:
        return sum(len(self.visible_boxes(i)) for i in range(max(self.screen_count, 1)))

    # MARK: mutations

    def mutate(self, template_id: str, change: Callable[[Template], None]) -> None:
        t = next((x for x in self.templates if x.id == template_id), None)
        if t is None:
            return
        change(t)
        self.persist()
        self.notify()

    def capture_scope(self) -> Scope:
        s = Scope()
        if self.context.wm_class:
            s.wm_class = self.context.wm_class
            s.app_name = self.context.app_name
        if self.context.title is not None:
            clean = clean_title(self.context.title)
            if clean:
                s.title_contains = clean
        if self.workspace:
            s.workspace = self.workspace
        return s

    def new_template(self, name: str) -> None:
        t = Template(name=name, scope=self.capture_scope())
        self.templates.append(t)
        self.selected_id = t.id
        self.persist()
        self.notify()

    def select(self, template_id: str) -> None:
        if self.selected_id == template_id:
            return
        self.selected_id = template_id
        self.persist()
        self.notify()

    def recapture(self, template_id: str) -> None:
        scope = self.capture_scope()
        self.mutate(template_id, lambda t: setattr(t, "scope", scope))

    def start_editing(self) -> None:
        if self.selected is None:
            self.new_template(strings.t("template.default", len(self.templates) + 1))
        self.editing = True
        self.notify()

    def set_editing(self, on: bool) -> None:
        if self.editing == on:
            return
        self.editing = on
        if not on:
            self.persist()
        self.notify()

    def toggle_visible(self) -> None:
        self.boxes_visible = not self.boxes_visible
        self.notify()

    def set_collapsed(self, on: bool) -> None:
        if self.collapsed == on:
            return
        self.collapsed = on
        self.notify()

    def clear_selected_boxes(self) -> None:
        t = self.selected
        if t is None:
            return
        t.layout = {}
        self.persist()
        self.notify()

    def delete(self, template_id: str) -> None:
        self.templates = [t for t in self.templates if t.id != template_id]
        if self.selected_id == template_id:
            self.selected_id = None
            self.editing = False
        self.persist()
        self.notify()

    # MARK: facts reported by the monitor

    def set_context(self, ctx: Context) -> None:
        if ctx == self.context:
            return
        self.context = ctx
        self.notify()

    def set_workspace(self, workspace: str) -> None:
        if workspace == self.workspace:
            return
        self.workspace = workspace
        self.notify()

    def set_screen_count(self, n: int) -> None:
        if n != self.screen_count:
            self.screen_count = n
            self.notify()
