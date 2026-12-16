#!/usr/bin/env bash
# Installs Black Boxes for the current user (no root needed):
#   ~/.local/share/blackboxes, a launcher in ~/.local/bin and a menu entry.
set -euo pipefail
cd "$(dirname "$0")"

missing=0
python3 - <<'PY' || missing=1
import sys
try:
    import gi
    gi.require_version("Gtk", "3.0")
    from gi.repository import Gtk  # noqa: F401
    import cairo  # noqa: F401
except Exception as e:
    sys.stderr.write("Missing GTK / PyGObject / pycairo: %s\n" % e)
    sys.exit(1)
try:
    import Xlib  # noqa: F401
except Exception:
    sys.stderr.write("Missing python-xlib\n")
    sys.exit(1)
PY

if [[ $missing -ne 0 ]]; then
  cat <<'MSG'

Install the dependencies first:
  Debian / Ubuntu : sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-3.0 python3-xlib
  Fedora          : sudo dnf install python3-gobject gtk3 python3-cairo python3-xlib
  Arch            : sudo pacman -S python-gobject gtk3 python-cairo python-xlib
MSG
  exit 1
fi

DEST="$HOME/.local/share/blackboxes"
mkdir -p "$DEST" "$HOME/.local/bin" "$HOME/.local/share/applications" \
         "$HOME/.local/share/icons/hicolor/256x256/apps"
rm -rf "$DEST/blackboxes"
cp -r blackboxes "$DEST/blackboxes"
cp blackboxes/assets/icon.png "$HOME/.local/share/icons/hicolor/256x256/apps/blackboxes.png"

cat > "$HOME/.local/bin/blackboxes" <<LAUNCHER
#!/usr/bin/env bash
cd "$DEST" && exec python3 -m blackboxes "\$@"
LAUNCHER
chmod +x "$HOME/.local/bin/blackboxes"

sed "s|^Exec=.*|Exec=$HOME/.local/bin/blackboxes|" blackboxes.desktop > "$HOME/.local/share/applications/blackboxes.desktop"

echo "✔ Installed. Start it from your application menu, or run:  blackboxes"
echo "  (make sure ~/.local/bin is in your PATH)"
