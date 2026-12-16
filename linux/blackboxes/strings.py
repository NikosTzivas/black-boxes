"""Tiny localization layer: English (default) and Greek, chosen from the system locale."""
import locale
import os


def _is_greek() -> bool:
    for var in ("LC_ALL", "LC_MESSAGES", "LANGUAGE", "LANG"):
        value = os.environ.get(var, "")
        if value:
            return value.lower().startswith("el")
    try:
        lang = locale.getlocale()[0] or ""
    except (ValueError, TypeError):
        lang = ""
    return lang.lower().startswith("el")


EN = {
    "status.editing": "Editing",
    "status.active": "Active",
    "status.hidden": "Hidden",
    "count.label": "boxes now",
    "now.line": "Now: {0} · “{1}”",
    "btn.edit": "Edit boxes",
    "btn.done": "Done editing",
    "btn.hide": "Hide",
    "btn.show": "Show",
    "btn.clear": "Clear boxes",
    "btn.new": "New",
    "btn.quit": "Quit",
    "btn.recapture": "Re-capture app / window / workspace",
    "section.templates": "Templates",
    "section.settings": "Settings",
    "empty.templates": "No templates yet. Press New to create one for the app you are using.",
    "field.name": "Name",
    "toggle.app": "Only in app: {0}",
    "label.title": "Only when the window title contains:",
    "toggle.space": "Only on this workspace",
    "warn.wayland": "Wayland session: Black Boxes only sees X11 / XWayland windows. "
                    "For full support log in with an X11 session.",
    "scope.anyapp": "any app",
    "scope.desktop": "workspace",
    "why.disabled": "switched off",
    "why.app": "other app (now: {0})",
    "why.tab": "other window (now: “{0}”)",
    "why.space": "other workspace",
    "edit.hint": "Editing “{0}” · drag to draw · Delete removes · Esc finishes",
    "template.default": "Template {0}",
    "prompt.title": "Template name",
    "prompt.info": "It will apply to the current app, window and workspace.",
    "prompt.create": "Create",
    "prompt.cancel": "Cancel",
}

EL = {
    "status.editing": "Επεξεργασία",
    "status.active": "Ενεργό",
    "status.hidden": "Κρυφό",
    "count.label": "κουτιά τώρα",
    "now.line": "Τώρα: {0} · «{1}»",
    "btn.edit": "Επεξεργασία κουτιών",
    "btn.done": "Τέλος επεξεργασίας",
    "btn.hide": "Απόκρυψη",
    "btn.show": "Εμφάνιση",
    "btn.clear": "Καθαρισμός",
    "btn.new": "Νέο",
    "btn.quit": "Έξοδος",
    "btn.recapture": "Ξαναπιάσε εφαρμογή / παράθυρο / workspace",
    "section.templates": "Templates",
    "section.settings": "Ρυθμίσεις",
    "empty.templates": "Κανένα template ακόμα. Πάτα Νέο για να φτιάξεις ένα για την εφαρμογή που χρησιμοποιείς.",
    "field.name": "Όνομα",
    "toggle.app": "Μόνο στην εφαρμογή: {0}",
    "label.title": "Μόνο όταν ο τίτλος παραθύρου περιέχει:",
    "toggle.space": "Μόνο σε αυτό το workspace",
    "warn.wayland": "Session Wayland: το Black Boxes βλέπει μόνο παράθυρα X11 / XWayland. "
                    "Για πλήρη υποστήριξη συνδέσου με session X11.",
    "scope.anyapp": "κάθε εφαρμογή",
    "scope.desktop": "workspace",
    "why.disabled": "κλειστό",
    "why.app": "άλλη εφαρμογή (τώρα: {0})",
    "why.tab": "άλλο παράθυρο (τώρα: «{0}»)",
    "why.space": "άλλο workspace",
    "edit.hint": "Επεξεργασία «{0}» · σύρε για νέο κουτί · Delete = διαγραφή · Esc = τέλος",
    "template.default": "Template {0}",
    "prompt.title": "Όνομα template",
    "prompt.info": "Θα ισχύει για την τρέχουσα εφαρμογή / παράθυρο / workspace.",
    "prompt.create": "Δημιουργία",
    "prompt.cancel": "Άκυρο",
}

_TABLE = EL if _is_greek() else EN


def t(key: str, *args) -> str:
    text = _TABLE.get(key) or EN.get(key) or key
    return text.format(*args) if args else text
