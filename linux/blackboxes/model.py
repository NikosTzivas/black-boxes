"""Data types. Boxes use normalized coordinates (0..1, origin = top-left of the screen)."""
from __future__ import annotations

import uuid
from dataclasses import dataclass, field
from typing import Dict, List, NamedTuple, Optional


def new_id() -> str:
    return str(uuid.uuid4())


@dataclass
class Box:
    x: float
    y: float
    w: float
    h: float
    id: str = field(default_factory=new_id)

    @staticmethod
    def from_dict(d: dict) -> "Box":
        return Box(float(d["x"]), float(d["y"]), float(d["w"]), float(d["h"]),
                   str(d.get("id") or new_id()))


@dataclass
class Scope:
    """Where a template is active. None means "anywhere"."""
    wm_class: Optional[str] = None
    app_name: Optional[str] = None
    title_contains: Optional[str] = None
    workspace: Optional[str] = None

    @staticmethod
    def from_dict(d: dict) -> "Scope":
        return Scope(d.get("wm_class"), d.get("app_name"),
                     d.get("title_contains"), d.get("workspace"))


@dataclass
class Template:
    name: str
    layout: Dict[str, List[Box]] = field(default_factory=dict)  # key = screen index
    scope: Scope = field(default_factory=Scope)
    enabled: bool = True
    id: str = field(default_factory=new_id)

    @staticmethod
    def from_dict(d: dict) -> "Template":
        layout = {str(k): [Box.from_dict(b) for b in v]
                  for k, v in (d.get("layout") or {}).items()}
        return Template(
            name=str(d.get("name", "")),
            layout=layout,
            scope=Scope.from_dict(d.get("scope") or {}),
            enabled=bool(d.get("enabled", True)),
            id=str(d.get("id") or new_id()),
        )


class Context(NamedTuple):
    """The app / window the user is working in (never our own windows)."""
    wm_class: str = ""
    app_name: str = ""
    title: Optional[str] = None
