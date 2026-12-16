"""Run with:  python3 -m unittest discover -s tests   (from the linux/ folder). No GTK needed."""
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))

from blackboxes.model import Box, Context  # noqa: E402
from blackboxes.state import AppState, clean_title, title_matches  # noqa: E402


class TitleTests(unittest.TestCase):
    def test_clean_removes_counters(self):
        self.assertEqual(clean_title("(183) Chat | #general"), "Chat | #general")
        self.assertEqual(clean_title("• [5]  Inbox"), "Inbox")

    def test_matches_ignores_counter_and_case(self):
        self.assertTrue(title_matches("Chat | #general", "(12) chat | #General - Browser"))

    def test_every_segment_required(self):
        self.assertFalse(title_matches("Chat | #random", "Chat | #general"))


class ScopeTests(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.TemporaryDirectory()
        self.state = AppState(os.path.join(self.dir.name, "data.json"))

    def tearDown(self):
        self.dir.cleanup()

    def make(self):
        self.state.set_context(Context("firefox", "Firefox", "(3) Inbox - Mail"))
        self.state.set_workspace("0")
        self.state.new_template("Mail")
        t = self.state.selected
        self.state.set_editable_boxes(0, [Box(0.1, 0.1, 0.2, 0.1)])
        return t

    def test_active_in_same_context(self):
        t = self.make()
        self.assertTrue(self.state.is_active(t))
        self.assertEqual(len(self.state.visible_boxes(0)), 1)

    def test_hidden_in_other_app(self):
        t = self.make()
        self.state.set_context(Context("kitty", "kitty", "bash"))
        self.assertFalse(self.state.is_active(t))
        self.assertEqual(self.state.visible_boxes(0), [])

    def test_counter_change_keeps_template(self):
        t = self.make()
        self.state.set_context(Context("firefox", "Firefox", "(99) Inbox - Mail"))
        self.assertTrue(self.state.is_active(t))

    def test_other_workspace(self):
        t = self.make()
        self.state.set_workspace("2")
        self.assertFalse(self.state.is_active(t))

    def test_unknown_title_fails_open(self):
        t = self.make()
        self.state.set_context(Context("firefox", "Firefox", None))
        self.assertTrue(self.state.is_active(t))

    def test_hide_toggle(self):
        self.make()
        self.state.toggle_visible()
        self.assertEqual(self.state.visible_boxes(0), [])

    def test_persistence_roundtrip(self):
        self.make()
        self.state.persist()
        again = AppState(self.state._path)
        self.assertEqual(len(again.templates), 1)
        self.assertEqual(again.templates[0].layout["0"][0].w, 0.2)
        self.assertEqual(again.templates[0].scope.wm_class, "firefox")

    def test_damaged_file_does_not_crash(self):
        with open(self.state._path, "w") as f:
            f.write("{not json")
        again = AppState(self.state._path)
        self.assertEqual(again.templates, [])


if __name__ == "__main__":
    unittest.main()
